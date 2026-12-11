//'Pachyderm-Acoustic: Geometrical Acoustics for Rhinoceros (GPL)
//'
//'This file is part of Pachyderm-Acoustic.
//'
//'Copyright (c) 2008-2026, Open Research in Acoustical Science and Education, Inc. - a 501(c)3 nonprofit
//'Pachyderm-Acoustic is free software; you can redistribute it and/or modify
//'it under the terms of the GNU General Public License as published
//'by the Free Software Foundation; either version 3 of the License, or
//'(at your option) any later version.
//'Pachyderm-Acoustic is distributed in the hope that it will be useful,
//'but WITHOUT ANY WARRANTY; without even the implied warranty of
//'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//'GNU General Public License for more details.
//'
//'You should have received a copy of the GNU General Public
//'License along with Pachyderm-Acoustic; if not, write to the Free Software
//'Foundation, Inc., 675 Mass Ave, Cambridge, MA 02139, USA.
// Modified for PachyTusk (2026); the methods are described in METHODS.md.

using System;
using System.Collections.Generic;
using System.Threading;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.RayTracing;
using PachyTusk.Engine.Receiver;
using PachyTusk.Engine.Source;

namespace PachyTusk.Engine.ImageSource
{
    public class ImageSourceTracer : SimulationTask
    {
        protected Scene Scene;
        protected GeodesicSource Source;
        protected ReceiverBank ReceiverBank;
        protected int RayCount;
        protected double CutoffLengthM;
        protected int ImageSourceOrder;
        protected List<int[]>[] Sequences;
        protected List<int[]>[,] Detections;
        private int[] _currentRays;
        private Thread[] _workers;
        private int _processorCount;

        // -- [IMG-15] Construct image-source search tracer ------------------------------------- --
        // Initializes scene, source, receiver bank, ray count, cutoff distance, and base order.
        public ImageSourceTracer(
            GeodesicSource source,
            ReceiverBank receiverBank,
            Scene scene,
            double cutoffLengthM,
            int rayCount,
            int imageSourceOrder)
        {
            Scene = scene;
            ReceiverBank = receiverBank;
            RayCount = rayCount;
            CutoffLengthM = cutoffLengthM;
            ImageSourceOrder = imageSourceOrder;
            Source = source;
        }

        public int MaxTracedOrder { get; set; } = int.MaxValue;

        public int? Seed { get; set; }

        // -- [IMG-16] Launch specular sequence search threads ---------------------------------- --
        // Splits search rays across processor threads with an optional deterministic seed.
        public void Begin()
        {
            Random random = Seed.HasValue ? new Random(Seed.Value) : new Random();
            _processorCount = Environment.ProcessorCount;
            _currentRays = new int[_processorCount];
            Detections = new List<int[]>[ReceiverBank.Count, _processorCount];
            Sequences = new List<int[]>[ReceiverBank.Count];
            BroadbandRayPool.Initialize();

            _workers = new Thread[_processorCount];
            for (int p = 0; p < _processorCount; p++)
            {
                for (int i = 0; i < ReceiverBank.Count; i++)
                {
                    Detections[i, p] = new List<int[]>();
                }

                CalculationParameters parameters = new CalculationParameters(
                    p * RayCount / _processorCount,
                    (p + 1) * RayCount / _processorCount,
                    p,
                    random.Next());
                ParameterizedThreadStart start = new ParameterizedThreadStart(delegate
                {
                    Calculate(parameters);
                });
                _workers[p] = new Thread(start);
                _workers[p].Start();
            }
        }

        // -- [IMG-17] Poll sequence search worker threads -------------------------------------- --
        // Reports whether any image-source search worker thread is still running.
        public override ThreadState ThreadState()
        {
            foreach (Thread worker in _workers)
            {
                if (worker != null && worker.ThreadState != System.Threading.ThreadState.Stopped)
                {
                    return System.Threading.ThreadState.Running;
                }
            }

            return System.Threading.ThreadState.Stopped;
        }

        // -- [IMG-18] Trace specular candidate sequences --------------------------------------- --
        // Tests each incoming ray leg against receivers before reflecting to record face sequences.
        public void Calculate(object state)
        {
            CalculationParameters parameters = (CalculationParameters)state;
            Random random = new Random(parameters.RandomSeed);
            List<int> sequence = new List<int>();

            for (_currentRays[parameters.ThreadIndex] = 0;
                _currentRays[parameters.ThreadIndex] < parameters.EndIndex - parameters.StartIndex;
                _currentRays[parameters.ThreadIndex]++)
            {
                BroadbandRay ray = Source.EmitRay(parameters.ThreadIndex, ref random);
                double sumLengthM = 0;
                int reflectionCount = 0;
                sequence.Clear();
                List<double> legM = new List<double> { 0 };
                do
                {
                    sumLengthM += legM[0];
                    ray.RayId = random.Next();
                    if (Scene.Shoot(
                        ray,
                        out _,
                        out _,
                        out int chosenIndex,
                        out List<Point> hitPoints,
                        out legM,
                        out _))
                    {
                        reflectionCount++;
                        if (reflectionCount > ImageSourceOrder + 1 && sequence.Count <= MaxTracedOrder)
                        {
                            bool[] hits = ReceiverBank.SimpleCheck(ray, hitPoints[0], sumLengthM);
                            for (int q = 0; q < hits.Length; q++)
                            {
                                if (hits[q])
                                {
                                    Detections[q, parameters.ThreadIndex].Add(sequence.ToArray());
                                }
                            }
                        }

                        Scene.ReflectRay(ref ray, ref chosenIndex);
                    }
                    else
                    {
                        break;
                    }

                    sequence.Add(Scene.ObjectIndex(chosenIndex));
                    if (sequence.Count > MaxTracedOrder)
                    {
                        break;
                    }

                    ray.X = hitPoints[0].X;
                    ray.Y = hitPoints[0].Y;
                    ray.Z = hitPoints[0].Z;
                }
                while (sumLengthM < CutoffLengthM);

                BroadbandRayPool.Instance.Release();
            }
        }

        // -- [IMG-19] Deduplicate reflection sequences ----------------------------------------- --
        // Merges thread-local detections into unique reflection sequence lists per receiver.
        public void CombineThreadLocalResults()
        {
            List<int[]>[] unique = new List<int[]>[ReceiverBank.Count];
            _workers = new Thread[_processorCount];
            for (int receiverIndex = 0; receiverIndex < ReceiverBank.Count; receiverIndex++)
            {
                unique[receiverIndex] = new List<int[]>();
                for (int q = 0; q < _processorCount; q++)
                {
                    foreach (int[] sequence in Detections[receiverIndex, q])
                    {
                        bool exists = false;
                        for (int i = 0; i < unique[receiverIndex].Count; i++)
                        {
                            if (unique[receiverIndex][i].Length != sequence.Length)
                            {
                                continue;
                            }

                            bool matches = true;
                            for (int t = 0; t < unique[receiverIndex][i].Length; t++)
                            {
                                if (unique[receiverIndex][i][t] != sequence[t])
                                {
                                    matches = false;
                                    break;
                                }
                            }

                            if (matches)
                            {
                                exists = true;
                                break;
                            }
                        }

                        if (!exists)
                        {
                            unique[receiverIndex].Add(sequence);
                        }
                    }
                }
            }

            Sequences = unique;
        }

        public List<int[]>[] DiscoveredSequences()
        {
            return Sequences;
        }
    }
}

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
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.Receiver;
using PachyTusk.Engine.Source;

namespace PachyTusk.Engine.RayTracing
{
    public class SplitRayTracer : SimulationTask
    {
        protected Scene Scene;
        protected GeodesicSource Source;
        protected int RayCount;
        protected double CutoffTimeS;
        public int[] CurrentRayCount = new int[1];
        public int[] TracedRayCount = new int[1];

        private readonly int _imageSourceOrder;
        private readonly int _convergenceBand;
        private readonly int[] _bands;
        private readonly int _bandStart;
        private readonly int _bandEnd;
        private readonly TravelConfig _travelConfig;
        private readonly double _splitThresholdFactor = Math.Pow(10, -4.5);
        private readonly object _counterLock = new object();
        private readonly object _lostLock = new object();
        private readonly object _initialEnergyLock = new object();
        private readonly object _tailCounterLock = new object();
        private double _lostEnergy;
        private double _initialEnergy;
        private double _lostPercent;
        private int _processorCount;
        private bool _conclude;
        private Task _rayCompletion;

        // -- [RAY-22] Construct split ray tracer ----------------------------------------------- --
        // Initializes ray pools, receiver travel rules, cutoff time, and the slowest-decay band.
        public SplitRayTracer(
            GeodesicSource source,
            ReceiverBank receiverBank,
            Scene scene,
            double cutoffLengthM,
            int[] bandRange,
            int imageSourceOrder,
            int rayCount)
        {
            BroadbandRayPool.Initialize();
            BandRayPool.Initialize();
            _imageSourceOrder = imageSourceOrder;
            Scene = scene;
            _travelConfig = new TravelConfig(receiverBank, imageSourceOrder);
            RayCount = rayCount;

            CutoffTimeS = cutoffLengthM / Scene.SoundSpeedMPerS();
            Source = source;
            int bandCount = Source.BandCount;
            if (bandRange == null
                || bandRange.Length != 2
                || bandRange[0] < 0
                || bandRange[1] >= bandCount
                || bandRange[0] > bandRange[1])
            {
                throw new ArgumentOutOfRangeException(
                    nameof(bandRange),
                    "Provide an inclusive band range from 0 through " + (bandCount - 1) + ".");
            }

            _bandStart = bandRange[0];
            _bandEnd = bandRange[1];
            _bands = Enumerable.Range(_bandStart, _bandEnd - _bandStart + 1).ToArray();
            double[] selectedPower = (double[])Source.SoundPowerW.Clone();
            for (int band = 0; band < selectedPower.Length; band++)
            {
                if (band < _bandStart || band > _bandEnd)
                {
                    selectedPower[band] = 0;
                }
            }

            double[] totalAbsorption = new double[bandCount];
            for (int s = 0; s < Scene.PolygonCount(); s++)
            {
                double areaM2 = Scene.SurfaceAreaM2(s);
                for (int band = _bandStart; band <= _bandEnd; band++)
                {
                    totalAbsorption[band] += areaM2 * Scene.AbsorptionMaterials[s].AbsorptionCoefficient(band);
                }
            }

            double minAbsorption = double.PositiveInfinity;
            double maxPower = 0;
            foreach (int band in _bands)
            {
                if (selectedPower[band] > maxPower)
                {
                    maxPower = selectedPower[band];
                }
            }

            int convergenceBand = _bandStart;
            for (int band = _bandStart; band <= _bandEnd; band++)
            {
                if (selectedPower[band] < maxPower * 1E-6)
                {
                    continue;
                }

                if (minAbsorption > totalAbsorption[band])
                {
                    minAbsorption = totalAbsorption[band];
                    convergenceBand = band;
                }
            }

            _convergenceBand = convergenceBand;
        }

        public int? Seed { get; set; }

        public int UsedSeed { get; private set; }

        public double PercentLost => _lostPercent;

        // -- [RAY-23] Derive per-ray SplitMix64 seed ------------------------------------------- --
        // Mixes master seed and primary ray index into a reproducible 31-bit non-negative seed.
        public static int RaySeed(int masterSeed, int rayIndex)
        {
            unchecked
            {
                ulong state = ((ulong)(uint)masterSeed << 32) | (uint)rayIndex;
                state += 0x9E3779B97F4A7C15UL;
                state = (state ^ (state >> 30)) * 0xBF58476D1CE4E5B9UL;
                state = (state ^ (state >> 27)) * 0x94D049BB133111EBUL;
                state ^= state >> 31;
                return (int)(state >> 33);
            }
        }

        // -- [RAY-24] Launch parallel ray-tracing workers -------------------------------------- --
        // Resolves the master seed and dispatches fixed-ray slices across processor workers.
        public void Begin()
        {
            Volatile.Write(ref _conclude, false);
            UsedSeed = Seed ?? (int)DateTime.Now.ToFileTimeUtc();
            Random random = new Random(UsedSeed);
            _processorCount = Environment.ProcessorCount;

            if (RayCount > 0)
            {
                Task[] workers = new Task[_processorCount];
                for (int workerIndex = 0; workerIndex < _processorCount; workerIndex++)
                {
                    int start = (int)Math.Floor((double)workerIndex * RayCount / _processorCount);
                    int end;
                    if (workerIndex == _processorCount - 1)
                    {
                        end = RayCount;
                    }
                    else
                    {
                        end = (int)Math.Floor((double)(workerIndex + 1) * RayCount / _processorCount);
                    }

                    CalculationParameters parameters = new CalculationParameters(
                        Scene,
                        start,
                        end,
                        workerIndex,
                        random.Next());
                    workers[workerIndex] = Task.Run(() => Calculate(parameters));
                }

                _rayCompletion = Task.WhenAll(workers).ContinueWith(
                    completed =>
                    {
                        Volatile.Write(ref _conclude, true);
                        if (completed.IsFaulted && completed.Exception != null)
                        {
                            ExceptionDispatchInfo.Capture(completed.Exception.InnerException).Throw();
                        }
                    },
                    TaskContinuationOptions.ExecuteSynchronously);
            }
        }

        // -- [RAY-25] Wait for ray tracing with cancellation ----------------------------------- --
        // Signals workers on cancellation, waits for all threads to stop, and throws if canceled.
        public void Wait(CancellationToken cancel = default)
        {
            Task completion = _rayCompletion
                ?? throw new InvalidOperationException("Start a fixed-ray simulation before waiting for it.");
            using (cancel.Register(ConcludeSimulation))
            {
                if (cancel.IsCancellationRequested)
                {
                    ConcludeSimulation();
                }

                try
                {
                    completion.Wait();
                }
                catch (AggregateException)
                {
                    if (!cancel.IsCancellationRequested)
                    {
                        throw;
                    }
                }

                cancel.ThrowIfCancellationRequested();
            }
        }

        // -- [RAY-26] Poll ray-tracing completion state ---------------------------------------- --
        // Reports running while ray-tracing workers remain active, otherwise stopped.
        public override ThreadState ThreadState()
        {
            if (!Volatile.Read(ref _conclude))
            {
                return System.Threading.ThreadState.Running;
            }

            return System.Threading.ThreadState.Stopped;
        }

        public void ConcludeSimulation()
        {
            Volatile.Write(ref _conclude, true);
        }

        // -- [RAY-27] Execute worker primary-ray slice ----------------------------------------- --
        // Traces each assigned primary ray using its own deterministic per-ray Random instance.
        public void Calculate(object state)
        {
            CalculationParameters parameters = (CalculationParameters)state;

            for (int offset = 0; offset < parameters.EndIndex - parameters.StartIndex; offset++)
            {
                if (Volatile.Read(ref _conclude))
                {
                    break;
                }

                int rayIndex = parameters.StartIndex + offset;
                Random random = new Random(RaySeed(UsedSeed, rayIndex));
                CastRayDistributed(parameters.Scene, parameters.ThreadIndex, random, rayIndex);
                if (Volatile.Read(ref _conclude))
                {
                    break;
                }

                lock (_counterLock)
                {
                    CurrentRayCount[0]++;
                }
            }
        }

        public void CombineThreadLocalResults()
        {
            _lostPercent = 100 * _lostEnergy / _initialEnergy;
        }

        protected virtual void TravelPath(BroadbandRay ray, Point end, double travelTimeS, bool receive)
        {
            _travelConfig.TravelPath(ray, end, travelTimeS, receive);
        }

        protected virtual void TravelPath(BandRay ray, Point end, double travelTimeS, bool receive)
        {
            _travelConfig.TravelPath(ray, end, travelTimeS, receive);
        }

        // -- [RAY-28] Trace primary ray early and late stages ---------------------------------- --
        // Traces broadband early reflections, splits into band rays, and drains late reflections.
        private void CastRayDistributed(Scene scene, int threadIndex, Random random, int rayIndex)
        {
            List<Point> hitPoints;
            List<double> distancesM;
            List<int> regionCodes;
            double[] splitThresholds = new double[8];
            double[] decimationThresholds = new double[8];

            Queue<BandRay> rays = new Queue<BandRay>();
            BroadbandRay ray = Source.EmitRay(threadIndex, ref random, _bands, rayIndex, RayCount);
            ray.PrimaryIndex = rayIndex;

            for (int band = 0; band < ray.Energy.Length; band++)
            {
                if (band < _bandStart || band > _bandEnd)
                {
                    ray.Energy[band] = 0;
                }
            }

            lock (_initialEnergyLock)
            {
                for (int j = 0; j < ray.Energy.Length; j++)
                {
                    _initialEnergy += ray.Energy[j];
                }
            }

            double broadbandThreshold = ray.BandEnergy(_convergenceBand) * 1E-2;
            foreach (int band in _bands)
            {
                splitThresholds[band] = ray.BandEnergy(band) * _splitThresholdFactor;
                decimationThresholds[band] = ray.BandEnergy(band) * 1E-9;
            }

            ray.DecimationThresholds = decimationThresholds;
            int order = 0;
            do
            {
                if (Volatile.Read(ref _conclude))
                {
                    BroadbandRayPool.Instance.Release();
                    ReleaseQueuedRays(rays);
                    return;
                }

                ray.RayId = random.Next();

                if (!scene.Shoot(
                    ray,
                    out _,
                    out _,
                    out ray.SurfaceIndex,
                    out hitPoints,
                    out distancesM,
                    out regionCodes))
                {
                    if (order > _imageSourceOrder)
                    {
                        TravelPath(
                            ray,
                            new Point(ray.X + ray.Dx * 1000000, ray.Y + ray.Dy * 1000000, ray.Z + ray.Dz * 1000000),
                            0,
                            true);
                    }

                    lock (_lostLock)
                    {
                        for (int j = 0; j < ray.Energy.Length; j++)
                        {
                            _lostEnergy += ray.Energy[j];
                        }
                    }

                    BroadbandRayPool.Instance.Release();
                    goto TraceScattered;
                }

                TravelPath(
                    ray,
                    hitPoints[0],
                    distancesM[0] / scene.SoundSpeedMPerS(),
                    order > _imageSourceOrder);

                order++;
                ray.Reflections = order;

                scene.Absorb(ref ray, out double cosTheta);
                scene.ScatterEarly(ref ray, ref rays, ref random, cosTheta);
            }
            while (ray.TravelTimeS < CutoffTimeS && ray.BandEnergy(_convergenceBand) > broadbandThreshold);

            foreach (int band in _bands)
            {
                BandRay bandRay = ray.SplitRay(band);
                rays.Enqueue(bandRay);
            }

            BroadbandRayPool.Instance.Release();

        TraceScattered:
            if (rays.Count > 0)
            {
                do
                {
                    if (Volatile.Read(ref _conclude))
                    {
                        ReleaseQueuedRays(rays);
                        return;
                    }

                    BandRay bandRay = rays.Dequeue();
                    do
                    {
                        if (Volatile.Read(ref _conclude))
                        {
                            BandRayPool.Instance.Release(bandRay);
                            ReleaseQueuedRays(rays);
                            return;
                        }

                        bandRay.RayId = random.Next();
                        if (!scene.Shoot(
                            bandRay,
                            out _,
                            out _,
                            out bandRay.SurfaceIndex,
                            out hitPoints,
                            out distancesM,
                            out regionCodes))
                        {
                            TravelPath(
                                bandRay,
                                new Point(
                                    bandRay.X + bandRay.Dx * 1000000,
                                    bandRay.Y + bandRay.Dy * 1000000,
                                    bandRay.Z + bandRay.Dz * 1000000),
                                0,
                                true);
                            lock (_lostLock)
                            {
                                _lostEnergy += bandRay.Energy;
                            }

                            BandRayPool.Instance.Release(bandRay);
                            goto TraceScattered;
                        }

                        TravelPath(
                            bandRay,
                            hitPoints[0],
                            distancesM[0] / scene.SoundSpeedMPerS(),
                            true);
                        bandRay.Reflections++;

                        scene.Absorb(ref bandRay, out double cosTheta);
                        scene.ScatterLate(ref bandRay, ref rays, ref random, cosTheta);
                    }
                    while (bandRay.TravelTimeS < CutoffTimeS && bandRay.Energy > splitThresholds[bandRay.BandIndex]);

                    int seed = random.Next();
                    bandRay.RayId = seed;

                    EndTrace(bandRay);
                }
                while (rays.Count > 0);
            }
        }

        // -- [RAY-29] Trace single-band tail to cutoff ----------------------------------------- --
        // Traces a late band ray without further splitting until cutoff time or -90 dB threshold.
        private void EndTrace(BandRay bandRay)
        {
            lock (_tailCounterLock)
            {
                TracedRayCount[0]++;
            }

            List<Point> hitPoints;
            List<double> distancesM;
            List<int> regionCodes;
            Random random = new Random(bandRay.RayId);

            do
            {
                if (Volatile.Read(ref _conclude))
                {
                    break;
                }

                bandRay.RayId = random.Next();

                if (!Scene.Shoot(
                    bandRay,
                    out _,
                    out _,
                    out bandRay.SurfaceIndex,
                    out hitPoints,
                    out distancesM,
                    out regionCodes))
                {
                    TravelPath(
                        bandRay,
                        new Point(
                            bandRay.X + bandRay.Dx * 1000000,
                            bandRay.Y + bandRay.Dy * 1000000,
                            bandRay.Z + bandRay.Dz * 1000000),
                        0,
                        true);
                    lock (_lostLock)
                    {
                        _lostEnergy += bandRay.Energy;
                    }

                    break;
                }

                TravelPath(
                    bandRay,
                    hitPoints[0],
                    distancesM[0] / Scene.SoundSpeedMPerS(),
                    true);
                bandRay.Reflections++;

                Scene.Absorb(ref bandRay, out double cosTheta);
                Scene.ScatterSimple(ref bandRay, ref random, cosTheta);
            }
            while (bandRay.TravelTimeS < CutoffTimeS && bandRay.Energy > bandRay.DecimationThreshold);

            BandRayPool.Instance.Release(bandRay);
        }

        private static void ReleaseQueuedRays(Queue<BandRay> rays)
        {
            while (rays.Count > 0)
            {
                BandRayPool.Instance.Release(rays.Dequeue());
            }
        }

        private class TravelConfig
        {
            private readonly ReceiverBank _receivers;
            private readonly int _imageSourceOrder;

            internal TravelConfig(ReceiverBank receivers, int imageSourceOrder)
            {
                _receivers = receivers;
                _imageSourceOrder = imageSourceOrder;
            }

            // -- [RAY-30] Advance broadband ray leg -------------------------------------------- --
            // Records receiver intersections for eligible legs and advances ray origin and time.
            public virtual void TravelPath(BroadbandRay ray, Point end, double travelTimeS, bool receive)
            {
                if (receive)
                {
                    _receivers.CheckBroadbandRay(ray, end);
                }

                if (travelTimeS == 0)
                {
                    return;
                }

                ray.AddLeg(travelTimeS);
                ray.X = end.X;
                ray.Y = end.Y;
                ray.Z = end.Z;
            }

            // -- [RAY-31] Advance band ray leg with order filter ------------------------------- --
            // Skips low-order purely specular legs covered by image sources before recording hits.
            public virtual void TravelPath(BandRay ray, Point end, double travelTimeS, bool receive)
            {
                if (receive && (ray.WasScattered || ray.Reflections > _imageSourceOrder))
                {
                    _receivers.CheckRay(ray, end);
                }

                if (travelTimeS == 0)
                {
                    return;
                }

                ray.AddLeg(travelTimeS);
                ray.X = end.X;
                ray.Y = end.Y;
                ray.Z = end.Z;
            }
        }
    }
}

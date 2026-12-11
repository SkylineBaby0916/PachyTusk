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
using PachyTusk.Engine.Air;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.RayTracing;
using PachyTusk.Engine.Receiver;
using PachyTusk.Engine.Source;

namespace PachyTusk.Engine.ImageSource
{
    public class ImageSourceData : SimulationTask
    {
        public int[] SelectedBands;
        private readonly List<SpecularPath>[] _validPaths;
        private readonly int _maxOrder;
        private readonly int _bandCount = 8;
        private readonly GeodesicSource _source;
        private readonly GeodesicSource[] _sources;
        private readonly Point[] _receivers;
        private readonly Scene _scene;
        private readonly double[] _directTimesS;
        private List<SpecularPath>[,] _threadPaths;
        private GeodesicSource[] _threadSources;
        private Exception _calculationError;
        private int[] _currentSurfaces;
        private Random[] _randoms;
        private Thread[] _workers;
        private int _processorCount;
        private int _elementCount;

        // -- [IMG-01] Construct image-source solver -------------------------------------------- --
        // Initializes source, receiver positions, band range, and maximum reflection order.
        public ImageSourceData(
            GeodesicSource source,
            ReceiverBank receiverBank,
            DirectSound.DirectSound directSound,
            Scene scene,
            int[] bandRange,
            int maxOrder)
        {
            int bandCount = 8;
            if (bandRange == null
                || bandRange.Length != 2
                || bandRange[0] < 0
                || bandRange[1] >= bandCount
                || bandRange[0] > bandRange[1])
            {
                throw new ArgumentOutOfRangeException(
                    nameof(bandRange),
                    "Provide an inclusive spectral band range from 0 through " + (bandCount - 1) + ".");
            }

            SelectedBands = new int[bandRange[1] - bandRange[0] + 1];
            for (int i = 0; i < SelectedBands.Length; i++)
            {
                SelectedBands[i] = i + bandRange[0];
            }

            _validPaths = new List<SpecularPath>[receiverBank.Count];
            _maxOrder = maxOrder;
            _source = source;
            _sources = new GeodesicSource[] { _source };
            _bandCount = _source.BandCount;
            _receivers = new Point[receiverBank.Count];
            for (int i = 0; i < receiverBank.Count; i++)
            {
                _receivers[i] = receiverBank.Origin(i);
            }

            _scene = scene;
            _directTimesS = new double[receiverBank.Count];
            for (int q = 0; q < receiverBank.Count; q++)
            {
                _directTimesS[q] = directSound.ArrivalTimeS(q);
            }
        }

        public List<SpecularPath>[] Paths => _validPaths;

        // -- [IMG-02] Poll image-source worker threads ----------------------------------------- --
        // Reports running status and rethrows any unhandled worker exception once threads stop.
        public override ThreadState ThreadState()
        {
            foreach (Thread worker in _workers)
            {
                if (worker != null && worker.IsAlive)
                {
                    return System.Threading.ThreadState.Running;
                }
            }

            Exception error = Volatile.Read(ref _calculationError);
            if (error != null)
            {
                _threadPaths = null;
                ExceptionDispatchInfo.Capture(error).Throw();
            }

            return System.Threading.ThreadState.Stopped;
        }

        // -- [IMG-03] Launch exhaustive image-source search ------------------------------------ --
        // Partitions scene surfaces across worker threads to enumerate image-source trees.
        public void Begin()
        {
            _calculationError = null;
            _processorCount = Environment.ProcessorCount;
            _threadPaths = new List<SpecularPath>[_receivers.Length, _processorCount];
            _threadSources = new GeodesicSource[_processorCount];
            int surfaceCount = _scene.ObjectCount;
            _currentSurfaces = new int[_processorCount];
            _randoms = new Random[_processorCount];
            _workers = new Thread[_processorCount];
            _elementCount = _scene.ObjectCount;
            surfaceCount *= _sources.Length;

            for (int i = 0; i < _receivers.Length; i++)
            {
                _validPaths[i] = new List<SpecularPath>();
            }

            for (int p = 0; p < _processorCount; p++)
            {
                for (int i = 0; i < _receivers.Length; i++)
                {
                    _threadPaths[i, p] = new List<SpecularPath>();
                }

                int start = (int)Math.Floor((double)p * surfaceCount / _processorCount);
                int end = p == _processorCount - 1 ? surfaceCount : (p + 1) * surfaceCount / _processorCount;

                CalculationParameters parameters = new CalculationParameters(
                    start,
                    end,
                    p,
                    _scene.RandomGenerator.Next());
                ParameterizedThreadStart threadStart = new ParameterizedThreadStart(delegate
                {
                    try
                    {
                        Calculate(parameters);
                    }
                    catch (Exception error)
                    {
                        Interlocked.CompareExchange(ref _calculationError, error, null);
                    }
                });
                _workers[p] = new Thread(threadStart);
                _workers[p].Start();
            }
        }

        // -- [IMG-04] Traverse assigned root surfaces ------------------------------------------ --
        // Runs recursive image-source traversal for the surface range assigned to one thread.
        public void Calculate(object state)
        {
            CalculationParameters parameters = (CalculationParameters)state;
            _randoms[parameters.ThreadIndex] = new Random(parameters.RandomSeed);
            int[] sequence = new int[1];
            for (_currentSurfaces[parameters.ThreadIndex] = 0;
                _currentSurfaces[parameters.ThreadIndex] < parameters.EndIndex - parameters.StartIndex;
                _currentSurfaces[parameters.ThreadIndex]++)
            {
                if (Volatile.Read(ref _calculationError) != null)
                {
                    return;
                }

                List<Point[]> images = new List<Point[]>();
                int element = _currentSurfaces[parameters.ThreadIndex] + parameters.StartIndex;
                _threadSources[parameters.ThreadIndex] = _sources[element / _elementCount];
                sequence[0] = element % _elementCount;
                TraverseOrders(0, sequence, parameters.ThreadIndex, images);
            }
        }

        // -- [IMG-05] Validate candidate reflection sequences ---------------------------------- --
        // Evaluates exact image-source geometry and energy for ray-discovered surface sequences.
        public void LookupSequences(List<int[]>[] sequences)
        {
            _calculationError = null;
            for (int r = 0; r < _receivers.Length; r++)
            {
                if (_validPaths[r] == null)
                {
                    _validPaths[r] = new List<SpecularPath>();
                }
            }

            _processorCount = Environment.ProcessorCount;
            _threadPaths = new List<SpecularPath>[_receivers.Length, _processorCount];
            _threadSources = new GeodesicSource[_processorCount];
            _currentSurfaces = new int[_processorCount];
            _randoms = new Random[_processorCount];
            Random seedGenerator = new Random();
            for (int thread = 0; thread < _processorCount; thread++)
            {
                _randoms[thread] = new Random(seedGenerator.Next());
            }

            _workers = new Thread[_processorCount];
            for (int r = 0; r < _receivers.Length; r++)
            {
                for (int p = 0; p < _processorCount; p++)
                {
                    _threadPaths[r, p] = new List<SpecularPath>();
                    CalculationParameters parameters = new CalculationParameters(
                        p * sequences[r].Count / _processorCount,
                        (p + 1) * sequences[r].Count / _processorCount,
                        p,
                        seedGenerator.Next());
                    ParameterizedThreadStart threadStart = new ParameterizedThreadStart(delegate
                    {
                        try
                        {
                            foreach (GeodesicSource source in _sources)
                            {
                                _threadSources[parameters.ThreadIndex] = source;
                                for (int i = parameters.StartIndex; i < parameters.EndIndex; i++)
                                {
                                    if (Volatile.Read(ref _calculationError) != null)
                                    {
                                        return;
                                    }

                                    ValidateSequence(sequences[r][i], parameters.ThreadIndex, r);
                                }
                            }
                        }
                        catch (Exception error)
                        {
                            Interlocked.CompareExchange(ref _calculationError, error, null);
                        }
                    });
                    _workers[p] = new Thread(threadStart);
                    _workers[p].Start();
                }

                do
                {
                    Thread.Sleep(1000);
                    if (ThreadState() != System.Threading.ThreadState.Running)
                    {
                        break;
                    }
                }
                while (true);

                for (int t = 0; t < _processorCount; t++)
                {
                    _validPaths[r].AddRange(_threadPaths[r, t]);
                    _threadPaths[r, t] = null;
                }
            }

            _threadPaths = null;
        }

        // -- [IMG-06] Merge thread-local image-source paths ------------------------------------ --
        // Consolidates per-thread specular path lists into the receiver path arrays.
        public void CombineThreadLocalResults()
        {
            ThreadState();
            if (_threadPaths == null)
            {
                return;
            }

            for (int i = 0; i < _receivers.Length; i++)
            {
                for (int p = 0; p < _processorCount; p++)
                {
                    _validPaths[i].AddRange(_threadPaths[i, p]);
                    _threadPaths[i, p] = null;
                }
            }

            _threadPaths = null;
        }

        // -- [IMG-07] Compute spherical wavefront spreading ------------------------------------ --
        // Propagates spherical wavefront curvature along each reflection leg to obtain spreading.
        public double ComputeSpreadingRecursion(
            int pathIndex,
            int reflectionIndex,
            List<Point[]> pathVertices,
            int[] sequence,
            double soundSpeedMPerS,
            double[] timeLimitsS,
            ref double curvaturePerM)
        {
            double h = reflectionIndex > 0
                ? ComputeSpreadingRecursion(
                    pathIndex,
                    reflectionIndex - 1,
                    pathVertices,
                    sequence,
                    soundSpeedMPerS,
                    timeLimitsS,
                    ref curvaturePerM)
                : 1;

            if (reflectionIndex == 0)
            {
                double firstLegM = (pathVertices[pathIndex][reflectionIndex + 1]
                    - pathVertices[pathIndex][reflectionIndex]).Length();
                curvaturePerM = 1.0 / firstLegM;
            }

            double legM = 0;
            if (reflectionIndex == 0)
            {
                legM += (pathVertices[pathIndex][reflectionIndex]
                    - pathVertices[pathIndex][reflectionIndex + 1]).Length();
                timeLimitsS[0] += legM / soundSpeedMPerS;
                timeLimitsS[1] += legM / soundSpeedMPerS;
                legM = 0;
            }

            legM += (pathVertices[pathIndex][reflectionIndex + 1]
                - pathVertices[pathIndex][reflectionIndex + 2]).Length();
            timeLimitsS[0] += legM / soundSpeedMPerS;
            timeLimitsS[1] += legM / soundSpeedMPerS;
            curvaturePerM = ProjectWavefront(legM, curvaturePerM);

            if (reflectionIndex < sequence.Length - 1)
            {
                return h;
            }

            h *= Math.Sqrt(Math.Abs((1 / (4 * Math.PI)) * (curvaturePerM * curvaturePerM)));
            return h;
        }

        // -- [IMG-08] Compute attenuated reflection factors ------------------------------------ --
        // Evaluates spreading and air attenuation across all 8 bands for each valid image path.
        public double[][] ComputeAttenuationFactors(
            List<Point[]> pathVertices,
            int[] sequence,
            double soundSpeedMPerS,
            out double[][] timesS)
        {
            List<double[]> factors = new List<double[]>();
            List<double> minTimesS = new List<double>();
            List<double> maxTimesS = new List<double>();
            for (int i = 0; i < pathVertices.Count; i++)
            {
                if (pathVertices[i] == null)
                {
                    continue;
                }

                double[] timeLimitsS = new double[2];
                double initialCurvaturePerM = double.Epsilon;
                double spreading = Math.Abs(ComputeSpreadingRecursion(
                    i,
                    sequence.Length - 1,
                    pathVertices,
                    sequence,
                    soundSpeedMPerS,
                    timeLimitsS,
                    ref initialCurvaturePerM));
                double[] bandFactors = new double[_bandCount];
                for (int band = 0; band < _bandCount; band++)
                {
                    double airFactor = Math.Sqrt(Math.Pow(
                        10,
                        -0.1 * _scene.AttenuationDbPerM()[band]
                        * _scene.SoundSpeedMPerS()
                        * 0.5 * (timeLimitsS[0] + timeLimitsS[1])));
                    bandFactors[band] = spreading * airFactor;
                }

                factors.Add(bandFactors);
                minTimesS.Add(Math.Min(timeLimitsS[0], timeLimitsS[1]));
                maxTimesS.Add(Math.Max(timeLimitsS[0], timeLimitsS[1]));
            }

            timesS = new double[2][] { minTimesS.ToArray(), maxTimesS.ToArray() };
            return factors.ToArray();
        }

        // -- [IMG-09] Assemble directional pressure impulse ------------------------------------ --
        // Combines attenuation factors with source power into pressure components per band.
        public double[][][] ComputePressureComponents(
            double[][] factors,
            List<Point[]> pathVertices,
            int[] sequence,
            double[][] timesS,
            out double minTimeS,
            int threadIndex)
        {
            minTimeS = timesS[0].Min();
            double[][][] components = new double[7][][];

            pathVertices.RemoveAll(item => item == null);

            int sampleCount = Math.Max(1, (int)Math.Ceiling((timesS[1].Max() - timesS[0].Min()) * 44100));
            for (int j = 0; j < 7; j++)
            {
                components[j] = new double[_bandCount][];
                for (int band = 0; band < _bandCount; band++)
                {
                    components[j][band] = new double[sampleCount];
                }
            }

            for (int i = 0; i < pathVertices.Count; i++)
            {
                if (pathVertices[i] == null)
                {
                    continue;
                }

                Vector arrivalDir = pathVertices[i][sequence.Length] - pathVertices[i][sequence.Length + 1];
                arrivalDir.Normalize();
                Vector emissionDir = pathVertices[i][1] - pathVertices[i][0];
                emissionDir.Normalize();
                GeodesicSource activeSource = _threadSources == null ? _source : _threadSources[threadIndex];
                _ = _randoms[threadIndex].Next();
                double[] sourcePressuresPa = activeSource
                    .DirectPowerW()
                    .Select(power => AcousticMath.PressureFromEnergy(power, _scene.Impedance()))
                    .ToArray();

                double midTimeS = (timesS[0][i] + timesS[1][i]) * 0.5;
                int sampleIndex = (int)Math.Floor(44100 * (midTimeS - minTimeS));
                for (int band = 0; band < _bandCount; band++)
                {
                    double pressurePa = factors[i][band] * sourcePressuresPa[band];
                    components[0][band][sampleIndex] += pressurePa;
                    double wx = Math.Sqrt(Math.Abs(arrivalDir.Dx));
                    double wy = Math.Sqrt(Math.Abs(arrivalDir.Dy));
                    double wz = Math.Sqrt(Math.Abs(arrivalDir.Dz));
                    if (arrivalDir.Dx > 0)
                    {
                        components[1][band][sampleIndex] += pressurePa * wx;
                    }
                    else
                    {
                        components[2][band][sampleIndex] += pressurePa * wx;
                    }

                    if (arrivalDir.Dy > 0)
                    {
                        components[3][band][sampleIndex] += pressurePa * wy;
                    }
                    else
                    {
                        components[4][band][sampleIndex] += pressurePa * wy;
                    }

                    if (arrivalDir.Dz > 0)
                    {
                        components[5][band][sampleIndex] += pressurePa * wz;
                    }
                    else
                    {
                        components[6][band][sampleIndex] += pressurePa * wz;
                    }
                }
            }

            return components;
        }

        // -- [IMG-10] Recursively mirror image sources ----------------------------------------- --
        // Mirrors previous images across each scene object up to the configured maximum order.
        private void TraverseOrders(int reflectionIndex, int[] sequence, int threadIndex, List<Point[]> parentImages)
        {
            if (Volatile.Read(ref _calculationError) != null)
            {
                return;
            }

            Array.Resize(ref sequence, reflectionIndex + 1);
            int objectCount = reflectionIndex == 0 ? 1 : _elementCount;
            for (int q = 0; q < objectCount; q++)
            {
                List<Point[]> images = new List<Point[]>();
                if (reflectionIndex < _maxOrder)
                {
                    if (reflectionIndex > 0)
                    {
                        sequence[reflectionIndex] = q;
                    }

                    if (parentImages.Count == 0)
                    {
                        parentImages.Add(new Point[0]);
                    }

                    for (int r = 0; r < parentImages.Count; r++)
                    {
                        Point[] nextImages = new Point[parentImages[r].Length + 1];
                        for (int i = 0; i < parentImages[r].Length; i++)
                        {
                            nextImages[i] = parentImages[r][i];
                        }

                        if (reflectionIndex > 0 && sequence[reflectionIndex] != sequence[sequence.Length - 1])
                        {
                            continue;
                        }

                        Point[] cloned = nextImages.Clone() as Point[];
                        Point mirrorOrigin = reflectionIndex > 0
                            ? parentImages[r][parentImages[r].Length - 1]
                            : _threadSources[threadIndex].Origin;
                        cloned[reflectionIndex] = _scene.MirrorImage(
                            mirrorOrigin,
                            0,
                            _scene.ObjectMembers[sequence[reflectionIndex]][0]);
                        images.Add(cloned);
                        EvaluateImages(images.ToArray(), sequence, threadIndex);
                        if (reflectionIndex + 1 < _maxOrder)
                        {
                            TraverseOrders(reflectionIndex + 1, sequence, threadIndex, images);
                        }
                    }
                }
            }
        }

        // -- [IMG-11] Trace and verify image-source legs --------------------------------------- --
        // Back-traces vertices from receiver to source, checks occlusion, and stores valid hits.
        private void EvaluateImages(Point[][] images, int[] sequence, int threadIndex, int singleReceiverIndex = -1)
        {
            GeodesicSource source = _threadSources[threadIndex];
            int endReceiver = singleReceiverIndex < 0 ? _receivers.Length : singleReceiverIndex + 1;

            for (int receiverIndex = singleReceiverIndex < 0 ? 0 : singleReceiverIndex;
                receiverIndex < endReceiver;
                receiverIndex++)
            {
                if (Volatile.Read(ref _calculationError) != null)
                {
                    return;
                }

                double soundSpeedMPerS = _scene.SoundSpeedMPerS();
                int[] polygonSequence = new int[sequence.Length];
                List<Point[]> pathVertices = new List<Point[]>();
                Point startPoint = source.Origin;
                Point endPoint = _receivers[receiverIndex];

                for (int r = 0; r < images.Length; r++)
                {
                    Point[] path = new Point[sequence.Length + 2];
                    path[0] = startPoint;
                    path[path.Length - 1] = endPoint;

                    for (int q = sequence.Length - 1; q >= 0; q--)
                    {
                        if (!IntersectLeg(
                            path[q + 2],
                            images[r][q],
                            sequence[q],
                            ref path[q + 1],
                            ref polygonSequence[q],
                            threadIndex))
                        {
                            path = null;
                            break;
                        }
                    }

                    pathVertices.Add(path);
                }

                if (pathVertices.Count(item => item != null) == 0)
                {
                    continue;
                }

                for (int r = 0; r < pathVertices.Count; r++)
                {
                    if (pathVertices[r] == null)
                    {
                        continue;
                    }

                    for (int i = 0; i < pathVertices[r].Length - 2; i++)
                    {
                        Vector d1 = pathVertices[r][i] - pathVertices[r][i + 1];
                        Vector d2 = pathVertices[r][i + 2] - pathVertices[r][i + 1];
                        Vector normal = _scene.Normal(_scene.ObjectMembers[sequence[i]][0]);
                        d1.Normalize();
                        d2.Normalize();
                        if (Math.Sign(GeometryMath.Dot(normal, d1)) != Math.Sign(GeometryMath.Dot(normal, d2)))
                        {
                            pathVertices[r] = null;
                            break;
                        }

                        if (i == pathVertices[r].Length - 3
                            && IsFinalLegOccluded(pathVertices[r][0], pathVertices[r][1], threadIndex))
                        {
                            pathVertices[r] = null;
                            break;
                        }
                    }
                }

                if (pathVertices.Count(item => item != null) == 0 || pathVertices.Count == 0)
                {
                    continue;
                }

                double[][] factors = ComputeAttenuationFactors(
                    pathVertices,
                    sequence,
                    soundSpeedMPerS,
                    out double[][] timesS);
                double[][][] components = ComputePressureComponents(
                    factors,
                    pathVertices,
                    sequence,
                    timesS,
                    out _,
                    threadIndex);

                pathVertices.RemoveAll(item => item == null);
                double[] pressuresPa = new double[_bandCount];
                for (int band = 0; band < _bandCount; band++)
                {
                    pressuresPa[band] = components[0][band][0];
                }

                _threadPaths[receiverIndex, threadIndex].Add(new SpecularPath(
                    pathVertices[0],
                    sequence,
                    polygonSequence,
                    _scene,
                    source,
                    soundSpeedMPerS,
                    pressuresPa,
                    ref _directTimesS[receiverIndex],
                    _randoms[threadIndex].Next(),
                    SelectedBands));
            }
        }

        private double ProjectWavefront(double distanceM, double curvaturePerM)
        {
            double radiusM = curvaturePerM == double.PositiveInfinity ? 0 : 1 / curvaturePerM;
            radiusM += distanceM;
            return radiusM == double.PositiveInfinity ? 0 : 1 / radiusM;
        }

        // -- [IMG-12] Evaluate candidate reflection sequence ----------------------------------- --
        // Mirrors the source sequentially across a candidate surface sequence and verifies it.
        private bool ValidateSequence(int[] sequence, int threadIndex, int receiverIndex)
        {
            Point refPoint = _threadSources[threadIndex].Origin;
            Point[] images = new Point[sequence.Length];
            for (int q = 0; q < sequence.Length; q++)
            {
                images[q] = _scene.MirrorImage(refPoint, 0, _scene.ObjectMembers[sequence[q]][0]);
                refPoint = new Point(images[q].X, images[q].Y, images[q].Z);
            }

            EvaluateImages(new Point[1][] { images }, sequence, threadIndex, receiverIndex);
            return true;
        }

        // -- [IMG-13] Check source-to-reflection occlusion ------------------------------------- --
        // Tests whether any scene polygon blocks the first leg from source to initial reflection.
        private bool IsFinalLegOccluded(Point sourcePoint, Point endPoint, int threadIndex)
        {
            Vector direction = sourcePoint - endPoint;
            double segmentLengthM = direction.Length();
            direction.Normalize();
            Ray ray = new Ray(endPoint, direction, threadIndex, _randoms[threadIndex].Next());

            _scene.Shoot(ray, 0, out IntersectionEvent hit);
            if (!hit.HasHit)
            {
                return false;
            }

            return hit.DistanceM < segmentLengthM;
        }

        // -- [IMG-14] Intersect reflection leg with object ------------------------------------- --
        // Shoots a back-traced ray toward an image point and verifies it hits the expected object.
        private bool IntersectLeg(
            Point origin,
            Point targetPoint,
            int expectedObjectIndex,
            ref Point hitPoint,
            ref int polygonIndex,
            int threadIndex)
        {
            Vector direction = targetPoint - origin;
            double lengthM = direction.Length();
            direction /= lengthM;
            Ray ray = new Ray(origin, direction, threadIndex, _randoms[threadIndex].Next());

            _scene.Shoot(ray, 0, out IntersectionEvent hit);
            if (hit.DistanceM < 0.000001)
            {
                return false;
            }

            if (expectedObjectIndex != _scene.ObjectIndex(hit.PolygonIndex))
            {
                return false;
            }

            polygonIndex = hit.PolygonIndex;
            hitPoint = hit.HitPoint;
            return true;
        }
    }
}

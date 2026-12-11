// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.RayTracing;
using PachyTusk.Engine.Result;

namespace PachyTusk.Engine.Receiver
{
    public sealed class DirectionalReceiver : ReceiverSphere, IDisposable
    {
        public readonly DirectionalSettings Settings;
        public readonly HealpixGrid ArrivalGrid;
        public readonly HealpixGrid DepartureGrid;
        public readonly HealpixGrid NoiseGrid;
        public readonly double CutoffTimeS;
        public readonly double DirectTimeS;

        private readonly int _lateBinCount;
        private readonly float[] _late;
        private readonly object[] _lateLocks;
        private readonly ThreadLocal<List<Arrival>> _early =
            new ThreadLocal<List<Arrival>>(() => new List<Arrival>(), true);
        private readonly double[] _batchOmni;
        private readonly double[] _batchDirectional;
        private readonly double[] _assigned;
        private readonly object[] _batchLocks;
        private double _scale = 1;
        private bool _finished;
        private List<Arrival> _merged;

        // -- [RCV-01] Construct directional receiver ------------------------------------------- --
        // Allocates HEALPix grids, early thread-local buffers, late bins, and noise accumulators.
        public DirectionalReceiver(
            Point center,
            Point sourceCenter,
            double[] attenuationDbPerM,
            double soundSpeedMPerS,
            int sampleRateHz,
            double cutoffTimeS,
            DirectionalSettings settings)
            : base(center, attenuationDbPerM, soundSpeedMPerS, sampleRateHz)
        {
            if (attenuationDbPerM.Length != Bands.Count)
            {
                throw new NotSupportedException("The directional receiver supports octave bands only.");
            }

            Settings = settings ?? new DirectionalSettings();
            ArrivalGrid = new HealpixGrid(Settings.ArrivalNside);
            DepartureGrid = new HealpixGrid(Settings.DepartureNside);
            CutoffTimeS = cutoffTimeS;
            _lateBinCount = (int)Math.Ceiling(CutoffTimeS / Settings.LateBinS);
            _late = new float[(long)_lateBinCount
                * ArrivalGrid.DirectionBinCount
                * DepartureGrid.DirectionBinCount
                * Bands.Count];
            _lateLocks = Enumerable.Range(0, _lateBinCount).Select(_ => new object()).ToArray();
            NoiseGrid = new HealpixGrid(Settings.NoiseNside);
            DirectTimeS = Math.Sqrt(
                SquaredDistanceM2(center.X, center.Y, center.Z, sourceCenter.X, sourceCenter.Y, sourceCenter.Z))
                / soundSpeedMPerS;
            _batchOmni = new double[DirectionalSettings.NoiseBatches * Bands.Count * _lateBinCount];
            _batchDirectional = new double[DirectionalSettings.NoiseBatches
                * Bands.Count
                * NoiseGrid.DirectionBinCount
                * 2];
            _assigned = new double[DirectionalSettings.NoiseBatches * Bands.Count];
            _batchLocks = Enumerable.Range(0, DirectionalSettings.NoiseBatches * Bands.Count)
                .Select(_ => new object())
                .ToArray();
        }

        public int NoiseBatches => DirectionalSettings.NoiseBatches;

        public double EnergyScale => _scale;

        public int LateBinCount => _lateBinCount;

        public float[] LateRaw => _late;

        // -- [RCV-02] Install directional receivers into bank ---------------------------------- --
        // Replaces each stationary receiver in the bank with a DirectionalReceiver at its point.
        public static DirectionalReceiver[] Install(
            ReceiverBank bank,
            Scene scene,
            Point source,
            DirectionalSettings settings)
        {
            DirectionalReceiver[] list = new DirectionalReceiver[bank.Receivers.Length];
            for (int i = 0; i < list.Length; i++)
            {
                Point point = bank.Receivers[i].Origin;
                list[i] = new DirectionalReceiver(
                    point,
                    source,
                    scene.AttenuationDbPerM(),
                    scene.SoundSpeedMPerS(),
                    bank.SampleRateHz,
                    bank.CutoffTimeS,
                    settings);
                bank.Receivers[i] = list[i];
            }

            return list;
        }

        public int BatchOf(int primaryIndex)
        {
            return primaryIndex < 0
                ? -1
                : (primaryIndex / SimulationSettings.RaysPerTurn) % DirectionalSettings.NoiseBatches;
        }

        // -- [RCV-03] Record broadband ray crossing -------------------------------------------- --
        // Computes track-length energy for each octave band of a crossing broadband ray leg.
        public override void CheckBroadbandRay(BroadbandRay ray, Point endPoint)
        {
            double mx = ray.X - Origin.X;
            double my = ray.Y - Origin.Y;
            double mz = ray.Z - Origin.Z;
            double b = GeometryMath.Dot(mx, my, mz, ray.Dx, ray.Dy, ray.Dz);
            double c = GeometryMath.Dot(mx, my, mz, mx, my, mz) - RadiusSquaredM2;
            if (c > 0 && b > 0)
            {
                return;
            }

            double discriminant = b * b - c;
            if (discriminant < 0)
            {
                return;
            }

            double t1 = -b - Math.Sqrt(discriminant);
            double t2 = -b + Math.Sqrt(discriminant);
            double t = (t1 + t2) * 0.5;
            if (!(t > 0 && t * t < SquaredDistanceM2(endPoint.X, endPoint.Y, endPoint.Z, ray.X, ray.Y, ray.Z)))
            {
                return;
            }

            double halfChordM = (t2 - t1) * 0.5;
            double rayTimeS = t * InverseSoundSpeedSPerM + ray.TravelTimeS;
            double rayDistanceM = rayTimeS * SoundSpeedMPerS;
            foreach (int group in ray.FrequencyBands)
            {
                int band = group;
                double energy = ray.Energy[band]
                    * Math.Pow(10, -0.1 * AttenuationDbPerM[band] * rayDistanceM)
                    * SizeModifier
                    * halfChordM
                    * MediumLoss(ray, band, t);
                AddArrival(
                    rayTimeS,
                    band,
                    energy,
                    -ray.Dx,
                    -ray.Dy,
                    -ray.Dz,
                    ray.DepartureX,
                    ray.DepartureY,
                    ray.DepartureZ,
                    ray.PrimaryIndex);
            }
        }

        // -- [RCV-04] Record single-band ray crossing ------------------------------------------ --
        // Computes track-length energy for one crossing band ray leg and records arrival data.
        public override void CheckRay(BandRay ray, Point endPoint)
        {
            double mx = ray.X - Origin.X;
            double my = ray.Y - Origin.Y;
            double mz = ray.Z - Origin.Z;
            double b = GeometryMath.Dot(mx, my, mz, ray.Dx, ray.Dy, ray.Dz);
            double c = GeometryMath.Dot(mx, my, mz, mx, my, mz) - RadiusSquaredM2;
            if (c > 0 && b > 0)
            {
                return;
            }

            double discriminant = b * b - c;
            if (discriminant < 0)
            {
                return;
            }

            double t1 = -b - Math.Sqrt(discriminant);
            double t2 = -b + Math.Sqrt(discriminant);
            double t = (t1 + t2) * 0.5;
            if (!(t > 0 && t * t < SquaredDistanceM2(endPoint.X, endPoint.Y, endPoint.Z, ray.X, ray.Y, ray.Z)))
            {
                return;
            }

            double halfChordM = (t2 - t1) * 0.5;
            double rayTimeS = t * InverseSoundSpeedSPerM + ray.TravelTimeS;
            double energy = ray.Energy
                * Math.Pow(10, -0.1 * AttenuationDbPerM[ray.BandIndex] * rayTimeS * SoundSpeedMPerS)
                * SizeModifier
                * halfChordM
                * MediumLoss(ray, ray.BandIndex, t);
            AddArrival(
                rayTimeS,
                ray.BandIndex,
                energy,
                -ray.Dx,
                -ray.Dy,
                -ray.Dz,
                ray.DepartureX,
                ray.DepartureY,
                ray.DepartureZ,
                ray.PrimaryIndex);
        }

        public double BatchOmniRaw(int batch, int band, int timeBin)
        {
            return _batchOmni[(batch * Bands.Count + band) * _lateBinCount + timeBin];
        }

        public double BatchDirectionalRaw(int batch, int band, int directionBin, int window)
        {
            return _batchDirectional[((batch * Bands.Count + band) * NoiseGrid.DirectionBinCount + directionBin) * 2
                + window];
        }

        // -- [RCV-05] Finalize and sort early arrivals ----------------------------------------- --
        // Sets the 1 / primaryRays scale, merges thread-local early arrivals, and disposes TLS.
        public void Finish(int primaryRays)
        {
            if (_finished)
            {
                throw new InvalidOperationException("Finish called twice.");
            }

            _scale = 1.0 / primaryRays;
            _finished = true;
            _merged = _early.Values.SelectMany(list => list).ToList();
            _merged.Sort((first, second) => first.TimeS.CompareTo(second.TimeS));
            _early.Dispose();
        }

        public void Dispose()
        {
            if (!_finished)
            {
                _early.Dispose();
            }
        }

        // -- [RCV-06] Return scaled early arrival list ----------------------------------------- --
        // Scales merged early arrivals by 1 / primaryRays after Finish has been called.
        public List<Arrival> EarlyArrivals()
        {
            if (!_finished)
            {
                throw new InvalidOperationException("Call Finish(primaryRays) first.");
            }

            return _merged.Select(arrival =>
            {
                arrival.Energy = (float)(arrival.Energy * _scale);
                return arrival;
            }).ToList();
        }

        public double Late(int timeBin, int arrivalBin, int departureBin, int band)
        {
            long index = (((long)timeBin * ArrivalGrid.DirectionBinCount + arrivalBin)
                * DepartureGrid.DirectionBinCount + departureBin) * Bands.Count + band;
            return _late[index] * _scale;
        }

        // -- [RCV-07] Route arrival to early list or late grid --------------------------------- --
        // Logs batch noise stats and appends early hits or accumulates late HEALPix bins.
        private void AddArrival(
            double timeS,
            int band,
            double energy,
            double arrivalX,
            double arrivalY,
            double arrivalZ,
            double departureX,
            double departureY,
            double departureZ,
            int primaryIndex)
        {
            int sample = (int)(timeS * SampleRateHz);
            if (sample < 0 || sample >= (int)(CutoffTimeS * SampleRateHz))
            {
                return;
            }

            AddBatchArrival(timeS, band, energy, arrivalX, arrivalY, arrivalZ, primaryIndex);
            if (timeS < DirectTimeS + Settings.EarlyWindowS)
            {
                _early.Value.Add(new Arrival
                {
                    TimeS = (float)timeS,
                    Band = (byte)band,
                    Energy = (float)energy,
                    ArrivalX = (float)arrivalX,
                    ArrivalY = (float)arrivalY,
                    ArrivalZ = (float)arrivalZ,
                    DepartureX = (float)departureX,
                    DepartureY = (float)departureY,
                    DepartureZ = (float)departureZ,
                });
                return;
            }

            int timeBin = Math.Min(_lateBinCount - 1, (int)(timeS / Settings.LateBinS));
            int arrivalBin = ArrivalGrid.DirectionBin(arrivalX, arrivalY, arrivalZ);
            int departureBin = (departureX == 0 && departureY == 0 && departureZ == 0)
                ? 0
                : DepartureGrid.DirectionBin(departureX, departureY, departureZ);
            long index = (((long)timeBin * ArrivalGrid.DirectionBinCount + arrivalBin)
                * DepartureGrid.DirectionBinCount + departureBin) * Bands.Count + band;
            lock (_lateLocks[timeBin])
            {
                _late[index] += (float)energy;
            }
        }

        // -- [RCV-08] Accumulate per-batch noise statistics ------------------------------------ --
        // Updates raw omnidirectional and directional batch energy accumulators under lock.
        private void AddBatchArrival(
            double timeS,
            int band,
            double energy,
            double arrivalX,
            double arrivalY,
            double arrivalZ,
            int primaryIndex)
        {
            int batch = BatchOf(primaryIndex);
            int key = batch * Bands.Count + band;
            int timeBin = Math.Min(_lateBinCount - 1, (int)(timeS / Settings.LateBinS));
            int directionBin = NoiseGrid.DirectionBin(arrivalX, arrivalY, arrivalZ);
            int window = timeS < DirectTimeS + 0.080 ? 0 : 1;
            lock (_batchLocks[key])
            {
                _assigned[key] += energy;
                _batchOmni[key * _lateBinCount + timeBin] += energy;
                _batchDirectional[(key * NoiseGrid.DirectionBinCount + directionBin) * 2 + window] += energy;
            }
        }
    }
}

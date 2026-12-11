// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Linq;
using PachyTusk.Engine.Result;

namespace PachyTusk.Synthesis
{
    public sealed class SourceDirectivity
    {
        public const double FloorDb = -60;

        private readonly double[] _elevations;
        private readonly int _azimuthCount;
        private readonly double[][][] _ringDb;

        // -- [SYN-37] Construct source directivity grid ---------------------------------------- --
        // Validates grid dimensions and 8-band dB gains, unpacking rings and poles with floor.
        public SourceDirectivity(
            int horizontal,
            int vertical,
            double[][] pointsDb,
            double gainDb = 0,
            Orientation orientation = null)
        {
            _elevations = Directions.Elevations(vertical);
            _azimuthCount = Directions.Azimuths(horizontal).Length;
            int pointCount = Directions.GridCount(horizontal, vertical);
            if (pointsDb == null
                || pointsDb.Length != Bands.Count
                || pointsDb.Any(pattern => pattern == null || pattern.Length != pointCount))
            {
                throw new ArgumentException($"provide {Bands.Count} bands x {pointCount} points.");
            }

            if (pointsDb.Any(pattern => pattern.Any(double.IsNaN)))
            {
                throw new ArgumentException("NaN in source data.");
            }

            GainDb = gainDb;
            Orientation = orientation ?? Orientation.None;
            _ringDb = new double[Bands.Count][][];
            for (int b = 0; b < Bands.Count; b++)
            {
                _ringDb[b] = new double[_elevations.Length][];
                for (int r = 0, k = 0; r < _elevations.Length; r++)
                {
                    bool isPole = r == 0 || r == _elevations.Length - 1;
                    _ringDb[b][r] = new double[_azimuthCount];
                    for (int a = 0; a < _azimuthCount; a++)
                    {
                        _ringDb[b][r][a] = Math.Max(FloorDb, pointsDb[b][isPole ? k : k + a]);
                    }

                    k += isPole ? 1 : _azimuthCount;
                }
            }
        }

        public double GainDb { get; }

        public Orientation Orientation { get; }

        public static SourceDirectivity Omni()
        {
            return new SourceDirectivity(
                1,
                1,
                Enumerable.Range(0, Bands.Count).Select(_ => new double[6]).ToArray());
        }

        // -- [SYN-38] Interpolate local source grid gain in dB --------------------------------- --
        // Bilinearly interpolates grid gain in (elevation, azimuth) in the source local frame.
        public double LocalDb(int band, double azimuthDeg, double elevationDeg)
        {
            double[] elevations = _elevations;
            double azimuth = azimuthDeg % 360;
            if (azimuth < 0)
            {
                azimuth += 360;
            }

            double scaledAzimuth = azimuth / 360 * _azimuthCount;
            int index0 = (int)Math.Floor(scaledAzimuth) % _azimuthCount;
            int index1 = (index0 + 1) % _azimuthCount;
            double fractionAzimuth = scaledAzimuth - Math.Floor(scaledAzimuth);
            double RingAt(int ring) =>
                _ringDb[band][ring][index0] * (1 - fractionAzimuth)
                + _ringDb[band][ring][index1] * fractionAzimuth;

            int k = 0;
            while (k < elevations.Length - 2 && elevationDeg < elevations[k + 1])
            {
                k++;
            }

            double fractionElevation = (elevations[k] - elevationDeg) / (elevations[k] - elevations[k + 1]);
            return RingAt(k) * (1 - fractionElevation) + RingAt(k + 1) * fractionElevation;
        }

        // -- [SYN-39] Evaluate world-direction source gain ------------------------------------- --
        // Transforms a world departure vector into local source coordinates and computes gain.
        public double Gain(int band, double x, double y, double z)
        {
            double length = Math.Sqrt(x * x + y * y + z * z);
            Orientation.ToLocal(
                x / length,
                y / length,
                z / length,
                out double localX,
                out double localY,
                out double localZ);
            return Math.Pow(
                10,
                (GainDb + LocalDb(band, Directions.Azimuth(localX, localY), Directions.Elevation(localZ))) / 10);
        }

        // -- [SYN-40] Compute spherical directivity index -------------------------------------- --
        // Integrates energy gain over a 180 x 360 midpoint grid in (z, azimuth) to compute DI.
        public double DirectivityIndex(int band)
        {
            const int elevationSteps = 180;
            const int azimuthSteps = 360;
            double sum = 0;
            for (int i = 0; i < elevationSteps; i++)
            {
                double elevationDeg = Math.Asin(-1 + (i + 0.5) * 2.0 / elevationSteps) * 180 / Math.PI;
                for (int j = 0; j < azimuthSteps; j++)
                {
                    sum += Math.Pow(10, LocalDb(band, (j + 0.5) * 360.0 / azimuthSteps, elevationDeg) / 10);
                }
            }

            return LocalDb(band, 0, 0) - 10 * Math.Log10(sum / (elevationSteps * azimuthSteps));
        }
    }
}

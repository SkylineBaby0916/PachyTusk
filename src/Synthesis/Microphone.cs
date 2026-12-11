// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Linq;
using PachyTusk.Engine.Result;

namespace PachyTusk.Synthesis
{
    public sealed class Microphone
    {
        public const double FloorDb = -60;

        // -- [SYN-19] Construct microphone polar pattern --------------------------------------- --
        // Validates monotonic 0..180 deg angles and 8-band dB gains, clamping to the -60 dB floor.
        public Microphone(string name, double[] anglesDeg, double[][] polarDb)
        {
            if (anglesDeg == null
                || anglesDeg.Length < 2
                || anglesDeg[0] != 0
                || anglesDeg[anglesDeg.Length - 1] != 180)
            {
                throw new ArgumentException("polar angles must run from 0 to 180 deg.");
            }

            for (int i = 1; i < anglesDeg.Length; i++)
            {
                if (!(anglesDeg[i] > anglesDeg[i - 1]))
                {
                    throw new ArgumentException("polar angles must be strictly increasing.");
                }
            }

            if (polarDb == null
                || polarDb.Length != Bands.Count
                || polarDb.Any(pattern => pattern == null || pattern.Length != anglesDeg.Length))
            {
                throw new ArgumentException($"provide {Bands.Count} bands x {anglesDeg.Length} angles.");
            }

            if (polarDb.Any(pattern => pattern.Any(double.IsNaN)))
            {
                throw new ArgumentException("NaN in polar data.");
            }

            Name = name;
            AnglesDeg = (double[])anglesDeg.Clone();
            PolarDb = polarDb.Select(pattern => pattern.Select(v => Math.Max(FloorDb, v)).ToArray()).ToArray();
        }

        public string Name { get; }

        public double[] AnglesDeg { get; }

        public double[][] PolarDb { get; }

        public static Microphone Omni()
        {
            return new Microphone(
                "omnidirectional",
                new double[] { 0, 180 },
                Enumerable.Range(0, Bands.Count).Select(_ => new double[] { 0, 0 }).ToArray());
        }

        // -- [SYN-20] Build first-order microphone preset -------------------------------------- --
        // Samples a + (1 - a) cos(theta) every 1 degree across all 8 octave bands.
        public static Microphone FirstOrder(string name, double coefficient)
        {
            double[] angles = Enumerable.Range(0, 181).Select(i => (double)i).ToArray();
            double[] gainsDb = angles.Select(theta => DirectivityPresets.FirstOrderDb(coefficient, theta)).ToArray();
            return new Microphone(
                name,
                angles,
                Enumerable.Range(0, Bands.Count).Select(_ => (double[])gainsDb.Clone()).ToArray());
        }

        // -- [SYN-21] Interpolate polar gain in decibels --------------------------------------- --
        // Linearly interpolates a band's polar response in dB over off-axis angle in [0, 180] deg.
        public double PatternDb(int band, double thetaDeg)
        {
            double clamped = Math.Max(0, Math.Min(180, thetaDeg));
            double[] angles = AnglesDeg;
            double[] pattern = PolarDb[band];
            int high = Array.BinarySearch(angles, clamped);
            if (high >= 0)
            {
                return pattern[high];
            }

            high = ~high;
            int low = high - 1;
            return pattern[low]
                + (clamped - angles[low]) / (angles[high] - angles[low]) * (pattern[high] - pattern[low]);
        }

        public double Gain(int band, double thetaDeg)
        {
            return Math.Pow(10, PatternDb(band, thetaDeg) / 10);
        }

        // -- [SYN-22] Evaluate gain for arrival vector ----------------------------------------- --
        // Computes linear energy gain from the angle between microphone axis and arrival vector.
        public double Gain(
            int band,
            double axisX,
            double axisY,
            double axisZ,
            double arrivalX,
            double arrivalY,
            double arrivalZ)
        {
            double cosAngle = Math.Max(-1, Math.Min(1, axisX * arrivalX + axisY * arrivalY + axisZ * arrivalZ));
            return Gain(band, Math.Acos(cosAngle) * 180 / Math.PI);
        }

        // -- [SYN-23] Integrate spherical mean microphone gain --------------------------------- --
        // Evaluates half the integral_0^pi g(theta) sin(theta) d theta via 3601-point Simpson rule.
        public double SphericalMean(int band)
        {
            const int steps = 3600;
            double stepRad = Math.PI / steps;
            double sum = 0;
            for (int i = 0; i <= steps; i++)
            {
                double theta = i * stepRad;
                double weight = (i == 0 || i == steps) ? 1 : (i % 2 == 1 ? 4 : 2);
                sum += weight * Math.Pow(10, PatternDb(band, theta * 180 / Math.PI) / 10) * Math.Sin(theta);
            }

            return 0.5 * sum * stepRad / 3;
        }

        public double DirectivityIndex(int band)
        {
            return PatternDb(band, 0) - 10 * Math.Log10(SphericalMean(band));
        }
    }
}

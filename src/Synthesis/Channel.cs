// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Globalization;

namespace PachyTusk.Synthesis
{
    public sealed class Channel
    {
        // -- [SYN-01] Construct normalized output channel -------------------------------------- --
        // Normalizes a non-zero pointing vector and stores the channel label and direction.
        public Channel(string name, double x, double y, double z)
        {
            double length = Math.Sqrt(x * x + y * y + z * z);
            if (!(length > 0))
            {
                throw new ArgumentException("Channel direction must be non-zero.");
            }

            Name = name;
            X = x / length;
            Y = y / length;
            Z = z / length;
        }

        public string Name { get; }

        public double X { get; }

        public double Y { get; }

        public double Z { get; }

        public double AzimuthDeg => Directions.Azimuth(X, Y);

        public double ElevationDeg => Directions.Elevation(Z);

        public static Channel FromAngles(string name, double azimuthDeg, double elevationDeg)
        {
            Directions.Vector(azimuthDeg, elevationDeg, out double x, out double y, out double z);
            return new Channel(name, x, y, z);
        }

        public static string GridName(double azimuthDeg, double elevationDeg)
        {
            string elevationText = "E" + elevationDeg.ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture);
            return Math.Abs(Math.Abs(elevationDeg) - 90) < 1e-9
                ? elevationText
                : elevationText + "_A" + azimuthDeg.ToString("0.#", CultureInfo.InvariantCulture);
        }
    }
}

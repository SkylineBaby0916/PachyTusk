// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Linq;

namespace PachyTusk.Synthesis
{
    public static class Directions
    {
        public const int MaxDivisions = 12;

        public static bool ValidDivisions(double count)
        {
            return count >= 1 && count <= MaxDivisions && count == Math.Floor(count);
        }

        // -- [SYN-02] Convert spherical angles to unit vector ---------------------------------- --
        // Converts Rhino directivity (azimuth, elevation) in degrees to a unit Cartesian vector.
        public static void Vector(double azimuthDeg, double elevationDeg, out double x, out double y, out double z)
        {
            double azimuthRad = azimuthDeg * Math.PI / 180;
            double elevationRad = elevationDeg * Math.PI / 180;
            x = -Math.Cos(elevationRad) * Math.Sin(azimuthRad);
            y = Math.Cos(elevationRad) * Math.Cos(azimuthRad);
            z = Math.Sin(elevationRad);
        }

        // -- [SYN-03] Compute azimuth angle in degrees ----------------------------------------- --
        // Converts horizontal Cartesian coordinates to azimuth in [0, 360) deg from +Y.
        public static double Azimuth(double x, double y)
        {
            double angle = Math.Atan2(-x, y) * 180 / Math.PI;
            if (angle < 0)
            {
                angle += 360;
            }

            return angle >= 360 ? 0 : angle;
        }

        public static double Elevation(double z)
        {
            return Math.Asin(Math.Max(-1, Math.Min(1, z))) * 180 / Math.PI;
        }

        // -- [SYN-04] Generate elevation ring angles ------------------------------------------- --
        // Returns elevation angles from +90 down to -90 deg spaced by 90 / vertical degrees.
        public static double[] Elevations(int vertical)
        {
            if (!ValidDivisions(vertical))
            {
                throw new ArgumentException($"Vertical divisions: must be from 1 to {MaxDivisions}.");
            }

            return Enumerable.Range(0, 2 * vertical + 1).Select(k => 90 - k * 90.0 / vertical).ToArray();
        }

        // -- [SYN-05] Generate azimuth ring angles --------------------------------------------- --
        // Returns azimuth angles starting at 0 deg spaced by 90 / horizontal degrees.
        public static double[] Azimuths(int horizontal)
        {
            if (!ValidDivisions(horizontal))
            {
                throw new ArgumentException($"Horizontal divisions: must be from 1 to {MaxDivisions}.");
            }

            return Enumerable.Range(0, 4 * horizontal).Select(k => k * 90.0 / horizontal).ToArray();
        }

        public static int GridCount(int horizontal, int vertical)
        {
            return 2 + (2 * vertical - 1) * 4 * horizontal;
        }

        // -- [SYN-06] Enumerate directivity grid angles ---------------------------------------- --
        // Generates (azimuth, elevation) pairs ordered north pole, rings top-down, south pole.
        public static List<double[]> Grid(int horizontal, int vertical)
        {
            double[] elevations = Elevations(vertical);
            double[] azimuths = Azimuths(horizontal);
            List<double[]> list = new List<double[]>();
            for (int ring = 0; ring < elevations.Length; ring++)
            {
                if (ring == 0 || ring == elevations.Length - 1)
                {
                    list.Add(new[] { 0, elevations[ring] });
                    continue;
                }

                foreach (double azimuth in azimuths)
                {
                    list.Add(new[] { azimuth, elevations[ring] });
                }
            }

            return list;
        }
    }
}

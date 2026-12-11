// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using PachyTusk.Synthesis;

namespace PachyTusk.Grasshopper.Editor
{
    public static class EditorGeometry
    {
        public const double DegToRad = Math.PI / 180;

        public static readonly double[] MainAxis = { 0, 1, 0 };

        // -- [EDT-31] Convert spherical angles to unit vector ---------------------------------- --
        // Converts azimuth and elevation in degrees into a 3-element world unit direction array.
        public static double[] Direction(double azimuthDeg, double elevationDeg)
        {
            Directions.Vector(azimuthDeg, elevationDeg, out double x, out double y, out double z);
            return new[] { x, y, z };
        }

        public static double AzimuthDeg(double[] vector)
        {
            return Directions.Azimuth(vector[0], vector[1]);
        }

        public static double ElevationDeg(double[] vector)
        {
            return Directions.Elevation(vector[2] / Math.Sqrt(Dot(vector, vector)));
        }

        public static double Dot(double[] first, double[] second)
        {
            return first[0] * second[0] + first[1] * second[1] + first[2] * second[2];
        }

        // -- [EDT-32] Compute 3D vector cross product ------------------------------------------ --
        // Computes the right-handed cross product of two 3-element direction vectors.
        public static double[] Cross(double[] first, double[] second)
        {
            return new[]
            {
                first[1] * second[2] - first[2] * second[1],
                first[2] * second[0] - first[0] * second[2],
                first[0] * second[1] - first[1] * second[0],
            };
        }

        public static double[] Normalize(double[] vector)
        {
            double length = Math.Sqrt(Dot(vector, vector));
            return length > 0
                ? new[] { vector[0] / length, vector[1] / length, vector[2] / length }
                : new double[] { 0, 1, 0 };
        }

        public static double AngleDeg(double[] first, double[] second)
        {
            double cosine = Math.Max(-1, Math.Min(1, Dot(Normalize(first), Normalize(second))));
            return Math.Acos(cosine) / DegToRad;
        }
    }
}

//'Hare: Accelerated Multi-Resolution Ray Tracing (GPL)
//'
//'Copyright (c) 2008 - 2026, Open Research in Acoustical Science and Education, Inc. - a 501(c)3 nonprofit
//'This program is free software; you can redistribute it and/or modify
//'it under the terms of the GNU General Public License as published
//'by the Free Software Foundation; either version 3 of the License, or
//'(at your option) any later version.
//'This program is distributed in the hope that it will be useful,
//'but WITHOUT ANY WARRANTY; without even the implied warranty of
//'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//'GNU General Public License for more details.
//'
//'You should have received a copy of the GNU General Public
//'License along with this program; if not, write to the Free Software
//'Foundation, Inc., 675 Mass Ave, Cambridge, MA 02139, USA.
// Modified for PachyTusk (2026); the methods are described in METHODS.md.

using System;

namespace PachyTusk.Engine.Geometry
{
    internal struct PartitionBounds
    {
        internal double X0;
        internal double Y0;
        internal double Z0;
        internal double X1;
        internal double Y1;
        internal double Z1;

        // -- [GMT-18] Create partition bounds from min and max --------------------------------- --
        // Copies minimum and maximum corner coordinates into an axis-aligned PartitionBounds.
        internal static PartitionBounds From(Point min, Point max)
        {
            return new PartitionBounds
            {
                X0 = min.X,
                Y0 = min.Y,
                Z0 = min.Z,
                X1 = max.X,
                Y1 = max.Y,
                Z1 = max.Z,
            };
        }

        internal static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        // -- [GMT-19] Validate finite non-zero ray --------------------------------------------- --
        // Checks that a ray has finite origin and direction components with non-zero length.
        internal static bool IsValidRay(Ray ray)
        {
            return ray != null
                && IsFinite(ray.X)
                && IsFinite(ray.Y)
                && IsFinite(ray.Z)
                && IsFinite(ray.Dx)
                && IsFinite(ray.Dy)
                && IsFinite(ray.Dz)
                && (ray.Dx != 0 || ray.Dy != 0 || ray.Dz != 0);
        }

        // -- [GMT-20] Intersect ray with partition bounds -------------------------------------- --
        // Clips a ray interval against the axis-aligned box slabs and returns overlap status.
        internal bool Intersect(Ray ray, double limit, out double enter, out double exit)
        {
            enter = 0;
            exit = limit;
            return ClipSlab(ray.X, ray.Dx, X0, X1, ref enter, ref exit)
                && ClipSlab(ray.Y, ray.Dy, Y0, Y1, ref enter, ref exit)
                && ClipSlab(ray.Z, ray.Dz, Z0, Z1, ref enter, ref exit);
        }

        // -- [GMT-21] Clip ray interval on one axis slab --------------------------------------- --
        // Narrows the ray entry and exit parameters against one coordinate slab.
        private static bool ClipSlab(
            double origin,
            double direction,
            double low,
            double high,
            ref double enter,
            ref double exit)
        {
            if (direction == 0)
            {
                return origin >= low && origin <= high;
            }

            double t0 = (low - origin) / direction;
            double t1 = (high - origin) / direction;
            if (t0 > t1)
            {
                double swap = t0;
                t0 = t1;
                t1 = swap;
            }

            enter = Math.Max(enter, t0);
            exit = Math.Min(exit, t1);
            return enter <= exit;
        }
    }
}

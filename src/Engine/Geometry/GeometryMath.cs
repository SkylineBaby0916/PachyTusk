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

namespace PachyTusk.Engine.Geometry
{
    public static class GeometryMath
    {
        // -- [GMT-14] Compute dot and cross products ------------------------------------------- --
        // Computes 3D vector dot products and cross products for geometric queries.
        public static double Dot(Vector a, Vector b)
        {
            return (a.Dx * b.Dx) + (a.Dy * b.Dy) + (a.Dz * b.Dz);
        }

        public static double Dot(double ax, double ay, double az, double bx, double by, double bz)
        {
            return (ax * bx) + (ay * by) + (az * bz);
        }

        public static Vector Cross(Vector a, Vector b)
        {
            return new Vector(
                a.Dy * b.Dz - a.Dz * b.Dy,
                -(a.Dx * b.Dz - a.Dz * b.Dx),
                a.Dx * b.Dy - a.Dy * b.Dx);
        }
    }
}

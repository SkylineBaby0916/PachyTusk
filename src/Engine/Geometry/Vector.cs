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
    public class Vector
    {
        public double Dx;
        public double Dy;
        public double Dz;

        public Vector(double dx, double dy, double dz)
        {
            Dx = dx;
            Dy = dy;
            Dz = dz;
        }

        // -- [GMT-50] Normalize vector --------------------------------------------------------- --
        // Normalizes the vector in place unless its squared length is zero.
        public void Normalize()
        {
            double factor = Dx * Dx + Dy * Dy + Dz * Dz;
            if (factor == 0)
            {
                return;
            }

            factor = Math.Sqrt(factor);
            Dx /= factor;
            Dy /= factor;
            Dz /= factor;
        }

        public double Length()
        {
            return Math.Sqrt(Dx * Dx + Dy * Dy + Dz * Dz);
        }

        // -- [GMT-51] Check for zero-length vector --------------------------------------------- --
        // Returns true if the squared magnitude of the vector is below double.Epsilon.
        public bool IsZeroVector()
        {
            if ((Dx * Dx + Dy * Dy + Dz * Dz) < double.Epsilon)
            {
                return true;
            }

            return false;
        }

        public static Vector operator +(Vector p, Vector q)
        {
            return new Vector(p.Dx + q.Dx, p.Dy + q.Dy, p.Dz + q.Dz);
        }

        public static Vector operator -(Vector p, Vector q)
        {
            return new Vector(p.Dx - q.Dx, p.Dy - q.Dy, p.Dz - q.Dz);
        }

        public static Vector operator *(Vector p, double scalar)
        {
            return new Vector(p.Dx * scalar, p.Dy * scalar, p.Dz * scalar);
        }

        public static Vector operator *(double scalar, Vector p)
        {
            return new Vector(p.Dx * scalar, p.Dy * scalar, p.Dz * scalar);
        }

        public static Vector operator /(Vector p, double scalar)
        {
            return new Vector(p.Dx / scalar, p.Dy / scalar, p.Dz / scalar);
        }
    }
}

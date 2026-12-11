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
    public class Point
    {
        public double X;
        public double Y;
        public double Z;

        public Point(Point point)
            : this(point.X, point.Y, point.Z)
        {
        }

        public Point(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public Point()
        {
        }

        // -- [GMT-25] Combine points and vectors ----------------------------------------------- --
        // Defines point addition, subtraction, and scalar division operators in 3D space.
        public static Point operator +(Point p, Point q)
        {
            return new Point(p.X + q.X, p.Y + q.Y, p.Z + q.Z);
        }

        public static Point operator +(Point p, Vertex q)
        {
            return new Point(p.X + q.X, p.Y + q.Y, p.Z + q.Z);
        }

        public static Point operator +(Point p, Vector q)
        {
            return new Point(p.X + q.Dx, p.Y + q.Dy, p.Z + q.Dz);
        }

        public static Vector operator -(Point p, Point q)
        {
            return new Vector(p.X - q.X, p.Y - q.Y, p.Z - q.Z);
        }

        public static Point operator -(Point p, Vector q)
        {
            return new Point(p.X - q.Dx, p.Y - q.Dy, p.Z - q.Dz);
        }

        public static Point operator /(Point p, double scalar)
        {
            return new Point(p.X / scalar, p.Y / scalar, p.Z / scalar);
        }
    }
}

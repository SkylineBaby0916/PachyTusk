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
    public class AxisAlignedBox
    {
        protected internal Point MaxCorner;
        protected internal Point MinCorner;
        protected Point[] Bounds;
        protected internal Point Center;
        protected internal Vector Width;
        protected internal Point HalfWidth;
        private Point _v0;
        private Point _v1;
        private Point _v2;
        private double _min;
        private double _max;
        private double _rad;
        private double _p0;
        private double _p1;
        private double _p2;

        // -- [GMT-01] Construct box from coordinates ------------------------------------------- --
        // Initializes an axis-aligned bounding box from minimum and maximum coordinates.
        public AxisAlignedBox(double minX, double minY, double minZ, double maxX, double maxY, double maxZ)
        {
            MinCorner = new Point(minX, minY, minZ);
            MaxCorner = new Point(maxX, maxY, maxZ);
            Bounds = new Point[2];
            Bounds[0] = MinCorner;
            Bounds[1] = MaxCorner;
            Center = (MaxCorner + MinCorner) / 2;
            Width = MaxCorner - MinCorner;
            HalfWidth = new Point(Width.Dx, Width.Dy, Width.Dz) / 2;
        }

        // -- [GMT-02] Construct axis-aligned box from points ----------------------------------- --
        // Initializes an axis-aligned bounding box from minimum and maximum corner points.
        public AxisAlignedBox(Point minPoint, Point maxPoint)
        {
            MaxCorner = maxPoint;
            MinCorner = minPoint;
            Bounds = new Point[2];
            Bounds[0] = MinCorner;
            Bounds[1] = MaxCorner;
            Center = (MaxCorner + MinCorner) / 2;
            Width = MaxCorner - MinCorner;
            HalfWidth = new Point(Width.Dx, Width.Dy, Width.Dz) / 2;
        }

        public Point MinPoint => MinCorner;

        public Point MaxPoint => MaxCorner;

        // -- [GMT-03] Test polygon-box overlap ------------------------------------------------- --
        // Tests whether a triangulated polygon overlaps this box using separating axes.
        public bool OverlapsPolygon(Point[] points)
        {
            Point[][] triangles = new Point[points.Length - 2][];
            for (int q = 0, j = 1, k = 2; k < points.Length; q++, j++, k++)
            {
                triangles[q] = new Point[] { points[0], points[j], points[k] };
            }

            foreach (Point[] triVerts in triangles)
            {
                _v0 = new Point(0, 0, 0);
                _v1 = new Point(0, 0, 0);
                _v2 = new Point(0, 0, 0);

                _v0.X = triVerts[0].X - Center.X;
                _v0.Y = triVerts[0].Y - Center.Y;
                _v0.Z = triVerts[0].Z - Center.Z;
                _v1.X = triVerts[1].X - Center.X;
                _v1.Y = triVerts[1].Y - Center.Y;
                _v1.Z = triVerts[1].Z - Center.Z;
                _v2.X = triVerts[2].X - Center.X;
                _v2.Y = triVerts[2].Y - Center.Y;
                _v2.Z = triVerts[2].Z - Center.Z;

                Vector e0 = _v1 - _v0;
                Vector e1 = _v2 - _v1;
                Vector e2 = _v0 - _v2;

                double fex = Math.Abs(e0.Dx);
                double fey = Math.Abs(e0.Dy);
                double fez = Math.Abs(e0.Dz);
                if (!TestAxisX01(e0.Dz, e0.Dy, fez, fey))
                {
                    continue;
                }

                if (!TestAxisY02(e0.Dz, e0.Dx, fez, fex))
                {
                    continue;
                }

                if (!TestAxisZ12(e0.Dy, e0.Dx, fey, fex))
                {
                    continue;
                }

                fex = Math.Abs(e1.Dx);
                fey = Math.Abs(e1.Dy);
                fez = Math.Abs(e1.Dz);
                if (!TestAxisX01(e1.Dz, e1.Dy, fez, fey))
                {
                    continue;
                }

                if (!TestAxisY02(e1.Dz, e1.Dx, fez, fex))
                {
                    continue;
                }

                if (!TestAxisZ0(e1.Dy, e1.Dx, fey, fex))
                {
                    continue;
                }

                fex = Math.Abs(e2.Dx);
                fey = Math.Abs(e2.Dy);
                fez = Math.Abs(e2.Dz);
                if (!TestAxisX2(e2.Dz, e2.Dy, fez, fey))
                {
                    continue;
                }

                if (!TestAxisY1(e2.Dz, e2.Dx, fez, fex))
                {
                    continue;
                }

                if (!TestAxisZ12(e2.Dy, e2.Dx, fey, fex))
                {
                    continue;
                }

                FindMinMax(_v0.X, _v1.X, _v2.X, ref _min, ref _max);
                if (_min > HalfWidth.X || _max < -HalfWidth.X)
                {
                    continue;
                }

                FindMinMax(_v0.Y, _v1.Y, _v2.Y, ref _min, ref _max);
                if (_min > HalfWidth.Y || _max < -HalfWidth.Y)
                {
                    continue;
                }

                FindMinMax(_v0.Z, _v1.Z, _v2.Z, ref _min, ref _max);
                if (_min > HalfWidth.Z || _max < -HalfWidth.Z)
                {
                    continue;
                }

                Vector normal = GeometryMath.Cross(e0, e1);
                if (!OverlapsPlane(normal, _v0, HalfWidth))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        // -- [GMT-04] Find minimum and maximum of three values --------------------------------- --
        // Computes the minimum and maximum of three scalar coordinates.
        private void FindMinMax(double x0, double x1, double x2, ref double min, ref double max)
        {
            min = x0;
            max = x0;
            if (x1 < min)
            {
                min = x1;
            }

            if (x1 > max)
            {
                max = x1;
            }

            if (x2 < min)
            {
                min = x2;
            }

            if (x2 > max)
            {
                max = x2;
            }
        }

        // -- [GMT-05] Test plane-box overlap --------------------------------------------------- --
        // Tests whether the plane of a triangle intersects a centered axis-aligned box.
        private bool OverlapsPlane(Vector normal, Point vertex, Point halfExtent)
        {
            Point vMin = new Point(0, 0, 0);
            Point vMax = new Point(0, 0, 0);

            double v = vertex.X;
            if (normal.Dx > 0.0f)
            {
                vMin.X = -halfExtent.X - v;
                vMax.X = halfExtent.X - v;
            }
            else
            {
                vMin.X = halfExtent.X - v;
                vMax.X = -halfExtent.X - v;
            }

            v = vertex.Y;
            if (normal.Dy > 0.0f)
            {
                vMin.Y = -halfExtent.Y - v;
                vMax.Y = halfExtent.Y - v;
            }
            else
            {
                vMin.Y = halfExtent.Y - v;
                vMax.Y = -halfExtent.Y - v;
            }

            v = vertex.Z;
            if (normal.Dz > 0.0f)
            {
                vMin.Z = -halfExtent.Z - v;
                vMax.Z = halfExtent.Z - v;
            }
            else
            {
                vMin.Z = halfExtent.Z - v;
                vMax.Z = -halfExtent.Z - v;
            }

            if (GeometryMath.Dot(normal.Dx, normal.Dy, normal.Dz, vMin.X, vMin.Y, vMin.Z) > 0.0f)
            {
                return false;
            }

            if (GeometryMath.Dot(normal.Dx, normal.Dy, normal.Dz, vMax.X, vMax.Y, vMax.Z) >= 0.0f)
            {
                return true;
            }

            return false;
        }

        // -- [GMT-06] Evaluate separating axis X01 --------------------------------------------- --
        // Tests triangle projection against box extent along an X-cross separating axis.
        private bool TestAxisX01(double a, double b, double fa, double fb)
        {
            _p0 = a * _v0.Y - b * _v0.Z;
            _p2 = a * _v2.Y - b * _v2.Z;
            if (_p0 < _p2)
            {
                _min = _p0;
                _max = _p2;
            }
            else
            {
                _min = _p2;
                _max = _p0;
            }

            _rad = fa * HalfWidth.Y + fb * HalfWidth.Z;
            return !(_min > _rad || _max < -_rad);
        }

        // -- [GMT-07] Evaluate separating axis X2 ---------------------------------------------- --
        // Tests triangle projection against box extent along the third X-cross axis.
        private bool TestAxisX2(double a, double b, double fa, double fb)
        {
            _p0 = a * _v0.Y - b * _v0.Z;
            _p1 = a * _v1.Y - b * _v1.Z;
            if (_p0 < _p1)
            {
                _min = _p0;
                _max = _p1;
            }
            else
            {
                _min = _p1;
                _max = _p0;
            }

            _rad = fa * HalfWidth.Y + fb * HalfWidth.Z;
            return !(_min > _rad || _max < -_rad);
        }

        // -- [GMT-08] Evaluate separating axis Y02 --------------------------------------------- --
        // Tests triangle projection against box extent along a Y-cross separating axis.
        private bool TestAxisY02(double a, double b, double fa, double fb)
        {
            _p0 = -a * _v0.X + b * _v0.Z;
            _p2 = -a * _v2.X + b * _v2.Z;
            if (_p0 < _p2)
            {
                _min = _p0;
                _max = _p2;
            }
            else
            {
                _min = _p2;
                _max = _p0;
            }

            _rad = fa * HalfWidth.X + fb * HalfWidth.Z;
            return !(_min > _rad || _max < -_rad);
        }

        // -- [GMT-09] Evaluate separating axis Y1 ---------------------------------------------- --
        // Tests triangle projection against box extent along the third Y-cross axis.
        private bool TestAxisY1(double a, double b, double fa, double fb)
        {
            _p0 = -a * _v0.X + b * _v0.Z;
            _p1 = -a * _v1.X + b * _v1.Z;
            if (_p0 < _p1)
            {
                _min = _p0;
                _max = _p1;
            }
            else
            {
                _min = _p1;
                _max = _p0;
            }

            _rad = fa * HalfWidth.X + fb * HalfWidth.Z;
            return !(_min > _rad || _max < -_rad);
        }

        // -- [GMT-10] Evaluate separating axis Z12 --------------------------------------------- --
        // Tests triangle projection against box extent along a Z-cross separating axis.
        private bool TestAxisZ12(double a, double b, double fa, double fb)
        {
            _p1 = a * _v1.X - b * _v1.Y;
            _p2 = a * _v2.X - b * _v2.Y;
            if (_p2 < _p1)
            {
                _min = _p2;
                _max = _p1;
            }
            else
            {
                _min = _p1;
                _max = _p2;
            }

            _rad = fa * HalfWidth.X + fb * HalfWidth.Y;
            return !(_min > _rad || _max < -_rad);
        }

        // -- [GMT-11] Evaluate separating axis Z0 ---------------------------------------------- --
        // Tests triangle projection against box extent along the third Z-cross axis.
        private bool TestAxisZ0(double a, double b, double fa, double fb)
        {
            _p0 = a * _v0.X - b * _v0.Y;
            _p1 = a * _v1.X - b * _v1.Y;
            if (_p0 < _p1)
            {
                _min = _p0;
                _max = _p1;
            }
            else
            {
                _min = _p1;
                _max = _p0;
            }

            _rad = fa * HalfWidth.X + fb * HalfWidth.Y;
            return !(_min > _rad || _max < -_rad);
        }
    }
}

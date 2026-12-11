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
using System.Collections.Generic;

namespace PachyTusk.Engine.Geometry
{
    public class Triangle : Polygon
    {
        // -- [GMT-48] Construct triangle polygon ----------------------------------------------- --
        // Validates that the vertex list has 3 vertices and initializes triangle geometry.
        public Triangle(ref List<Vertex> vertices, int polygonIndex)
            : base(ref vertices, polygonIndex)
        {
            if (VertexCount != 3)
            {
                throw new ApplicationException("Faulty Triangle");
            }
        }

        // -- [GMT-49] Intersect ray with triangle polygon -------------------------------------- --
        // Tests a ray against both orientations of a triangular polygon.
        public override bool Intersect(
            Ray ray,
            Point[] points,
            out Point hitPoint,
            out double u,
            out double v,
            out double distanceM,
            out int polygonIndex)
        {
            u = 0;
            v = 0;
            distanceM = 0;
            bool intersects = IsRayOnPositiveSide(ray.Dx, ray.Dy, ray.Dz)
                ? IntersectTriangle(ray, points[0], points[1], points[2], ref distanceM, ref u, ref v)
                : IntersectTriangle(ray, points[2], points[1], points[0], ref distanceM, ref u, ref v);

            if (intersects)
            {
                hitPoint = new Point(
                    ray.X + ray.Dx * distanceM,
                    ray.Y + ray.Dy * distanceM,
                    ray.Z + ray.Dz * distanceM);
                polygonIndex = PolygonIndex;
                return true;
            }

            hitPoint = default(Point);
            polygonIndex = PolygonIndex;
            return false;
        }

        public override Point GetRandomPoint(double uRandom, double vRandom, double side)
        {
            double root = Math.Sqrt(uRandom);
            double u = 1 - root;
            double v = vRandom * root;
            return Points[0] + u * (Points[1] - Points[0]) + v * (Points[2] - Points[0]);
        }
    }
}

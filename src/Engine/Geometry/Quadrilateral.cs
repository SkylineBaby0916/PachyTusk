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
    public class Quadrilateral : Polygon
    {
        private readonly double[] _areaFractions = new double[2];

        // -- [GMT-29] Construct quadrilateral polygon ------------------------------------------ --
        // Validates four vertices and computes area fractions of the two sub-triangles.
        public Quadrilateral(ref List<Vertex> vertices, int polygonIndex)
            : base(ref vertices, polygonIndex)
        {
            if (VertexCount != 4)
            {
                throw new ApplicationException("Faulty Quadrilateral");
            }

            _areaFractions[0] = 0.5 * GeometryMath.Cross(Points[1] - Points[0], Points[2] - Points[0]).Length();
            _areaFractions[1] = 0.5 * GeometryMath.Cross(Points[2] - Points[3], Points[1] - Points[3]).Length();
            double areaM2 = _areaFractions[0] + _areaFractions[1];
            _areaFractions[0] /= areaM2;
            _areaFractions[1] /= areaM2;
        }

        // -- [GMT-30] Intersect ray with quadrilateral ----------------------------------------- --
        // Tests a ray against both diagonal triangles of a quadrilateral polygon.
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
            if (IsRayOnPositiveSide(ray.Dx, ray.Dy, ray.Dz))
            {
                if (IntersectTriangle(ray, points[0], points[1], points[2], ref distanceM, ref u, ref v))
                {
                    hitPoint = new Point(
                        ray.X + ray.Dx * distanceM,
                        ray.Y + ray.Dy * distanceM,
                        ray.Z + ray.Dz * distanceM);
                    polygonIndex = PolygonIndex;
                    return true;
                }

                if (IntersectTriangle(ray, points[2], points[3], points[0], ref distanceM, ref u, ref v))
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

            if (IntersectTriangle(ray, points[2], points[1], points[0], ref distanceM, ref u, ref v))
            {
                hitPoint = new Point(
                    ray.X + ray.Dx * distanceM,
                    ray.Y + ray.Dy * distanceM,
                    ray.Z + ray.Dz * distanceM);
                polygonIndex = PolygonIndex;
                return true;
            }

            if (IntersectTriangle(ray, points[0], points[3], points[2], ref distanceM, ref u, ref v))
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

        // -- [GMT-31] Sample random point on quadrilateral ------------------------------------- --
        // Samples a uniform random point across the two triangles of a quadrilateral.
        public override Point GetRandomPoint(double uRandom, double vRandom, double side)
        {
            double root = Math.Sqrt(uRandom);
            double u = 1 - root;
            double v = vRandom * root;
            if (side < _areaFractions[0])
            {
                return Points[0] + u * (Points[1] - Points[0]) + v * (Points[2] - Points[0]);
            }

            return Points[0] + u * (Points[2] - Points[0]) + v * (Points[3] - Points[0]);
        }
    }
}

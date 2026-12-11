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
    public abstract class Polygon
    {
        public Vector Normal;
        public Vertex[] Points;
        public List<Edge> Edges = new List<Edge>();
        public Point Centroid;
        public Vector DiffX;
        public Vector DiffY;
        public Vector DiffZ;
        protected internal int VertexCount;
        protected double PlaneOffsetM;
        protected int PolygonIndex;
        protected double InverseDotNormal;
        protected int PlaneIndexValue;

        // -- [GMT-26] Initialize planar polygon ------------------------------------------------ --
        // Computes polygon centroid, unit normal, local tangent frame, and plane offset.
        protected Polygon(ref List<Vertex> vertices, int polygonIndex, int planeIndex = -1, List<Edge> edges = null)
        {
            PlaneIndexValue = planeIndex;
            if (edges != null)
            {
                Edges = edges;
            }

            Centroid = new Point();
            for (int i = 0; i < vertices.Count; i++)
            {
                Centroid += vertices[i];
            }

            Centroid /= vertices.Count;

            for (int j = 2; j < vertices.Count; j++)
            {
                Normal = GeometryMath.Cross(vertices[1] - vertices[0], vertices[j] - vertices[0]);
                if (!Normal.IsZeroVector())
                {
                    break;
                }
            }

            Points = new Vertex[vertices.Count];
            for (int p = 0; p < vertices.Count; p++)
            {
                Points[p] = vertices[p];
            }

            Normal.Normalize();

            DiffZ = new Vector(Normal.Dx, Normal.Dy, Normal.Dz);
            DiffX = new Vector(0, 0, 1);
            double proj = Math.Abs(GeometryMath.Dot(DiffZ, DiffX));
            if (0.99 < proj && 1.01 > proj)
            {
                DiffX = new Vector(1, 0, 0);
            }

            DiffY = new Vector(DiffZ.Dx, DiffZ.Dy, DiffZ.Dz);
            DiffY = GeometryMath.Cross(DiffY, DiffX);
            DiffX = GeometryMath.Cross(DiffY, DiffZ);
            DiffX.Normalize();
            DiffY.Normalize();
            DiffZ.Normalize();

            PlaneOffsetM = GeometryMath.Dot(Normal.Dx, Normal.Dy, Normal.Dz, Points[0].X, Points[0].Y, Points[0].Z);

            VertexCount = Points.Length;
            InverseDotNormal = 1 / GeometryMath.Dot(Normal, Normal);
            PolygonIndex = polygonIndex;
        }

        public int PlaneIndex
        {
            get => PlaneIndexValue;
            set => PlaneIndexValue = value;
        }

        // -- [GMT-27] Declare polygon ray intersection ----------------------------------------- --
        // Tests a ray against this polygon and outputs hit point, UV, distance, and index.
        public abstract bool Intersect(
            Ray ray,
            Point[] points,
            out Point hitPoint,
            out double u,
            out double v,
            out double distanceM,
            out int polygonIndex);

        public abstract Point GetRandomPoint(double uRandom, double vRandom, double side);

        public double DistanceToPlaneM(Point point)
        {
            return (GeometryMath.Dot(Normal.Dx, Normal.Dy, Normal.Dz, point.X, point.Y, point.Z) - PlaneOffsetM)
                * InverseDotNormal;
        }

        // -- [GMT-28] Intersect ray with triangle ---------------------------------------------- --
        // Runs Moller-Trumbore ray-triangle intersection for distance and barycentric UV.
        protected bool IntersectTriangle(
            Ray ray,
            Point vert0,
            Point vert1,
            Point vert2,
            ref double distanceM,
            ref double u,
            ref double v)
        {
            double e1x = vert1.X - vert0.X;
            double e1y = vert1.Y - vert0.Y;
            double e1z = vert1.Z - vert0.Z;
            double e2x = vert2.X - vert0.X;
            double e2y = vert2.Y - vert0.Y;
            double e2z = vert2.Z - vert0.Z;
            double pvecX = ray.Dy * e2z - ray.Dz * e2y;
            double pvecY = ray.Dz * e2x - ray.Dx * e2z;
            double pvecZ = ray.Dx * e2y - ray.Dy * e2x;
            double det = GeometryMath.Dot(e1x, e1y, e1z, pvecX, pvecY, pvecZ);
            double tx = ray.X - vert0.X;
            double ty = ray.Y - vert0.Y;
            double tz = ray.Z - vert0.Z;
            double invDet = 1.0 / det;
            double qx = ty * e1z - tz * e1y;
            double qy = tz * e1x - tx * e1z;
            double qz = tx * e1y - ty * e1x;
            if (det > 0.000001)
            {
                u = GeometryMath.Dot(tx, ty, tz, pvecX, pvecY, pvecZ);
                if (u < 0 || u > det)
                {
                    return false;
                }

                v = GeometryMath.Dot(ray.Dx, ray.Dy, ray.Dz, qx, qy, qz);
                if (v < 0 || u + v > det)
                {
                    return false;
                }
            }
            else if (det < -0.000001)
            {
                u = GeometryMath.Dot(tx, ty, tz, pvecX, pvecY, pvecZ);
                if (u > 0 || u < det)
                {
                    return false;
                }

                v = GeometryMath.Dot(ray.Dx, ray.Dy, ray.Dz, qx, qy, qz);
                if (v > 0 || u + v < det)
                {
                    return false;
                }
            }
            else
            {
                return false;
            }

            distanceM = GeometryMath.Dot(e2x, e2y, e2z, qx, qy, qz) * invDet;
            u *= invDet;
            v *= invDet;
            return true;
        }

        protected bool IsRayOnPositiveSide(double dx, double dy, double dz)
        {
            double dot = GeometryMath.Dot(dx, dy, dz, Normal.Dx, Normal.Dy, Normal.Dz);
            return !(dot < 0);
        }
    }
}

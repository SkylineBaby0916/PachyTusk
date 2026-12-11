//'Pachyderm-Acoustic: Geometrical Acoustics for Rhinoceros (GPL)
//'
//'This file is part of Pachyderm-Acoustic.
//'
//'Copyright (c) 2008-2026, Open Research in Acoustical Science and Education, Inc. - a 501(c)3 nonprofit
//'Pachyderm-Acoustic is free software; you can redistribute it and/or modify
//'it under the terms of the GNU General Public License as published
//'by the Free Software Foundation; either version 3 of the License, or
//'(at your option) any later version.
//'Pachyderm-Acoustic is distributed in the hope that it will be useful,
//'but WITHOUT ANY WARRANTY; without even the implied warranty of
//'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
//'GNU General Public License for more details.
//'
//'You should have received a copy of the GNU General Public
//'License along with Pachyderm-Acoustic; if not, write to the Free Software
//'Foundation, Inc., 675 Mass Ave, Cambridge, MA 02139, USA.
// Modified for PachyTusk (2026); the methods are described in METHODS.md.

using System;
using System.Linq;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.RayTracing;

namespace PachyTusk.Engine.Source
{
    public class GeodesicSource
    {
        private readonly object _counterLock = new object();
        private readonly object _prepareLock = new object();
        protected Topology Topology;
        protected int RayCount = -1;
        private readonly Point _originPoint;
        private readonly double[] _soundPowerLevelDbValues;
        private readonly int _sourceIndexValue;
        private double[] _soundPowerWValues;
        private int _faceCount;
        private Vector[][] _corners;
        private double[] _alphaRad;
        private double[] _cosC;
        private double[] _solidAnglesSr;

        // -- [EMI-01] Construct geodesic source ------------------------------------------------ --
        // Converts 8-band sound power levels to watts and builds the 80-triangle source sphere.
        public GeodesicSource(double[] soundPowerLevelDb, Point origin, int sourceIndex)
        {
            if (soundPowerLevelDb == null || soundPowerLevelDb.Length != 8)
            {
                throw new ArgumentException("A source spectrum must have 8 bands.", nameof(soundPowerLevelDb));
            }

            _sourceIndexValue = sourceIndex;
            _originPoint = origin;
            _soundPowerWValues = soundPowerLevelDb.Select(v => 1e-12 * Math.Pow(10, 0.1 * v)).ToArray();
            _soundPowerLevelDbValues = _soundPowerWValues.Select(v => 10 * Math.Log10(v / 1e-12)).ToArray();
            BuildGeodesicSphere(1);
        }

        public int BandCount => _soundPowerWValues.Length;

        public Point Origin => _originPoint;

        public int SourceIndex => _sourceIndexValue;

        public double[] SoundPowerW
        {
            get => _soundPowerWValues;
            set => _soundPowerWValues = value;
        }

        public double[] DirectPowerW()
        {
            return _soundPowerWValues.Clone() as double[];
        }

        public double[] SoundPowerLevelDb()
        {
            return _soundPowerLevelDbValues.Clone() as double[];
        }

        // -- [EMI-02] Build geodesic sphere ---------------------------------------------------- --
        // Subdivides an icosahedron recursively to construct the 80-triangle source topology.
        public void BuildGeodesicSphere(int order)
        {
            double sqr5 = Math.Sqrt(5.0);
            double phi = (1.0 + sqr5) * 0.5;
            double ratio = Math.Sqrt(10.0 + (2.0 * sqr5)) / (4.0 * phi);
            double a = (0.25 / ratio) * 0.5;
            double b = (0.25 / ratio) / (2.0 * phi);

            Vector p0 = new Vector(0, b, -a);
            Vector p1 = new Vector(b, a, 0);
            Vector p2 = new Vector(-b, a, 0);
            Vector p3 = new Vector(0, b, a);
            Vector p4 = new Vector(0, -b, a);
            Vector p5 = new Vector(-a, 0, b);
            Vector p6 = new Vector(0, -b, -a);
            Vector p7 = new Vector(a, 0, -b);
            Vector p8 = new Vector(a, 0, b);
            Vector p9 = new Vector(-a, 0, -b);
            Vector p10 = new Vector(b, -a, 0);
            Vector p11 = new Vector(-b, -a, 0);

            p0.Normalize();
            p1.Normalize();
            p2.Normalize();
            p3.Normalize();
            p4.Normalize();
            p5.Normalize();
            p6.Normalize();
            p7.Normalize();
            p8.Normalize();
            p9.Normalize();
            p10.Normalize();
            p11.Normalize();

            Point[][] polygons = new Point[20 * (int)Math.Pow(4, order)][];

            SubdivideTriangle(p0, p1, p2, 0, order, ref polygons);
            SubdivideTriangle(p3, p2, p1, 0, order, ref polygons);
            SubdivideTriangle(p3, p4, p5, 0, order, ref polygons);
            SubdivideTriangle(p3, p8, p4, 0, order, ref polygons);
            SubdivideTriangle(p0, p6, p7, 0, order, ref polygons);
            SubdivideTriangle(p0, p9, p6, 0, order, ref polygons);
            SubdivideTriangle(p4, p10, p11, 0, order, ref polygons);
            SubdivideTriangle(p6, p11, p10, 0, order, ref polygons);
            SubdivideTriangle(p2, p5, p9, 0, order, ref polygons);
            SubdivideTriangle(p11, p9, p5, 0, order, ref polygons);
            SubdivideTriangle(p1, p7, p8, 0, order, ref polygons);
            SubdivideTriangle(p10, p8, p7, 0, order, ref polygons);
            SubdivideTriangle(p3, p5, p2, 0, order, ref polygons);
            SubdivideTriangle(p3, p1, p8, 0, order, ref polygons);
            SubdivideTriangle(p0, p2, p9, 0, order, ref polygons);
            SubdivideTriangle(p0, p7, p1, 0, order, ref polygons);
            SubdivideTriangle(p6, p9, p11, 0, order, ref polygons);
            SubdivideTriangle(p6, p10, p7, 0, order, ref polygons);
            SubdivideTriangle(p4, p11, p5, 0, order, ref polygons);
            SubdivideTriangle(p4, p8, p10, 0, order, ref polygons);

            Topology = new Topology(polygons);
        }

        // -- [EMI-03] Emit image-source search ray --------------------------------------------- --
        // Emits one broadband ray using the geodesic sphere counter for image-source search.
        public BroadbandRay EmitRay(int threadIndex, ref Random random)
        {
            lock (_counterLock)
            {
                RayCount++;
                Point pt = Topology.Polygons[RayCount % Topology.PolygonCount]
                    .GetRandomPoint(random.NextDouble(), random.NextDouble(), 0);
                Vector direction = new Vector(pt.X, pt.Y, pt.Z);
                direction.Normalize();
                int rayId = random.Next();
                _ = random.Next();
                return BroadbandRayPool.Instance.Create(
                    Origin.X,
                    Origin.Y,
                    Origin.Z,
                    direction.Dx,
                    direction.Dy,
                    direction.Dz,
                    rayId,
                    threadIndex,
                    DirectPowerW(),
                    0,
                    SourceIndex);
            }
        }

        // -- [EMI-04] Sample spherical triangle ------------------------------------------------ --
        // Draws a uniform direction on spherical triangle k using Arvo area-preserving mapping.
        public Vector SampleSphericalTriangle(int triangleIndex, double u1, double u2)
        {
            if (_solidAnglesSr == null)
            {
                PrepareSphericalTriangles();
            }

            Vector a = _corners[triangleIndex][0];
            Vector b = _corners[triangleIndex][1];
            Vector c = _corners[triangleIndex][2];
            double alpha = _alphaRad[triangleIndex];
            double area = u1 * _solidAnglesSr[triangleIndex];
            double s = Math.Sin(area - alpha);
            double t = Math.Cos(area - alpha);
            double sa = Math.Sin(alpha);
            double ca = Math.Cos(alpha);
            double u = t - ca;
            double v = s + sa * _cosC[triangleIndex];
            double q = ((v * t - u * s) * ca - v) / ((v * s + u * t) * sa);
            q = Math.Max(-1, Math.Min(1, q));
            Vector cp = c - a * GeometryMath.Dot(c, a);
            cp.Normalize();
            Vector cHat = a * q + cp * Math.Sqrt(1 - q * q);
            double z = 1 - u2 * (1 - GeometryMath.Dot(cHat, b));
            Vector bp = cHat - b * GeometryMath.Dot(cHat, b);
            bp.Normalize();
            Vector direction = b * z + bp * Math.Sqrt(Math.Max(0, 1 - z * z));
            direction.Normalize();
            return direction;
        }

        // -- [EMI-05] Compute triangle power weight -------------------------------------------- --
        // Computes the solid-angle power weight for triangle k in a run of rayCount primary rays.
        public double TrianglePowerWeight(int triangleIndex, int rayCount)
        {
            if (_solidAnglesSr == null)
            {
                PrepareSphericalTriangles();
            }

            int triangleCount = Topology.PolygonCount;
            double countRatio = triangleCount;
            if (rayCount > 0)
            {
                if (rayCount < triangleCount)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(rayCount),
                        $"At least {triangleCount} primary rays are needed (one per source triangle).");
                }

                int raysInTriangle = rayCount / triangleCount + (triangleIndex < rayCount % triangleCount ? 1 : 0);
                countRatio = (double)rayCount / raysInTriangle;
            }

            return _solidAnglesSr[triangleIndex] / (4 * Math.PI) * countRatio;
        }

        // -- [EMI-06] Emit weighted primary ray ------------------------------------------------ --
        // Emits primary ray k uniformly on its spherical triangle with solid-angle power weighting.
        public BroadbandRay EmitRay(
            int threadIndex,
            ref Random random,
            int[] bands,
            int primaryIndex,
            int rayCount)
        {
            int triangleIndex = primaryIndex % Topology.PolygonCount;
            Vector direction = SampleSphericalTriangle(triangleIndex, random.NextDouble(), random.NextDouble());
            int rayId = random.Next();
            _ = random.Next();
            double[] power = DirectPowerW();
            double weight = TrianglePowerWeight(triangleIndex, rayCount);
            for (int b = 0; b < power.Length; b++)
            {
                power[b] *= weight;
            }

            return BroadbandRayPool.Instance.Create(
                Origin.X,
                Origin.Y,
                Origin.Z,
                direction.Dx,
                direction.Dy,
                direction.Dz,
                rayId,
                threadIndex,
                power,
                0,
                SourceIndex,
                bands);
        }

        // -- [EMI-07] Subdivide icosahedron triangle ------------------------------------------- --
        // Recursively subdivides a triangular face and projects midpoints onto the unit sphere.
        private void SubdivideTriangle(
            Vector p0,
            Vector p1,
            Vector p2,
            int order,
            int maxOrder,
            ref Point[][] polygons)
        {
            if (order < maxOrder)
            {
                Vector p3 = (p0 + p1) / 2;
                p3.Normalize();

                Vector p4 = (p1 + p2) / 2;
                p4.Normalize();

                Vector p5 = (p2 + p0) / 2;
                p5.Normalize();

                SubdivideTriangle(p0, p3, p5, order + 1, maxOrder, ref polygons);
                SubdivideTriangle(p1, p4, p3, order + 1, maxOrder, ref polygons);
                SubdivideTriangle(p2, p5, p4, order + 1, maxOrder, ref polygons);
                SubdivideTriangle(p3, p4, p5, order + 1, maxOrder, ref polygons);
            }
            else
            {
                polygons[_faceCount] = new Point[3]
                {
                    new Point(p0.Dx, p0.Dy, p0.Dz),
                    new Point(p1.Dx, p1.Dy, p1.Dz),
                    new Point(p2.Dx, p2.Dy, p2.Dz),
                };
                _faceCount++;
            }
        }

        // -- [EMI-08] Precompute spherical triangles ------------------------------------------- --
        // Precomputes normalized corners, dihedral angles, and solid angles for source faces.
        private void PrepareSphericalTriangles()
        {
            lock (_prepareLock)
            {
                if (_solidAnglesSr != null)
                {
                    return;
                }

                int count = Topology.PolygonCount;
                Vector[][] corners = new Vector[count][];
                double[] alpha = new double[count];
                double[] cosC = new double[count];
                double[] omega = new double[count];
                for (int k = 0; k < count; k++)
                {
                    Point[] vertices = Topology.PolygonVertices(k);
                    Vector a = new Vector(vertices[0].X, vertices[0].Y, vertices[0].Z);
                    Vector b = new Vector(vertices[1].X, vertices[1].Y, vertices[1].Z);
                    Vector c = new Vector(vertices[2].X, vertices[2].Y, vertices[2].Z);
                    a.Normalize();
                    b.Normalize();
                    c.Normalize();
                    corners[k] = new[] { a, b, c };
                    Vector tangentB = b - a * GeometryMath.Dot(a, b);
                    tangentB.Normalize();
                    Vector tangentC = c - a * GeometryMath.Dot(a, c);
                    tangentC.Normalize();
                    alpha[k] = Math.Acos(Math.Max(-1, Math.Min(1, GeometryMath.Dot(tangentB, tangentC))));
                    cosC[k] = GeometryMath.Dot(a, b);
                    double num = Math.Abs(GeometryMath.Dot(a, GeometryMath.Cross(b, c)));
                    double den = 1 + GeometryMath.Dot(a, b) + GeometryMath.Dot(b, c) + GeometryMath.Dot(c, a);
                    omega[k] = 2 * Math.Atan2(num, den);
                }

                _corners = corners;
                _alphaRad = alpha;
                _cosC = cosC;
                _solidAnglesSr = omega;
            }
        }
    }
}

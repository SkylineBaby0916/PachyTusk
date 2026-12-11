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
using System.Threading.Tasks;

namespace PachyTusk.Engine.Geometry
{
    public class Topology
    {
        public const double SamePointToleranceM = 0.001;

        public List<Polygon> Polygons = new List<Polygon>();
        public List<Plane> Planes = new List<Plane>();
        public Edge[] PlaneEdges = new Edge[0];
        public Point Min;
        public List<List<int>> PlaneMembers = new List<List<int>>();
        public Point Max;
        public IndexedBox ModelSpace;
        private readonly List<Vertex> _vertices = new List<Vertex>();
        private readonly Dictionary<long, Edge> _edges = new Dictionary<long, Edge>();

        public Topology()
        {
            Max = new Point(double.MinValue, double.MinValue, double.MinValue);
            Min = new Point(double.MaxValue, double.MaxValue, double.MaxValue);
        }

        // -- [GMT-42] Construct topology from polygon array ------------------------------------ --
        // Computes initial bounds, constructs the model-space box, and builds topology links.
        public Topology(Point[][] polygons)
            : this()
        {
            double minX = double.MaxValue;
            double minY = double.MaxValue;
            double minZ = double.MaxValue;
            double maxX = double.MinValue;
            double maxY = double.MinValue;
            double maxZ = double.MinValue;

            foreach (Point[] poly in polygons)
            {
                foreach (Point p in poly)
                {
                    if (minX > p.X)
                    {
                        minX = p.X;
                    }

                    if (minY > p.Y)
                    {
                        minY = p.Y;
                    }

                    if (minZ > p.Z)
                    {
                        minZ = p.Z;
                    }

                    if (maxX < p.X)
                    {
                        maxX = p.X;
                    }

                    if (maxY < p.Y)
                    {
                        maxY = p.Y;
                    }

                    if (maxZ < p.Z)
                    {
                        maxZ = p.Z;
                    }
                }
            }

            Min = new Point(minX - 0.000000000001, minY - 0.000000000001, minZ - 0.000000000001);
            Max = new Point(maxX + 0.000000000001, maxY + 0.000000000001, maxZ + 0.000000000001);
            ModelSpace = new IndexedBox(Min, Max);

            BuildTopology(polygons);
        }

        public int PolygonCount => Polygons.Count;

        // -- [GMT-43] Expand bounds for external points ---------------------------------------- --
        // Updates the topology bounding box to include sources and receivers outside the shell.
        public void FinishTopology(List<Point> extraPoints)
        {
            double minX = ModelSpace.MinCorner.X;
            double minY = ModelSpace.MinCorner.Y;
            double minZ = ModelSpace.MinCorner.Z;
            double maxX = ModelSpace.MaxCorner.X;
            double maxY = ModelSpace.MaxCorner.Y;
            double maxZ = ModelSpace.MaxCorner.Z;

            foreach (Point p in extraPoints)
            {
                if (p.X < minX)
                {
                    minX = p.X;
                }

                if (p.Y < minY)
                {
                    minY = p.Y;
                }

                if (p.Z < minZ)
                {
                    minZ = p.Z;
                }

                if (p.X > maxX)
                {
                    maxX = p.X;
                }

                if (p.Y > maxY)
                {
                    maxY = p.Y;
                }

                if (p.Z > maxZ)
                {
                    maxZ = p.Z;
                }
            }

            Min = new Point(minX - 0.000000000001, minY - 0.000000000001, minZ - 0.000000000001);
            Max = new Point(maxX + 0.000000000001, maxY + 0.000000000001, maxZ + 0.000000000001);
        }

        // -- [GMT-44] Build topology without vertex rounding ----------------------------------- --
        // Builds polygons, merges vertices within tolerance without moving them, and groups planes.
        public void BuildTopology(Point[][] polygons)
        {
            Min = new Point(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);
            Max = new Point(double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity);

            Polygons = new List<Polygon>(polygons.Length);
            var results = new (Polygon Poly, List<Vertex> Verts, List<(Vertex A, Vertex B)> EdgePairs)[polygons.Length];

            Parallel.For(0, polygons.Length, i =>
            {
                List<Vertex> vertices = new List<Vertex>();
                for (int p = 0; p < polygons[i].Length; p++)
                {
                    Point pt = new Point(polygons[i][p].X, polygons[i][p].Y, polygons[i][p].Z);
                    vertices.Add(new Vertex(pt, -1));
                }

                List<(Vertex A, Vertex B)> edgePairs = new List<(Vertex, Vertex)>();
                for (int p = 0; p < vertices.Count; p++)
                {
                    Vertex a = vertices[p];
                    Vertex b = vertices[(p + 1) % vertices.Count];
                    if ((a - b).Length() >= 0.0001)
                    {
                        edgePairs.Add((a, b));
                    }
                }

                Polygon poly;
                if (vertices.Count == 4)
                {
                    poly = new Quadrilateral(ref vertices, i);
                }
                else if (vertices.Count == 3)
                {
                    poly = new Triangle(ref vertices, i);
                }
                else
                {
                    throw new NotImplementedException("Hare Does not yet support polygons of more than 4 sides.");
                }

                results[i] = (poly, vertices, edgePairs);
            });

            var cells = new Dictionary<(long, long, long), List<Vertex>>();
            (long, long, long) CellOf(Point q)
            {
                return (
                    (long)Math.Floor(q.X / SamePointToleranceM),
                    (long)Math.Floor(q.Y / SamePointToleranceM),
                    (long)Math.Floor(q.Z / SamePointToleranceM));
            }

            Vertex FindOrCreateNode(Point q)
            {
                (long cx, long cy, long cz) = CellOf(q);
                for (long dx = -1; dx <= 1; dx++)
                {
                    for (long dy = -1; dy <= 1; dy++)
                    {
                        for (long dz = -1; dz <= 1; dz++)
                        {
                            if (cells.TryGetValue((cx + dx, cy + dy, cz + dz), out List<Vertex> bucket))
                            {
                                foreach (Vertex existing in bucket)
                                {
                                    if ((existing - q).Length() <= SamePointToleranceM)
                                    {
                                        return existing;
                                    }
                                }
                            }
                        }
                    }
                }

                Vertex created = new Vertex(q, _vertices.Count);
                _vertices.Add(created);
                if (!cells.TryGetValue((cx, cy, cz), out List<Vertex> own))
                {
                    own = new List<Vertex>();
                    cells[(cx, cy, cz)] = own;
                }

                own.Add(created);
                return created;
            }

            for (int i = 0; i < results.Length; i++)
            {
                (Polygon poly, List<Vertex> verts, List<(Vertex A, Vertex B)> edgePairs) = results[i];

                for (int v = 0; v < verts.Count; v++)
                {
                    Vertex node = FindOrCreateNode(verts[v]);
                    verts[v].Index = node.Index;
                    node.Polygons.Add(poly);
                }

                foreach ((Vertex a, Vertex b) in edgePairs)
                {
                    Vertex va = _vertices[a.Index];
                    Vertex vb = _vertices[b.Index];
                    if (ReferenceEquals(va, vb))
                    {
                        continue;
                    }

                    long edgeKey = va.Index < vb.Index
                        ? ((long)va.Index << 32) | (uint)vb.Index
                        : ((long)vb.Index << 32) | (uint)va.Index;
                    if (!_edges.TryGetValue(edgeKey, out Edge edge))
                    {
                        edge = new Edge(va, vb);
                        _edges[edgeKey] = edge;
                    }

                    poly.Edges.Add(edge);
                    edge.AppendPolygonRelationship(poly);
                }

                Polygons.Add(poly);
            }

            Dictionary<int, int> planeHashToIndex = new Dictionary<int, int>();

            for (int i = 0; i < Polygons.Count; i++)
            {
                Plane plane = new Plane(Polygons[i]);
                int hash = plane.GetHashCode();

                if (planeHashToIndex.TryGetValue(hash, out int existingIndex))
                {
                    Polygons[i].PlaneIndex = existingIndex;
                    PlaneMembers[existingIndex].Add(i);
                }
                else
                {
                    int newIndex = Planes.Count;
                    Planes.Add(plane);
                    PlaneMembers.Add(new List<int> { i });
                    Polygons[i].PlaneIndex = newIndex;
                    planeHashToIndex[hash] = newIndex;
                }
            }

            PlaneEdges = new Edge[_edges.Count];
            _edges.Values.CopyTo(PlaneEdges, 0);
        }

        // -- [GMT-45] Intersect ray with indexed polygon --------------------------------------- --
        // Tests a ray against one polygon in the topology and outputs hit point and distance.
        public bool Intersect(
            int polygonIndex,
            Ray ray,
            out Point hitPoint,
            out double u,
            out double v,
            out double distanceM)
        {
            return Polygons[polygonIndex].Intersect(
                ray,
                Polygons[polygonIndex].Points,
                out hitPoint,
                out u,
                out v,
                out distanceM,
                out polygonIndex);
        }

        // -- [GMT-46] Get polygon vertices ----------------------------------------------------- --
        // Copies and returns the vertex points belonging to the specified polygon.
        public Point[] PolygonVertices(int polygonIndex)
        {
            Point[] points = new Point[Polygons[polygonIndex].VertexCount];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = Polygons[polygonIndex].Points[i];
            }

            return points;
        }

        public Vector Normal(int polygonIndex)
        {
            return Polygons[polygonIndex].Normal;
        }

        // -- [GMT-47] Compute polygon area ----------------------------------------------------- --
        // Computes the surface area in square meters of a triangulated planar polygon.
        public double PolygonAreaM2(int polygonIndex)
        {
            double areaM2 = 0;
            for (int i = 1, j = 2, k = 0; j < Polygons[polygonIndex].VertexCount; i++, j++)
            {
                areaM2 += 0.5 * GeometryMath.Cross(
                    Polygons[polygonIndex].Points[i] - Polygons[polygonIndex].Points[k],
                    Polygons[polygonIndex].Points[i] - Polygons[polygonIndex].Points[j]).Length();
            }

            return areaM2;
        }

        public double DistanceToPlaneM(Point point, int polygonIndex)
        {
            return Polygons[polygonIndex].DistanceToPlaneM(point);
        }
    }
}

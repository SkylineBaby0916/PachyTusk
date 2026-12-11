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

using System.Collections.Generic;

namespace PachyTusk.Engine.Geometry
{
    public class Edge
    {
        public List<Polygon> Polygons = new List<Polygon>();
        public List<double> TributaryAreasM2 = new List<double>();
        public List<double> TributaryLengthsM = new List<double>();
        public List<Vector> Tangents = new List<Vector>();
        private readonly Vertex[] _endpoints = new Vertex[2];

        public Edge(Vertex start, Vertex end)
        {
            _endpoints[0] = start;
            _endpoints[1] = end;
        }

        public Vertex Start => _endpoints[0];

        public Vertex End => _endpoints[1];

        // -- [GMT-12] Register adjacent polygon ------------------------------------------------ --
        // Appends an adjacent polygon and computes its tributary area, length, and tangent.
        public void AppendPolygonRelationship(Polygon polygon)
        {
            Polygons.Add(polygon);
            double areaM2 = 0.5
                * GeometryMath.Cross(_endpoints[1] - _endpoints[0], polygon.Centroid - _endpoints[0]).Length();
            TributaryAreasM2.Add(areaM2);
            Vector tangent = polygon.Centroid - ClosestPoint(polygon.Centroid);
            TributaryLengthsM.Add(tangent.Length());
            tangent.Normalize();
            Tangents.Add(tangent);
        }

        // -- [GMT-13] Project point onto edge line --------------------------------------------- --
        // Returns the orthogonal projection of a point onto the infinite line through the edge.
        public Point ClosestPoint(Point point)
        {
            double abx = End.X - Start.X;
            double aby = End.Y - Start.Y;
            double abz = End.Z - Start.Z;
            double pax = point.X - Start.X;
            double pay = point.Y - Start.Y;
            double paz = point.Z - Start.Z;
            double t = GeometryMath.Dot(pax, pay, paz, abx, aby, abz) / GeometryMath.Dot(abx, aby, abz, abx, aby, abz);
            return new Point(Start.X + t * abx, Start.Y + t * aby, Start.Z + t * abz);
        }
    }
}

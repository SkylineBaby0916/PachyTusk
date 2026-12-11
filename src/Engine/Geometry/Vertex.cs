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
    public class Vertex : Point
    {
        public int Index;
        public List<Polygon> Polygons = new List<Polygon>();

        // -- [GMT-52] Construct topology vertex ------------------------------------------------ --
        // Copies 3D coordinates and assigns the vertex topology index.
        public Vertex(Point point, int vertexIndex)
            : base(point.X, point.Y, point.Z)
        {
            Index = vertexIndex;
        }
    }
}

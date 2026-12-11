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
    public class IntersectionEvent
    {
        public double DistanceM;
        public readonly bool HasHit;
        public readonly Point HitPoint;
        public readonly int PolygonIndex;

        // -- [GMT-16] Construct miss intersection event ---------------------------------------- --
        // Initializes an empty ray intersection event representing no hit.
        public IntersectionEvent()
        {
            DistanceM = 0;
            HasHit = false;
            HitPoint = default(Point);
            PolygonIndex = -1;
        }

        // -- [GMT-17] Construct hit intersection event ----------------------------------------- --
        // Stores the intersection point, distance along the ray, and hit polygon index.
        public IntersectionEvent(Point hitPoint, double distanceM, int polygonIndex)
        {
            DistanceM = distanceM;
            HasHit = true;
            HitPoint = hitPoint;
            PolygonIndex = polygonIndex;
        }
    }
}

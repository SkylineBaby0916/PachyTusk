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
    public class Plane
    {
        private readonly double _a;
        private readonly double _b;
        private readonly double _c;
        private readonly double _d;
        private readonly int _hashCode;

        // -- [GMT-24] Construct canonical plane ------------------------------------------------ --
        // Computes the normalized plane equation and rounded hash code from a polygon.
        public Plane(Polygon polygon)
        {
            _a = polygon.Normal.Dx;
            _b = polygon.Normal.Dy;
            _c = polygon.Normal.Dz;
            _d = -(_a * polygon.Points[0].X + _b * polygon.Points[0].Y + _c * polygon.Points[0].Z);

            if (_d < 0)
            {
                _a *= -1;
                _b *= -1;
                _c *= -1;
                _d *= -1;
            }

            _hashCode = (int)(((Math.Round(_d, 3).GetHashCode() * 7 + Math.Round(_a, 3).GetHashCode()) * 11
                + Math.Round(_b, 3).GetHashCode()) * 17
                + Math.Round(_c, 3).GetHashCode());
        }

        public override int GetHashCode()
        {
            return _hashCode;
        }
    }
}

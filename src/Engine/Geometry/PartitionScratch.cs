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
    internal sealed class PartitionScratch
    {
        internal uint[] Stamps = new uint[0];
        internal uint Generation;
        internal int PolygonTests;

        // -- [GMT-22] Advance ray query generation --------------------------------------------- --
        // Resizes the per-polygon stamp buffer and increments the traversal generation counter.
        internal void Begin(int count)
        {
            if (Stamps.Length < count)
            {
                Stamps = new uint[count];
            }

            if (Generation == uint.MaxValue)
            {
                Array.Clear(Stamps, 0, Stamps.Length);
                Generation = 0;
            }

            Generation++;
            PolygonTests = 0;
        }

        // -- [GMT-23] Mark polygon tested for current ray -------------------------------------- --
        // Returns true on the first test of a polygon in the current generation and stamps it.
        internal bool IsFirstTest(int polygonIndex)
        {
            if (Stamps[polygonIndex] == Generation)
            {
                return false;
            }

            Stamps[polygonIndex] = Generation;
            PolygonTests++;
            return true;
        }
    }
}

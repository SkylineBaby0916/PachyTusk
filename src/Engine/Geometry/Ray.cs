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
    public class Ray
    {
        public int ThreadIndex;
        public double X;
        public double Y;
        public double Z;
        public double Dx;
        public double Dy;
        public double Dz;
        public int RayId;

        // -- [GMT-32] Construct ray from point and vector -------------------------------------- --
        // Initializes a ray from an origin point, direction vector, thread index, and ray id.
        public Ray(Point origin, Vector direction, int threadIndex, int rayId)
        {
            RayId = rayId;
            X = origin.X;
            Y = origin.Y;
            Z = origin.Z;
            Dx = direction.Dx;
            Dy = direction.Dy;
            Dz = direction.Dz;
            ThreadIndex = threadIndex;
        }
    }
}

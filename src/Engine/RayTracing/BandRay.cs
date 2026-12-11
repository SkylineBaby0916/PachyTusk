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

using PachyTusk.Engine.Geometry;

namespace PachyTusk.Engine.RayTracing
{
    public class BandRay : Ray
    {
        public double Energy;
        public int BandIndex;
        public double TravelTimeS;
        public int SurfaceIndex;
        public int SourceIndex;
        public double DecimationThreshold;
        public double InverseDecimation;
        public short ScatterMask;
        public double DepartureX;
        public double DepartureY;
        public double DepartureZ;
        public int PrimaryIndex = -1;
        public int Reflections;

        public BandRay()
            : base(new Point(0, 0, 0), new Vector(0, 0, 0), 0, 0)
        {
        }

        public double Decimation
        {
            set
            {
                DecimationThreshold = value;
                InverseDecimation = 1.0 / value;
            }
        }

        public bool WasScattered => (ScatterMask & 2) == 2;

        // -- [RAY-01] Copy departure metadata from band ray ------------------------------------ --
        // Copies emission direction, primary ray index, and reflection count from a parent ray.
        public void CopyDeparture(BandRay parent)
        {
            DepartureX = parent.DepartureX;
            DepartureY = parent.DepartureY;
            DepartureZ = parent.DepartureZ;
            PrimaryIndex = parent.PrimaryIndex;
            Reflections = parent.Reflections;
        }

        // -- [RAY-02] Copy departure from broadband ray ---------------------------------------- --
        // Copies emission direction, primary ray index, and reflection count from a broadband ray.
        public void CopyDeparture(BroadbandRay parent)
        {
            DepartureX = parent.DepartureX;
            DepartureY = parent.DepartureY;
            DepartureZ = parent.DepartureZ;
            PrimaryIndex = parent.PrimaryIndex;
            Reflections = parent.Reflections;
        }

        public void AddLeg(double travelTimeS)
        {
            TravelTimeS += travelTimeS;
        }

        // -- [RAY-03] Split band ray energy ---------------------------------------------------- --
        // Splits a fraction of this band ray into a pooled child ray carrying departure metadata.
        public BandRay SplitRay(double fraction)
        {
            BandRay child = BandRayPool.Instance.Create(
                X,
                Y,
                Z,
                Dx,
                Dy,
                Dz,
                RayId,
                ThreadIndex,
                Energy * fraction,
                TravelTimeS,
                BandIndex,
                SourceIndex,
                DecimationThreshold,
                InverseDecimation,
                ScatterMask,
                SurfaceIndex);
            child.CopyDeparture(this);
            Energy *= 1 - fraction;
            return child;
        }

        public void SetScattered()
        {
            ScatterMask |= 1 << 0;
            ScatterMask |= 1 << 1;
        }

        public void SetSpecular()
        {
            ScatterMask &= ~(1 << 0);
        }
    }
}

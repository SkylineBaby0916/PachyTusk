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
    public class BroadbandRay : Ray
    {
        public double[] Energy = new double[8];
        public double TravelTimeS;
        public int SurfaceIndex;
        public int SourceIndex;
        public double[] DecimationThresholds = new double[8];
        public int[] FrequencyBands = new int[] { 0, 1, 2, 3, 4, 5, 6, 7 };
        public double DepartureX;
        public double DepartureY;
        public double DepartureZ;
        public int PrimaryIndex = -1;
        public int Reflections;

        public BroadbandRay()
            : base(new Point(0, 0, 0), new Vector(0, 0, 0), 0, 0)
        {
        }

        public void AddLeg(double travelTimeS)
        {
            TravelTimeS += travelTimeS;
        }

        public double BandEnergy(int band)
        {
            return Energy[band];
        }

        // -- [RAY-07] Split full band from broadband ray --------------------------------------- --
        // Moves all remaining energy of one octave band into a pooled BandRay and zeroes the band.
        public BandRay SplitRay(int band)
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
                BandEnergy(band),
                TravelTimeS,
                band,
                SourceIndex,
                DecimationThresholds[band],
                0,
                SurfaceIndex);
            child.CopyDeparture(this);
            Energy[band] = 0;
            return child;
        }

        // -- [RAY-08] Split fractional band from broadband ray --------------------------------- --
        // Splits a fraction of one octave band into a pooled BandRay and retains the remainder.
        public BandRay SplitRay(int band, double fraction)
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
                BandEnergy(band) * fraction,
                TravelTimeS,
                band,
                SourceIndex,
                DecimationThresholds[band],
                0,
                SurfaceIndex);
            child.CopyDeparture(this);
            Energy[band] *= 1 - fraction;
            return child;
        }
    }
}

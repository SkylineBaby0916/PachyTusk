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
using PachyTusk.Engine.Geometry;

namespace PachyTusk.Engine.RayTracing
{
    public class Material
    {
        private readonly double[] _absorption = new double[8];
        private readonly double[] _reflection = new double[8];

        // -- [RAY-19] Construct surface absorption material ------------------------------------ --
        // Validates 8-band absorption coefficients and precomputes reflection factors (1 - alpha).
        public Material(double[] absorption)
        {
            if (absorption == null || absorption.Length != 8)
            {
                throw new ArgumentException("Absorption must contain 8 bands.", nameof(absorption));
            }

            _absorption = absorption;
            for (int i = 0; i < absorption.Length; i++)
            {
                _reflection[i] = 1 - absorption[i];
            }
        }

        public void Absorb(ref BandRay ray, out double cosTheta, Vector normal)
        {
            cosTheta = GeometryMath.Dot(normal.Dx, normal.Dy, normal.Dz, ray.Dx, ray.Dy, ray.Dz);
            ray.Energy *= _reflection[ray.BandIndex];
        }

        // -- [RAY-20] Apply broadband surface absorption --------------------------------------- --
        // Scales all 8 band energies by (1 - alpha) and computes cosine of incidence angle.
        public void Absorb(ref BroadbandRay ray, out double cosTheta, Vector normal)
        {
            cosTheta = GeometryMath.Dot(ray.Dx, ray.Dy, ray.Dz, normal.Dx, normal.Dy, normal.Dz);
            for (int b = 0; b < ray.Energy.Length; b++)
            {
                ray.Energy[b] *= _reflection[b];
            }
        }

        public double[] AbsorptionCoefficients()
        {
            return _absorption;
        }

        public double AbsorptionCoefficient(int band)
        {
            return _absorption[band];
        }
    }
}

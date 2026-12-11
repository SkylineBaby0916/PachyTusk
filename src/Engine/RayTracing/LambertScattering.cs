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
using System.Collections.Generic;
using PachyTusk.Engine.Geometry;

namespace PachyTusk.Engine.RayTracing
{
    public class LambertScattering
    {
        private readonly double[,] _scatteringThresholds;

        // -- [RAY-14] Precompute Lambert scattering thresholds --------------------------------- --
        // Stores 8-band scattering coefficients and unbiased late-split decision thresholds.
        public LambertScattering(double[] scattering)
        {
            _scatteringThresholds = new double[8, 3];
            for (int band = 0; band < 8; band++)
            {
                double s = scattering[band];
                _scatteringThresholds[band, 1] = s;
                double width = 0.8 * s * (1 - s);
                _scatteringThresholds[band, 0] = s * (1 - width);
                _scatteringThresholds[band, 2] = s + width * (1 - s);
            }
        }

        // -- [RAY-15] Return scattering coefficients ------------------------------------------- --
        // Extracts the 8-band scattering coefficients stored in the threshold lookup table.
        public double[] Coefficients()
        {
            double[] result = new double[8];
            for (int band = 0; band < 8; band++)
            {
                result[band] = _scatteringThresholds[band, 1];
            }

            return result;
        }

        // -- [RAY-16] Apply early split scattering --------------------------------------------- --
        // Splits scattered per-band rays with Lambertian cosine directions and reflects specularly.
        public void ScatterEarly(
            ref BroadbandRay ray,
            ref Queue<BandRay> rays,
            ref Random random,
            Vector normal,
            double cosTheta)
        {
            if (cosTheta > 0)
            {
                normal *= -1;
                cosTheta *= -1;
            }

            for (int band = 0; band < 8; band++)
            {
                if (ray.BandEnergy(band) == 0)
                {
                    continue;
                }

                BandRay scattered = ray.SplitRay(band, _scatteringThresholds[band, 1]);

                Vector axisZ = normal;
                Vector axisX = new Vector(0, 0, 1);
                double projection = Math.Abs(GeometryMath.Dot(axisZ, axisX));
                if (0.99 < projection && 1.01 > projection)
                {
                    axisX = new Vector(1, 0, 0);
                }

                Vector axisY = GeometryMath.Cross(axisZ, axisX);
                axisX = GeometryMath.Cross(axisY, axisZ);
                axisX.Normalize();
                axisY.Normalize();
                axisZ.Normalize();

                double azimuth = 2.0 * Math.PI * random.NextDouble();
                double scatterDraw = random.NextDouble();
                double zenith = Math.Acos(Math.Sqrt(scatterDraw));
                double x = Math.Cos(azimuth) * Math.Sin(zenith);
                double y = Math.Sin(azimuth) * Math.Sin(zenith);
                double z = Math.Cos(zenith);

                Vector direction = (axisX * x) + (axisY * y) + (axisZ * z);
                direction.Normalize();

                scattered.Dx = direction.Dx;
                scattered.Dy = direction.Dy;
                scattered.Dz = direction.Dz;
                scattered.SetScattered();
                rays.Enqueue(scattered);
            }

            ray.Dx -= normal.Dx * cosTheta * 2;
            ray.Dy -= normal.Dy * cosTheta * 2;
            ray.Dz -= normal.Dz * cosTheta * 2;
        }

        // -- [RAY-17] Apply very-late tail scattering ------------------------------------------ --
        // Chooses either Lambertian diffuse reflection or specular reflection for a tail band ray.
        public void ScatterVeryLate(
            ref BandRay ray,
            ref Random random,
            Vector normal,
            double cosTheta)
        {
            if (random.NextDouble() < _scatteringThresholds[ray.BandIndex, 1])
            {
                if (cosTheta > 0)
                {
                    normal *= -1;
                }

                Vector axisZ = normal;
                Vector axisX = new Vector(0, 0, 1);
                double projection = Math.Abs(GeometryMath.Dot(axisZ, axisX));
                if (0.99 < projection && 1.01 > projection)
                {
                    axisX = new Vector(1, 0, 0);
                }

                Vector axisY = GeometryMath.Cross(axisZ, axisX);
                axisX = GeometryMath.Cross(axisY, axisZ);
                axisX.Normalize();
                axisY.Normalize();
                axisZ.Normalize();

                double azimuth = 2.0 * Math.PI * random.NextDouble();
                double scatterDraw = random.NextDouble();
                double zenith = Math.Acos(Math.Sqrt(scatterDraw));
                double x = Math.Cos(azimuth) * Math.Sin(zenith);
                double y = Math.Sin(azimuth) * Math.Sin(zenith);
                double z = Math.Cos(zenith);

                Vector direction = (axisX * x) + (axisY * y) + (axisZ * z);
                direction.Normalize();

                ray.Dx = direction.Dx;
                ray.Dy = direction.Dy;
                ray.Dz = direction.Dz;
                ray.SetScattered();
            }
            else
            {
                ray.Dx -= normal.Dx * cosTheta * 2;
                ray.Dy -= normal.Dy * cosTheta * 2;
                ray.Dz -= normal.Dz * cosTheta * 2;
                ray.SetSpecular();
            }
        }

        // -- [RAY-18] Apply late thresholded scattering ---------------------------------------- --
        // Branches between specular reflection, split specular+diffuse, and Lambert scattering.
        public void ScatterLate(
            ref BandRay ray,
            ref Queue<BandRay> rays,
            ref Random random,
            Vector normal,
            double cosTheta)
        {
            double selector = random.NextDouble();
            if (selector > _scatteringThresholds[ray.BandIndex, 2])
            {
                ray.Dx -= normal.Dx * cosTheta * 2;
                ray.Dy -= normal.Dy * cosTheta * 2;
                ray.Dz -= normal.Dz * cosTheta * 2;
                ray.SetSpecular();
                return;
            }
            else if (selector > _scatteringThresholds[ray.BandIndex, 0])
            {
                BandRay specularRay = ray.SplitRay(1 - _scatteringThresholds[ray.BandIndex, 1]);
                specularRay.SetSpecular();
                specularRay.Dx -= normal.Dx * cosTheta * 2;
                specularRay.Dy -= normal.Dy * cosTheta * 2;
                specularRay.Dz -= normal.Dz * cosTheta * 2;
                specularRay.SetSpecular();
                rays.Enqueue(specularRay);
            }

            if (cosTheta > 0)
            {
                normal *= -1;
            }

            Vector axisZ = normal;
            Vector axisX = new Vector(0, 0, 1);
            double projection = Math.Abs(GeometryMath.Dot(axisZ, axisX));
            if (0.99 < projection && 1.01 > projection)
            {
                axisX = new Vector(1, 0, 0);
            }

            Vector axisY = GeometryMath.Cross(axisZ, axisX);
            axisX = GeometryMath.Cross(axisY, axisZ);
            axisX.Normalize();
            axisY.Normalize();
            axisZ.Normalize();

            double azimuth = 2.0 * Math.PI * random.NextDouble();
            double scatterDraw = random.NextDouble();
            double zenith = Math.Acos(Math.Sqrt(scatterDraw));
            double x = Math.Cos(azimuth) * Math.Sin(zenith);
            double y = Math.Sin(azimuth) * Math.Sin(zenith);
            double z = Math.Cos(zenith);

            Vector direction = (axisX * x) + (axisY * y) + (axisZ * z);
            direction.Normalize();

            ray.Dx = direction.Dx;
            ray.Dy = direction.Dy;
            ray.Dz = direction.Dz;
            ray.SetScattered();
        }
    }
}

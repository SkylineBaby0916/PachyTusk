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
using PachyTusk.Engine.RayTracing;

namespace PachyTusk.Engine.Receiver
{
    [Serializable]
    public class ReceiverSphere
    {
        public Point Origin;
        public int SampleRateHz;
        public double RadiusM;
        protected double[] AttenuationDbPerM = new double[8];
        protected internal double RadiusSquaredM2;
        protected internal double SizeModifier;
        private double _soundSpeedMPerS;
        private double _inverseSoundSpeedSPerM;

        // -- [RCV-17] Construct 1 m spherical receiver ----------------------------------------- --
        // Initializes receiver position, air attenuation, sound speed, and track-length scale.
        public ReceiverSphere(Point center, double[] attenuationDbPerM, double soundSpeedMPerS, int sampleRateHz)
        {
            if (attenuationDbPerM == null || attenuationDbPerM.Length != 8)
            {
                throw new ArgumentException("Provide an octave attenuation spectrum.", nameof(attenuationDbPerM));
            }

            RadiusM = 1;
            RadiusSquaredM2 = RadiusM * RadiusM;
            SampleRateHz = sampleRateHz;
            Origin = new Point(center.X, center.Y, center.Z);
            SoundSpeedMPerS = soundSpeedMPerS;
            AttenuationDbPerM = (double[])attenuationDbPerM.Clone();
            SizeModifier = 3.0 / (2.0 * Math.PI * RadiusM * RadiusM * RadiusM);
        }

        public double SoundSpeedMPerS
        {
            get => _soundSpeedMPerS;
            set
            {
                _soundSpeedMPerS = value;
                _inverseSoundSpeedSPerM = 1 / value;
            }
        }

        protected double InverseSoundSpeedSPerM => _inverseSoundSpeedSPerM;

        public virtual void CheckBroadbandRay(BroadbandRay ray, Point endPoint)
        {
        }

        public virtual void CheckRay(BandRay ray, Point endPoint)
        {
        }

        // -- [RCV-18] Test ray-sphere intersection along leg ----------------------------------- --
        // Checks whether a broadband ray segment intersects the 1 m sphere before its hit point.
        public virtual bool SimpleCheck(BroadbandRay ray, Point endPoint)
        {
            double mx = ray.X - Origin.X;
            double my = ray.Y - Origin.Y;
            double mz = ray.Z - Origin.Z;
            double b = GeometryMath.Dot(mx, my, mz, ray.Dx, ray.Dy, ray.Dz);
            double c = GeometryMath.Dot(mx, my, mz, mx, my, mz) - RadiusSquaredM2;
            if (c > 0 && b > 0)
            {
                return false;
            }

            double discriminant = b * b - c;
            if (discriminant < 0)
            {
                return false;
            }

            double t1 = -b - Math.Sqrt(discriminant);
            double t2 = -b + Math.Sqrt(discriminant);
            double t = (t1 + t2) * 0.5;
            if (t > 0 && t * t < SquaredDistanceM2(endPoint.X, endPoint.Y, endPoint.Z, ray.X, ray.Y, ray.Z))
            {
                return true;
            }

            return false;
        }

        protected virtual double MediumLoss(BroadbandRay ray, int band, double distanceM)
        {
            return 1;
        }

        protected virtual double MediumLoss(BandRay ray, int band, double distanceM)
        {
            return 1;
        }

        protected double SquaredDistanceM2(double x1, double y1, double z1, double x2, double y2, double z2)
        {
            double dx = x2 - x1;
            double dy = y2 - y1;
            double dz = z2 - z1;
            return dx * dx + dy * dy + dz * dz;
        }
    }
}

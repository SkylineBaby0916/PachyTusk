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
using System.Linq;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.RayTracing;

namespace PachyTusk.Engine.Receiver
{
    [Serializable]
    public class ReceiverBank
    {
        public ReceiverSphere[] Receivers;
        public int SampleRateHz;
        public double CutoffTimeS;
        public Point Min;
        public Point Max;

        // -- [RCV-15] Construct receiver bank from points -------------------------------------- --
        // Instantiates spherical receivers for all points and computes their bounding box.
        public ReceiverBank(IList<Point> points, Scene scene, int sampleRateHz, double cutoffTimeS)
        {
            SampleRateHz = sampleRateHz;
            CutoffTimeS = cutoffTimeS;
            Point[] receiverPoints = points.ToArray();
            Receivers = new ReceiverSphere[receiverPoints.Length];
            Min = new Point(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);
            Max = new Point(double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity);

            for (int i = 0; i < receiverPoints.Length; i++)
            {
                Receivers[i] = new ReceiverSphere(
                    receiverPoints[i],
                    scene.AttenuationDbPerM(),
                    scene.SoundSpeedMPerS(),
                    sampleRateHz);

                if (receiverPoints[i].X > Max.X)
                {
                    Max.X = receiverPoints[i].X;
                }

                if (receiverPoints[i].Y > Max.Y)
                {
                    Max.Y = receiverPoints[i].Y;
                }

                if (receiverPoints[i].Z > Max.Z)
                {
                    Max.Z = receiverPoints[i].Z;
                }

                if (receiverPoints[i].X < Min.X)
                {
                    Min.X = receiverPoints[i].X;
                }

                if (receiverPoints[i].Y < Min.Y)
                {
                    Min.Y = receiverPoints[i].Y;
                }

                if (receiverPoints[i].Z < Min.Z)
                {
                    Min.Z = receiverPoints[i].Z;
                }
            }
        }

        public virtual int Count => Receivers.Length;

        public virtual void CheckBroadbandRay(BroadbandRay ray, Point endPoint)
        {
            foreach (ReceiverSphere receiver in Receivers)
            {
                receiver.CheckBroadbandRay(ray, endPoint);
            }
        }

        public virtual void CheckRay(BandRay ray, Point endPoint)
        {
            foreach (ReceiverSphere receiver in Receivers)
            {
                receiver.CheckRay(ray, endPoint);
            }
        }

        // -- [RCV-16] Test broadband ray hits across receivers --------------------------------- --
        // Returns boolean hit flags for each receiver without recording energy.
        public virtual bool[] SimpleCheck(BroadbandRay ray, Point endPoint, double lengthM)
        {
            bool[] hits = new bool[Receivers.Length];
            for (int i = 0; i < Receivers.Length; i++)
            {
                hits[i] = Receivers[i].SimpleCheck(ray, endPoint);
            }

            return hits;
        }

        public Point Origin(int index)
        {
            return Receivers[index].Origin;
        }
    }
}

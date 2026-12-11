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

using System.Collections.Concurrent;
using System.Threading;

namespace PachyTusk.Engine.RayTracing
{
    public class BandRayPool
    {
        private static BandRayPool _instance;
        protected int Count;
        private readonly SemaphoreSlim _semaphore;
        private readonly SemaphoreSlim _growthLock;
        private readonly ConcurrentBag<BandRay> _pool;

        // -- [RAY-04] Construct expandable band-ray pool --------------------------------------- --
        // Preallocates reusable BandRay objects in a ConcurrentBag with semaphore gating.
        private BandRayPool(int capacity = 5000)
        {
            _instance = this;
            Count = capacity;
            _semaphore = new SemaphoreSlim(0, 10000000);
            _growthLock = new SemaphoreSlim(1, 1);
            _pool = new ConcurrentBag<BandRay>();
            for (int i = 0; i < capacity; i++)
            {
                _pool.Add(new BandRay());
            }

            _semaphore.Release(Count);
        }

        public static BandRayPool Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new BandRayPool();
                }

                return _instance;
            }
        }

        public BandRay Pull
        {
            get
            {
                if (!_semaphore.Wait(0))
                {
                    if (_growthLock.Wait(0))
                    {
                        do
                        {
                            if (Count + 100 < 10000000)
                            {
                                for (int i = 0; i < 100; i++)
                                {
                                    _pool.Add(new BandRay());
                                }

                                Count += 100;
                                _semaphore.Release(100);
                            }
                        }
                        while (_semaphore.CurrentCount == 0);

                        _growthLock.Release();
                    }

                    _semaphore.Wait();
                }

                _pool.TryTake(out BandRay ray);
                ray.X = 0;
                ray.Y = 0;
                ray.Z = 0;
                ray.Dx = 0;
                ray.Dy = 0;
                ray.Dz = 0;
                ray.BandIndex = 0;
                ray.Energy = 0;
                ray.ScatterMask = 0;
                ray.DecimationThreshold = 0;
                ray.InverseDecimation = 0;
                ray.RayId = 0;
                ray.SurfaceIndex = -1;
                ray.TravelTimeS = 0;
                ray.SourceIndex = 0;
                ray.ThreadIndex = 0;
                ray.DepartureX = 0;
                ray.DepartureY = 0;
                ray.DepartureZ = 0;
                ray.PrimaryIndex = -1;
                ray.Reflections = 0;
                return ray;
            }
        }

        public static void Initialize()
        {
            _instance = new BandRayPool();
        }

        // -- [RAY-05] Create band ray with inverse decimation ---------------------------------- --
        // Acquires a pooled BandRay with explicit decimation threshold and precomputed inverse.
        public BandRay Create(
            double x,
            double y,
            double z,
            double dx,
            double dy,
            double dz,
            int rayId,
            int threadIndex,
            double energy,
            double travelTimeS,
            int bandIndex,
            int sourceIndex,
            double decimationThreshold,
            double inverseDecimation,
            short scatterMask,
            int surfaceIndex = -1)
        {
            BandRay ray = Pull;
            ray.X = x;
            ray.Y = y;
            ray.Z = z;
            ray.Dx = dx;
            ray.Dy = dy;
            ray.Dz = dz;
            ray.RayId = rayId;
            ray.ThreadIndex = threadIndex;
            ray.Energy = energy;
            ray.TravelTimeS = travelTimeS;
            ray.BandIndex = bandIndex;
            ray.SourceIndex = sourceIndex;
            ray.Decimation = decimationThreshold;
            ray.InverseDecimation = inverseDecimation;
            ray.ScatterMask = scatterMask;
            ray.SurfaceIndex = surfaceIndex;
            return ray;
        }

        // -- [RAY-06] Create band ray with computed inverse ------------------------------------ --
        // Acquires a pooled BandRay and computes the inverse of its decimation threshold.
        public BandRay Create(
            double x,
            double y,
            double z,
            double dx,
            double dy,
            double dz,
            int rayId,
            int threadIndex,
            double energy,
            double travelTimeS,
            int bandIndex,
            int sourceIndex,
            double decimationThreshold,
            short scatterMask,
            int surfaceIndex = -1)
        {
            BandRay ray = Pull;
            ray.X = x;
            ray.Y = y;
            ray.Z = z;
            ray.Dx = dx;
            ray.Dy = dy;
            ray.Dz = dz;
            ray.RayId = rayId;
            ray.ThreadIndex = threadIndex;
            ray.Energy = energy;
            ray.TravelTimeS = travelTimeS;
            ray.BandIndex = bandIndex;
            ray.SourceIndex = sourceIndex;
            ray.Decimation = decimationThreshold;
            ray.InverseDecimation = 1.0 / decimationThreshold;
            ray.ScatterMask = scatterMask;
            ray.SurfaceIndex = surfaceIndex;
            return ray;
        }

        public void Release(BandRay ray)
        {
            _pool.Add(ray);
            _semaphore.Release();
        }
    }
}

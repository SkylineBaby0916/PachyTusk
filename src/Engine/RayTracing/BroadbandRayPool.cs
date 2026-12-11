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

using System.Threading;

namespace PachyTusk.Engine.RayTracing
{
    public class BroadbandRayPool
    {
        private static BroadbandRayPool _instance;
        protected int Count;
        protected int Position;
        private readonly SemaphoreSlim _semaphore;
        private readonly BroadbandRay[] _pool;
        private readonly object _positionLock = new object();

        // -- [RAY-09] Construct broadband ray ring pool ---------------------------------------- --
        // Preallocates a fixed ring buffer of BroadbandRay objects gated by a counting semaphore.
        private BroadbandRayPool(int capacity = 200000)
        {
            _instance = this;
            Count = capacity;
            _semaphore = new SemaphoreSlim(0, Count);
            _pool = new BroadbandRay[capacity];
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = new BroadbandRay();
            }

            _semaphore.Release(Count);
        }

        public static BroadbandRayPool Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new BroadbandRayPool();
                }

                return _instance;
            }
        }

        public BroadbandRay Pull
        {
            get
            {
                _semaphore.Wait();
                int position = NextPosition;
                BroadbandRay ray = _pool[position];
                ray.Dx = 0;
                ray.Dy = 0;
                ray.Dz = 0;
                ray.X = 0;
                ray.Y = 0;
                ray.Z = 0;
                ray.Energy = new double[8];
                ray.DecimationThresholds = new double[8];
                ray.FrequencyBands = new int[0];
                ray.TravelTimeS = 0;
                ray.RayId = 0;
                ray.SurfaceIndex = -1;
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
            _instance = new BroadbandRayPool();
        }

        // -- [RAY-10] Create 8-band broadband ray from pool ------------------------------------ --
        // Acquires a pooled BroadbandRay initialized with all 8 octave bands and departure vector.
        public BroadbandRay Create(
            double x,
            double y,
            double z,
            double dx,
            double dy,
            double dz,
            int rayId,
            int threadIndex,
            double[] energy,
            double travelTimeS,
            int sourceIndex,
            int surfaceIndex = -1)
        {
            BroadbandRay ray = Pull;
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
            ray.FrequencyBands = new int[8] { 0, 1, 2, 3, 4, 5, 6, 7 };
            ray.SourceIndex = sourceIndex;
            ray.SurfaceIndex = surfaceIndex;
            ray.DepartureX = dx;
            ray.DepartureY = dy;
            ray.DepartureZ = dz;
            ray.PrimaryIndex = -1;
            ray.Reflections = 0;
            return ray;
        }

        // -- [RAY-11] Create band-subset ray from pool ----------------------------------------- --
        // Acquires a pooled BroadbandRay initialized with an explicit band array and departure.
        public BroadbandRay Create(
            double x,
            double y,
            double z,
            double dx,
            double dy,
            double dz,
            int rayId,
            int threadIndex,
            double[] energy,
            double travelTimeS,
            int sourceIndex,
            int[] bands,
            int surfaceIndex = -1)
        {
            BroadbandRay ray = Pull;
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
            ray.FrequencyBands = bands;
            ray.SourceIndex = sourceIndex;
            ray.SurfaceIndex = surfaceIndex;
            ray.DepartureX = dx;
            ray.DepartureY = dy;
            ray.DepartureZ = dz;
            ray.PrimaryIndex = -1;
            ray.Reflections = 0;
            return ray;
        }

        public void Release()
        {
            _semaphore.Release();
        }

        private int NextPosition
        {
            get
            {
                int position;
                lock (_positionLock)
                {
                    Position++;
                    if (Position >= Count)
                    {
                        Position = 0;
                    }

                    position = Position;
                }

                return position;
            }
        }
    }
}

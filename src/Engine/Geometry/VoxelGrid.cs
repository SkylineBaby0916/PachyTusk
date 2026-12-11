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
using System.Collections.Generic;
using System.Threading;

namespace PachyTusk.Engine.Geometry
{
    public class VoxelGrid
    {
        public Topology[] Topologies;
        public List<int>[,,,] VoxelInventory;
        protected int VoxelCountX;
        protected int VoxelCountY;
        protected int VoxelCountZ;
        protected AxisAlignedBox[,,] Voxels;
        protected Point BoxDimensionsM;
        protected Point VoxelDimensionsM;
        protected AxisAlignedBox OuterBox;
        protected double EpsilonM = 0.001;
        private readonly ThreadLocal<PartitionScratch> _queryScratch =
            new ThreadLocal<PartitionScratch>(() => new PartitionScratch());

        // -- [GMT-53] Build adaptive voxel grid ------------------------------------------------ --
        // Subdivides bounding boxes in parallel until max depth or target polygon density is met.
        public VoxelGrid(Topology[] topologies, int maxDepth, int targetPolygons)
        {
            if (maxDepth < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDepth));
            }

            if (targetPolygons < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(targetPolygons));
            }

            ValidateTopologies(topologies);
            Topologies = topologies;
            Point maxPoint = new Point(double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity);
            Point minPoint = new Point(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);

            for (int m = 0; m < Topologies.Length; m++)
            {
                if ((Topologies[m].Max.X + 0.01) > maxPoint.X)
                {
                    maxPoint.X = Topologies[m].Max.X + EpsilonM;
                }

                if ((Topologies[m].Max.Y + 0.01) > maxPoint.Y)
                {
                    maxPoint.Y = Topologies[m].Max.Y + EpsilonM;
                }

                if ((Topologies[m].Max.Z + 0.01) > maxPoint.Z)
                {
                    maxPoint.Z = Topologies[m].Max.Z + EpsilonM;
                }

                if ((Topologies[m].Min.X - 0.01) < minPoint.X)
                {
                    minPoint.X = Topologies[m].Min.X - EpsilonM;
                }

                if ((Topologies[m].Min.Y - 0.01) < minPoint.Y)
                {
                    minPoint.Y = Topologies[m].Min.Y - EpsilonM;
                }

                if ((Topologies[m].Min.Z - 0.01) < minPoint.Z)
                {
                    minPoint.Z = Topologies[m].Min.Z - EpsilonM;
                }
            }

            OuterBox = new AxisAlignedBox(
                minPoint.X - 0.1,
                minPoint.Y - 0.1,
                minPoint.Z - 0.1,
                maxPoint.X + 0.1,
                maxPoint.Y + 0.1,
                maxPoint.Z + 0.1);

            VoxelCountX = 1;
            VoxelCountY = 1;
            VoxelCountZ = 1;
            Voxels = new AxisAlignedBox[1, 1, 1];
            Voxels[0, 0, 0] = new AxisAlignedBox(
                minPoint.X - 0.1,
                minPoint.Y - 0.1,
                minPoint.Z - 0.1,
                maxPoint.X + 0.1,
                maxPoint.Y + 0.1,
                maxPoint.Z + 0.1);
            VoxelInventory = new List<int>[1, 1, 1, Topologies.Length];
            for (int i = 0; i < Topologies.Length; i++)
            {
                VoxelInventory[0, 0, 0, i] = new List<int>();
            }

            BoxDimensionsM = new Point(
                OuterBox.MaxCorner.X - OuterBox.MinCorner.X,
                OuterBox.MaxCorner.Y - OuterBox.MinCorner.Y,
                OuterBox.MaxCorner.Z - OuterBox.MinCorner.Z);

            for (int i = 0; i < Topologies.Length; i++)
            {
                for (int j = 0; j < Topologies[i].PolygonCount; j++)
                {
                    VoxelInventory[0, 0, 0, i].Add(j);
                }
            }

            VoxelDimensionsM = new Point(BoxDimensionsM);
            for (int k = 0; k < maxDepth; k++)
            {
                VoxelCountX = 2 * Voxels.GetLength(0);
                VoxelCountY = 2 * Voxels.GetLength(1);
                VoxelCountZ = 2 * Voxels.GetLength(2);

                AxisAlignedBox[,,] nextVoxels = new AxisAlignedBox[VoxelCountX, VoxelCountY, VoxelCountZ];
                List<int>[,,,] nextInventory = new List<int>[VoxelCountX, VoxelCountY, VoxelCountZ, Topologies.Length];

                VoxelDimensionsM = new Point(
                    BoxDimensionsM.X / VoxelCountX,
                    BoxDimensionsM.Y / VoxelCountY,
                    BoxDimensionsM.Z / VoxelCountZ);

                int processorCount = Environment.ProcessorCount;

                for (int m = 0; m < Topologies.Length; m++)
                {
                    Thread[] workers = new Thread[processorCount];
                    for (int p = 0; p < processorCount; p++)
                    {
                        SliceParameters slice = new SliceParameters(
                            p * VoxelCountX / processorCount,
                            (p + 1) * VoxelCountX / processorCount,
                            m);
                        ParameterizedThreadStart start = delegate (object state)
                        {
                            SliceParameters sp = (SliceParameters)state;
                            for (int x = sp.StartVoxel; x < sp.EndVoxel; x++)
                            {
                                for (int y = 0; y < VoxelCountY; y++)
                                {
                                    for (int z = 0; z < VoxelCountZ; z++)
                                    {
                                        nextInventory[x, y, z, sp.TopologyIndex] = new List<int>();
                                        Point voxelMin = new Point(
                                            x * VoxelDimensionsM.X - EpsilonM,
                                            y * VoxelDimensionsM.Y - EpsilonM,
                                            z * VoxelDimensionsM.Z - EpsilonM);
                                        Point voxelMax = new Point(
                                            (x + 1) * VoxelDimensionsM.X + EpsilonM,
                                            (y + 1) * VoxelDimensionsM.Y + EpsilonM,
                                            (z + 1) * VoxelDimensionsM.Z + EpsilonM);
                                        AxisAlignedBox box = new AxisAlignedBox(
                                            voxelMin + OuterBox.MinCorner,
                                            voxelMax + OuterBox.MinCorner);
                                        nextVoxels[x, y, z] = box;
                                        int prevX = (int)Math.Floor((double)x / 2);
                                        int prevY = (int)Math.Floor((double)y / 2);
                                        int prevZ = (int)Math.Floor((double)z / 2);
                                        foreach (int i in VoxelInventory[prevX, prevY, prevZ, sp.TopologyIndex])
                                        {
                                            if (box.OverlapsPolygon(Topologies[sp.TopologyIndex].Polygons[i].Points))
                                            {
                                                nextInventory[x, y, z, sp.TopologyIndex].Add(i);
                                            }
                                        }

                                        if (nextInventory[x, y, z, sp.TopologyIndex] == null)
                                        {
                                            throw new Exception("Whoops... Null Voxels Detected");
                                        }
                                    }
                                }
                            }
                        };
                        workers[p] = new Thread(start);
                        workers[p].Start(slice);
                    }

                    foreach (Thread worker in workers)
                    {
                        worker.Join();
                    }
                }

                Voxels = nextVoxels;
                VoxelInventory = nextInventory;

                double sum = 0;
                int nonEmptyCount = 0;
                for (int m = 0; m < Topologies.Length; m++)
                {
                    for (int x = 0; x < Voxels.GetLength(0); x++)
                    {
                        for (int y = 0; y < Voxels.GetLength(1); y++)
                        {
                            for (int z = 0; z < Voxels.GetLength(2); z++)
                            {
                                if (nextInventory[x, y, z, m].Count > 0)
                                {
                                    sum += nextInventory[x, y, z, m].Count;
                                    nonEmptyCount++;
                                }
                            }
                        }
                    }
                }

                if (nonEmptyCount == 0 || (k > 1 && sum / nonEmptyCount < targetPolygons))
                {
                    return;
                }
            }
        }

        public bool Shoot(Ray ray, int topologyIndex, out IntersectionEvent hitEvent)
        {
            return Shoot(ray, topologyIndex, out hitEvent, -1, -1);
        }

        // -- [GMT-54] Traverse voxel grid for nearest ray hit ---------------------------------- --
        // Walks cells along the ray via DDA traversal and returns the closest polygon hit.
        public bool Shoot(
            Ray ray,
            int topologyIndex,
            out IntersectionEvent hitEvent,
            int originPolygon1,
            int originPolygon2 = -1)
        {
            if ((uint)topologyIndex >= (uint)Topologies.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(topologyIndex));
            }

            hitEvent = new IntersectionEvent();
            PartitionScratch state = _queryScratch.Value;
            state.Begin(Topologies[topologyIndex].PolygonCount);
            if (!PartitionBounds.IsValidRay(ray))
            {
                return false;
            }

            PartitionBounds bounds = PartitionBounds.From(OuterBox.MinPoint, OuterBox.MaxPoint);
            if (!bounds.Intersect(ray, double.PositiveInfinity, out double entry, out double exit))
            {
                return false;
            }

            int x = CellIndex(ray.X + entry * ray.Dx, OuterBox.MinPoint.X, VoxelDimensionsM.X, VoxelCountX);
            int y = CellIndex(ray.Y + entry * ray.Dy, OuterBox.MinPoint.Y, VoxelDimensionsM.Y, VoxelCountY);
            int z = CellIndex(ray.Z + entry * ray.Dz, OuterBox.MinPoint.Z, VoxelDimensionsM.Z, VoxelCountZ);
            int sx = Math.Sign(ray.Dx);
            int sy = Math.Sign(ray.Dy);
            int sz = Math.Sign(ray.Dz);
            double tx = NextBoundary(ray.X, ray.Dx, OuterBox.MinPoint.X, VoxelDimensionsM.X, x, sx);
            double ty = NextBoundary(ray.Y, ray.Dy, OuterBox.MinPoint.Y, VoxelDimensionsM.Y, y, sy);
            double tz = NextBoundary(ray.Z, ray.Dz, OuterBox.MinPoint.Z, VoxelDimensionsM.Z, z, sz);
            double dx = sx == 0 ? double.PositiveInfinity : Math.Abs(VoxelDimensionsM.X / ray.Dx);
            double dy = sy == 0 ? double.PositiveInfinity : Math.Abs(VoxelDimensionsM.Y / ray.Dy);
            double dz = sz == 0 ? double.PositiveInfinity : Math.Abs(VoxelDimensionsM.Z / ray.Dz);
            double closest = double.PositiveInfinity;
            int bestIndex = -1;
            Point bestPoint = null;

            while (true)
            {
                foreach (int polyIndex in VoxelInventory[x, y, z, topologyIndex])
                {
                    if (polyIndex == originPolygon1 || polyIndex == originPolygon2 || !state.IsFirstTest(polyIndex))
                    {
                        continue;
                    }

                    if (Topologies[topologyIndex].Intersect(
                            polyIndex,
                            ray,
                            out Point hitPoint,
                            out _,
                            out _,
                            out double t)
                        && t > 1e-10
                        && (t < closest || (t == closest && polyIndex < bestIndex)))
                    {
                        closest = t;
                        bestIndex = polyIndex;
                        bestPoint = hitPoint;
                    }
                }

                double next = Math.Min(tx, Math.Min(ty, tz));
                if (closest < next || next > exit || double.IsPositiveInfinity(next))
                {
                    break;
                }

                if (tx <= ty && tx <= tz)
                {
                    x += sx;
                    tx += dx;
                }
                else if (ty <= tz)
                {
                    y += sy;
                    ty += dy;
                }
                else
                {
                    z += sz;
                    tz += dz;
                }

                if (x < 0 || x >= VoxelCountX || y < 0 || y >= VoxelCountY || z < 0 || z >= VoxelCountZ)
                {
                    break;
                }
            }

            if (bestIndex < 0)
            {
                return false;
            }

            hitEvent = new IntersectionEvent(bestPoint, closest, bestIndex);
            return true;
        }

        // -- [GMT-55] Validate voxel grid input topologies ------------------------------------- --
        // Verifies that all topologies exist and have finite, ordered bounding coordinates.
        private static void ValidateTopologies(Topology[] topologies)
        {
            if (topologies == null || topologies.Length == 0)
            {
                throw new ArgumentException("At least one topology is required.", nameof(topologies));
            }

            foreach (Topology topology in topologies)
            {
                if (topology == null
                    || !PartitionBounds.IsFinite(topology.Min.X)
                    || !PartitionBounds.IsFinite(topology.Max.X)
                    || !PartitionBounds.IsFinite(topology.Min.Y)
                    || !PartitionBounds.IsFinite(topology.Max.Y)
                    || !PartitionBounds.IsFinite(topology.Min.Z)
                    || !PartitionBounds.IsFinite(topology.Max.Z)
                    || topology.Min.X > topology.Max.X
                    || topology.Min.Y > topology.Max.Y
                    || topology.Min.Z > topology.Max.Z)
                {
                    throw new ArgumentException("Grid topologies must have valid bounds.", nameof(topologies));
                }
            }
        }

        private static int CellIndex(double coordinate, double min, double width, int count)
        {
            return Math.Max(0, Math.Min(count - 1, (int)Math.Floor((coordinate - min) / width)));
        }

        // -- [GMT-56] Compute next voxel plane parameter --------------------------------------- --
        // Computes ray parameter t to the next grid plane along one axis, or +infinity if zero.
        private static double NextBoundary(
            double origin,
            double direction,
            double min,
            double width,
            int cell,
            int step)
        {
            return step == 0
                ? double.PositiveInfinity
                : (min + (cell + (step > 0 ? 1 : 0)) * width - origin) / direction;
        }

        private struct SliceParameters
        {
            public int StartVoxel;
            public int EndVoxel;
            public int TopologyIndex;

            public SliceParameters(int startVoxel, int endVoxel, int topologyIndex)
            {
                StartVoxel = startVoxel;
                EndVoxel = endVoxel;
                TopologyIndex = topologyIndex;
            }
        }
    }
}

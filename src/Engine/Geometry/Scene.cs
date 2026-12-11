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
using PachyTusk.Engine.Air;
using PachyTusk.Engine.RayTracing;

namespace PachyTusk.Engine.Geometry
{
    public class Scene
    {
        private const int VoxelDepth = 7;
        private const int VoxelMaxPolygons = 3;

        public Random RandomGenerator;
        public bool IsValid;
        public double[] PlaneAreasM2;
        protected List<Material> AbsorptionData = new List<Material>();
        protected List<LambertScattering> ScatteringData = new List<LambertScattering>();
        protected UniformMedium Medium;
        protected Topology[] Topologies;
        private VoxelGrid _partition;
        private double[][] _polygonPlaneFractions;
        private int[][] _objectMembers;
        private List<int> _objectIndices;

        // -- [GMT-33] Initialize acoustic scene medium ----------------------------------------- --
        // Initializes the uniform air medium from temperature, humidity, and pressure.
        public Scene(double temperatureC, double humidityPercent, double ambientPressureHpa)
        {
            IsValid = false;
            RandomGenerator = new Random();
            double temperatureK = temperatureC + 273.15;
            Medium = new UniformMedium(ambientPressureHpa, temperatureK, humidityPercent);
        }

        public List<Material> AbsorptionMaterials => AbsorptionData;

        public List<LambertScattering> ScatteringMaterials => ScatteringData;

        public Edge[] RawEdges => Topologies[0].PlaneEdges;

        public int ObjectCount => _objectMembers.Length;

        public int[][] ObjectMembers => _objectMembers;

        // -- [GMT-34] Construct scene topology and materials ----------------------------------- --
        // Builds the scene topology, per-polygon material tables, object maps, and plane areas.
        public void Construct(Point[][][] geometry, List<Material> materials, List<LambertScattering> scatterings)
        {
            if (materials.Count != geometry.Length && scatterings.Count != geometry.Length)
            {
                throw new Exception("The number of material codes must match the numer of objects in the model...");
            }

            List<Point[]> polygons = new List<Point[]>();
            AbsorptionData = new List<Material>();
            ScatteringData = new List<LambertScattering>();

            for (int i = 0; i < geometry.Length; i++)
            {
                for (int j = 0; j < geometry[i].Length; j++)
                {
                    polygons.Add(geometry[i][j]);
                    AbsorptionData.Add(materials[i]);
                    ScatteringData.Add(scatterings[i]);
                }
            }

            Topologies = new Topology[1];
            Topologies[0] = new Topology(polygons.ToArray());

            int done = 0;
            _objectIndices = new List<int>();
            _objectMembers = new int[geometry.Length][];
            for (int i = 0; i < geometry.Length; i++)
            {
                _objectMembers[i] = new int[geometry[i].Length];
                for (int j = 0; j < geometry[i].Length; j++)
                {
                    _objectMembers[i][j] = done + j;
                    _objectIndices.Add(i);
                }

                done += geometry[i].Length;
            }

            PlaneAreasM2 = new double[Topologies[0].PlaneMembers.Count];
            _polygonPlaneFractions = new double[Topologies[0].PlaneMembers.Count][];

            for (int q = 0; q < Topologies[0].PlaneMembers.Count; q++)
            {
                foreach (int t in Topologies[0].PlaneMembers[q])
                {
                    PlaneAreasM2[q] += Topologies[0].PolygonAreaM2(t);
                }
            }

            for (int q = 0; q < Topologies[0].PlaneMembers.Count; q++)
            {
                _polygonPlaneFractions[q] = new double[Topologies[0].PlaneMembers[q].Count];
                _polygonPlaneFractions[q][0] =
                    Topologies[0].PolygonAreaM2(Topologies[0].PlaneMembers[q][0]) / PlaneAreasM2[q];
                for (int t = 1; t < Topologies[0].PlaneMembers[q].Count; t++)
                {
                    _polygonPlaneFractions[q][t] +=
                        _polygonPlaneFractions[q][t - 1]
                        + Topologies[0].PolygonAreaM2(Topologies[0].PlaneMembers[q][t]) / PlaneAreasM2[q];
                }
            }

            IsValid = true;
        }

        public void Absorb(ref BandRay ray, out double cosTheta)
        {
            AbsorptionData[ray.SurfaceIndex].Absorb(ref ray, out cosTheta, Normal(ray.SurfaceIndex));
        }

        public void Absorb(ref BroadbandRay ray, out double cosTheta)
        {
            AbsorptionData[ray.SurfaceIndex].Absorb(ref ray, out cosTheta, Normal(ray.SurfaceIndex));
        }

        // -- [GMT-35] Delegate early broadband scattering -------------------------------------- --
        // Dispatches early broadband scattering to the hit polygon scattering material.
        public void ScatterEarly(
            ref BroadbandRay ray,
            ref Queue<BandRay> rays,
            ref Random random,
            double cosTheta)
        {
            ScatteringData[ray.SurfaceIndex].ScatterEarly(
                ref ray,
                ref rays,
                ref random,
                Normal(ray.SurfaceIndex),
                cosTheta);
        }

        // -- [GMT-36] Delegate late band-ray scattering ---------------------------------------- --
        // Dispatches late single-band scattering to the hit polygon scattering material.
        public void ScatterLate(
            ref BandRay ray,
            ref Queue<BandRay> rays,
            ref Random random,
            double cosTheta)
        {
            ScatteringData[ray.SurfaceIndex].ScatterLate(
                ref ray,
                ref rays,
                ref random,
                Normal(ray.SurfaceIndex),
                cosTheta);
        }

        // -- [GMT-37] Delegate very-late tail scattering --------------------------------------- --
        // Dispatches very-late tail scattering to the hit polygon scattering material.
        public void ScatterSimple(
            ref BandRay ray,
            ref Random random,
            double cosTheta)
        {
            ScatteringData[ray.SurfaceIndex].ScatterVeryLate(
                ref ray,
                ref random,
                Normal(ray.SurfaceIndex),
                cosTheta);
        }

        // -- [GMT-38] Reflect broadband ray specularly ----------------------------------------- --
        // Reflects a broadband ray direction across the local surface normal at a polygon.
        public void ReflectRay(ref BroadbandRay ray, ref int polygonIndex)
        {
            Vector normal = Normal(polygonIndex);
            double dot2 = GeometryMath.Dot(ray.Dx, ray.Dy, ray.Dz, normal.Dx, normal.Dy, normal.Dz) * 2;
            ray.Dx -= normal.Dx * dot2;
            ray.Dy -= normal.Dy * dot2;
            ray.Dz -= normal.Dz * dot2;
        }

        public Point MirrorImage(Point point, int topologyIndex, int polygonIndex)
        {
            double distanceM = Topologies[0].DistanceToPlaneM(point, polygonIndex);
            return point - 2 * Topologies[topologyIndex].Normal(polygonIndex) * distanceM;
        }

        // -- [GMT-39] Partition scene into voxel grid ------------------------------------------ --
        // Finalizes topology bounds with extra points and builds the voxel spatial partition.
        public void Partition(List<Point> extraPoints, int maxDepth, int maxPolygons)
        {
            for (int i = 0; i < Topologies.Length; i++)
            {
                Topologies[i].FinishTopology(extraPoints);
            }

            _partition = new VoxelGrid(Topologies, maxDepth, maxPolygons);
        }

        public void Partition(List<Point> extraPoints)
        {
            Partition(extraPoints, VoxelDepth, VoxelMaxPolygons);
        }

        // -- [GMT-40] Shoot single-hit scene ray ----------------------------------------------- --
        // Casts a ray against the spatial partition and returns the nearest polygon hit.
        public bool Shoot(
            Ray ray,
            out double u,
            out double v,
            out int polygonIndex,
            out Point hitPoint,
            out double distanceM)
        {
            if (_partition.Shoot(ray, 0, out IntersectionEvent hit))
            {
                polygonIndex = hit.PolygonIndex;
                hitPoint = hit.HitPoint;
                distanceM = hit.DistanceM;
                u = 0;
                v = 0;
                return true;
            }

            polygonIndex = 0;
            hitPoint = new Point();
            distanceM = 0;
            u = 0;
            v = 0;
            return false;
        }

        // -- [GMT-41] Shoot list-output scene ray ---------------------------------------------- --
        // Casts a ray and packages the nearest intersection into single-element output lists.
        public bool Shoot(
            Ray ray,
            out double u,
            out double v,
            out int polygonIndex,
            out List<Point> hitPoints,
            out List<double> distancesM,
            out List<int> regionCodes)
        {
            if (_partition.Shoot(ray, 0, out IntersectionEvent hit))
            {
                polygonIndex = hit.PolygonIndex;
                hitPoints = new List<Point> { hit.HitPoint };
                distancesM = new List<double> { hit.DistanceM };
                regionCodes = new List<int> { 0 };
                u = 0;
                v = 0;
                return true;
            }

            polygonIndex = 0;
            hitPoints = new List<Point>();
            distancesM = new List<double>();
            u = 0;
            v = 0;
            regionCodes = new List<int> { 0 };
            return false;
        }

        public bool Shoot(Ray ray, int topologyIndex, out IntersectionEvent hitEvent)
        {
            return _partition.Shoot(ray, topologyIndex, out hitEvent);
        }

        public double[] AttenuationDbPerM()
        {
            return Medium.AttenuationDbPerM();
        }

        public double Impedance()
        {
            return Medium.Impedance();
        }

        public double SoundSpeedMPerS()
        {
            return Medium.SoundSpeedMPerS();
        }

        public Vector Normal(int polygonIndex)
        {
            return Topologies[0].Normal(polygonIndex);
        }

        public int PolygonCount()
        {
            return Topologies[0].PolygonCount;
        }

        public double SurfaceAreaM2(int polygonIndex)
        {
            return Topologies[0].PolygonAreaM2(polygonIndex);
        }

        public int ObjectIndex(int polygonIndex)
        {
            return _objectIndices[polygonIndex];
        }

        public Point Max()
        {
            return Topologies[0].Max;
        }

        public Point Min()
        {
            return Topologies[0].Min;
        }
    }
}

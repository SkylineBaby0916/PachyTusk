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
using Rhino.Geometry;

namespace PachyTusk.Grasshopper
{
    public static class ModelBuilder
    {
        // -- [GH-22] Build meshed acoustic model from Breps ------------------------------------ --
        // Meshes Rhino Brep faces with coarsening, checks planarity, and strips degenerate faces.
        public static ModelData Build(IList<Brep> breps, SurfaceMaterial material)
        {
            ModelData data = new ModelData();
            List<Brep> faces = new List<Brep>();
            List<int> faceBrepIndices = new List<int>();
            for (int i = 0; i < breps.Count; i++)
            {
                if (breps[i] == null || !breps[i].IsValid)
                {
                    throw new ArgumentException($"Breps: Brep {i + 1} is not valid.");
                }

                Brep brep = breps[i];
                data.Edges += brep.Edges.Count(
                    edge => edge.Valence != EdgeAdjacency.Interior || !edge.IsSmoothManifoldEdge());
                for (int f = 0; f < brep.Faces.Count; f++)
                {
                    faces.Add(brep.Faces[f].DuplicateFace(false));
                    faceBrepIndices.Add(i + 1);
                }
            }

            data.Faces = faces.Count;

            MeshingParameters meshingParameters = new MeshingParameters
            {
                JaggedSeams = false,
                MaximumEdgeLength = 343d / 1000d,
                MinimumEdgeLength = 343d / 1000d,
                SimplePlanes = true,
                RefineGrid = true,
            };
            Mesh[][] meshed;
            while (true)
            {
                meshed = faces.Select((face, index) => MeshFace(face, index, meshingParameters)).ToArray();
                if (meshed.Sum(meshes => meshes.Sum(mesh => mesh.Faces.Count)) < ModelData.PolygonLimit
                    || meshingParameters.MaximumEdgeLength >= 20)
                {
                    break;
                }

                meshingParameters.MaximumEdgeLength *= 1.5;
                meshingParameters.MinimumEdgeLength *= 1.5;
            }

            data.MeshEdgeLengthM = meshingParameters.MaximumEdgeLength;
            if (meshingParameters.MaximumEdgeLength > 0.343 + 1e-9)
            {
                data.Notes.Add(ModelData.Coarsened(meshingParameters.MaximumEdgeLength));
            }

            List<Engine.Geometry.Point[][]> model = new List<Engine.Geometry.Point[][]>();
            for (int q = 0; q < faces.Count; q++)
            {
                Brep singleFaceBrep = faces[q];
                BrepFace face = singleFaceBrep.Faces[0];
                data.AreaM2 += AreaMassProperties.Compute(singleFaceBrep)?.Area ?? 0;
                if (!face.IsPlanar())
                {
                    SurfaceCurvature curvature = face.CurvatureAt(0.1, 0.1);
                    if (curvature != null
                        && Math.Max(Math.Abs(curvature.Kappa(0)), Math.Abs(curvature.Kappa(1))) > 1E-2)
                    {
                        data.CurvedBreps.Add(faceBrepIndices[q]);
                    }
                }

                foreach (Mesh mesh in meshed[q])
                {
                    if (mesh.Faces.Count < 1)
                    {
                        continue;
                    }

                    List<Engine.Geometry.Point[]> polygons = new List<Engine.Geometry.Point[]>();
                    for (int u = 0; u < mesh.Faces.Count; u++)
                    {
                        MeshFace meshFace = mesh.Faces[u];
                        int vertexCount = meshFace.IsQuad ? 4 : 3;
                        Engine.Geometry.Point[] polygon = new Engine.Geometry.Point[vertexCount];
                        for (int k = 0; k < vertexCount; k++)
                        {
                            Point3d vertex = mesh.Vertices.Point3dAt(meshFace[k]);
                            polygon[k] = new Engine.Geometry.Point(vertex.X, vertex.Y, vertex.Z);
                        }

                        if (IsDegenerate(ref polygon))
                        {
                            continue;
                        }

                        polygons.Add(polygon);
                    }

                    if (polygons.Count == 0)
                    {
                        continue;
                    }

                    model.Add(polygons.ToArray());
                    data.Materials.Add(material);
                    data.Polygons += polygons.Count;
                }
            }

            data.Model = model.ToArray();
            return data;
        }

        // -- [GH-23] Mesh single Brep face with retry ------------------------------------------ --
        // Meshes one Brep face, halving minimum edge length up to 30 times when Rhino returns null.
        private static Mesh[] MeshFace(Brep face, int index, MeshingParameters meshingParameters)
        {
            MeshingParameters local = new MeshingParameters
            {
                JaggedSeams = meshingParameters.JaggedSeams,
                MaximumEdgeLength = meshingParameters.MaximumEdgeLength,
                MinimumEdgeLength = meshingParameters.MinimumEdgeLength,
                SimplePlanes = true,
                RefineGrid = true,
            };
            Mesh[] meshes;
            int attempts = 0;
            do
            {
                meshes = Mesh.CreateFromBrep(face, local);
                if (meshes == null)
                {
                    local.MinimumEdgeLength /= 2;
                }
            }
            while (meshes == null && ++attempts < 30);

            if (meshes == null || meshes.All(mesh => mesh.Faces.Count < 1))
            {
                throw new ArgumentException($"Breps: face {index + 1} could not be meshed.");
            }

            return meshes;
        }

        // -- [GH-24] Filter degenerate mesh polygons ------------------------------------------- --
        // Drops zero-area polygons and collapses quads with one degenerate triangle into triangles.
        private static bool IsDegenerate(ref Engine.Geometry.Point[] polygon)
        {
            if (polygon.Length == 4)
            {
                Vector ab = polygon[1] - polygon[0];
                Vector ac = polygon[2] - polygon[0];
                if (GeometryMath.Cross(ab, ac).Length() < 1E-6)
                {
                    Vector db = polygon[1] - polygon[3];
                    Vector dc = polygon[2] - polygon[3];
                    if (GeometryMath.Cross(db, dc).Length() < 1E-6)
                    {
                        return true;
                    }

                    polygon = new[] { polygon[1], polygon[2], polygon[3] };
                }
                else
                {
                    Vector db = polygon[1] - polygon[3];
                    Vector dc = polygon[2] - polygon[3];
                    if (GeometryMath.Cross(db, dc).Length() < 1E-6)
                    {
                        polygon = new[] { polygon[0], polygon[1], polygon[2] };
                    }
                }
            }
            else
            {
                Vector ab = polygon[1] - polygon[0];
                Vector ac = polygon[2] - polygon[0];
                if (GeometryMath.Cross(ab, ac).Length() < 1E-6)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

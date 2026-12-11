// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Linq;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.RayTracing;

namespace PachyTusk.Grasshopper
{
    public sealed class ModelData
    {
        public const int PolygonLimit = 100000;

        public Point[][][] Model;
        public List<SurfaceMaterial> Materials = new List<SurfaceMaterial>();
        public int Faces;
        public int Edges;
        public int Polygons;
        public double AreaM2;
        public SortedSet<int> CurvedBreps = new SortedSet<int>();
        public double MeshEdgeLengthM;
        public List<string> Notes = new List<string>();

        // -- [GH-26] Format mesh coarsening remark --------------------------------------------- --
        // Formats the remark shown when mesh edge length is increased to stay under polygon limit.
        public static string Coarsened(double edgeLengthM)
        {
            return $"Breps: mesh edge length increased to {edgeLengthM:F3} m to stay below {PolygonLimit:N0} polygons.";
        }

        public string Summary()
        {
            string head = $"Geometry: {Faces} faces ({Polygons} polygons), {Edges} edges, {AreaM2:F1} m2";
            return string.Join(Environment.NewLine, new[] { head }.Concat(Notes));
        }
    }
}

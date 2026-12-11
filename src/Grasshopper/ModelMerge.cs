// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System.Collections.Generic;
using System.Linq;

namespace PachyTusk.Grasshopper
{
    public static class ModelMerge
    {
        // -- [GH-27] Merge geometry component outputs ------------------------------------------ --
        // Concatenates geometry polygons, per-object materials, totals, and notes in wired order.
        public static ModelData Merge(IList<ModelData> parts)
        {
            if (parts.Count == 1)
            {
                return parts[0];
            }

            ModelData merged = new ModelData
            {
                Model = parts.SelectMany(part => part.Model).ToArray(),
                Materials = parts.SelectMany(part => part.Materials).ToList(),
                Faces = parts.Sum(part => part.Faces),
                Edges = parts.Sum(part => part.Edges),
                Polygons = parts.Sum(part => part.Polygons),
                AreaM2 = parts.Sum(part => part.AreaM2),
                MeshEdgeLengthM = parts.Max(part => part.MeshEdgeLengthM),
                Notes = parts.SelectMany(part => part.Notes).Distinct().ToList(),
            };
            merged.Notes.Add($"{parts.Count} Geometry components merged.");
            return merged;
        }
    }
}

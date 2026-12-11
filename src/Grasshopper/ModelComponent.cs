// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Grasshopper.Kernel;
using PachyTusk.Engine.RayTracing;
using Rhino.Geometry;

namespace PachyTusk.Grasshopper
{
    public class ModelComponent : GH_Component
    {
        public ModelComponent()
            : base("Geometry", "GEO", "Room geometry with one material.", Tab.Name, Tab.Simulation)
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a04");

        protected override Bitmap Icon => Icons.Get("GEO");

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddBrepParameter("Breps", "B", "Room geometry (Breps).", GH_ParamAccess.list);
            p.AddGenericParameter("Material", "M", "Material (MAT).", GH_ParamAccess.list);
            p[1].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Geometry", "GEO", "Geometry (GEO).", GH_ParamAccess.item);
            p.AddTextParameter("Summary", "S", "Geometry summary.", GH_ParamAccess.item);
        }

        // -- [GH-25] Mesh and validate geometry Breps ------------------------------------------ --
        // Validates unit system and material, meshes Breps, rejects curved faces, and outputs data.
        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            List<Brep> breps = new List<Brep>();
            List<object> materialObjects = new List<object>();
            if (!dataAccess.GetDataList(0, breps))
            {
                return;
            }

            dataAccess.GetDataList(1, materialObjects);
            materialObjects.RemoveAll(item => item == null);
            List<SurfaceMaterial> materials = materialObjects.Select(Unwrap.As<SurfaceMaterial>).ToList();
            if (materials.Count == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, Messages.Connect("Material", "Material", "MAT"));
                return;
            }

            if (materials.Any(material => material == null))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, Messages.Connect("Material", "Material", "MAT"));
                return;
            }

            if (materials.Count > 1)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Material: multiple materials are not available.");
                return;
            }

            if (!Units.IsMeterUnitSystem)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, Units.MetersRequiredMessage);
                return;
            }

            ModelData data;
            try
            {
                data = ModelBuilder.Build(breps, materials[0]);
            }
            catch (ArgumentException error)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
                return;
            }

            if (data.CurvedBreps.Count > 0)
            {
                foreach (int brepIndex in data.CurvedBreps)
                {
                    AddRuntimeMessage(
                        GH_RuntimeMessageLevel.Error,
                        $"Breps: curved surfaces are not available (Brep {brepIndex}).");
                }

                return;
            }

            foreach (string note in data.Notes)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, note);
            }

            dataAccess.SetData(0, data);
            dataAccess.SetData(1, data.Summary());
        }
    }
}

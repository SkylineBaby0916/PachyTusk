// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Grasshopper.Kernel;
using PachyTusk.Engine.RayTracing;
using PachyTusk.Engine.Result;

namespace PachyTusk.Grasshopper
{
    public class MaterialComponent : GH_Component
    {
        public MaterialComponent()
            : base("Material", "MAT", "Material from absorption and scattering coefficients.", Tab.Name, Tab.Simulation)
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a03");

        protected override Bitmap Icon => Icons.Get("MAT");

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddTextParameter("Name", "N", "Material name.", GH_ParamAccess.item, "Default");
            p.AddNumberParameter("Absorption coefficient", "A", "Absorption coefficients (BAND).", GH_ParamAccess.list);
            p.AddNumberParameter("Scattering coefficient", "S", "Scattering coefficients (BAND).", GH_ParamAccess.list);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Material", "MAT", "Material (MAT).", GH_ParamAccess.item);
        }

        // -- [GH-19] Validate and construct surface material ----------------------------------- --
        // Checks 8-band absorption and scattering lists and outputs a SurfaceMaterial instance.
        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            string name = string.Empty;
            List<double> absorption = new List<double>();
            List<double> scattering = new List<double>();
            dataAccess.GetData(0, ref name);
            dataAccess.GetDataList(1, absorption);
            dataAccess.GetDataList(2, scattering);
            if (!ValidateCoefficients(absorption, "Absorption coefficient")
                || !ValidateCoefficients(scattering, "Scattering coefficient"))
            {
                return;
            }

            dataAccess.SetData(
                0,
                new SurfaceMaterial
                {
                    Name = name,
                    Absorption = absorption.ToArray(),
                    Scattering = scattering.ToArray(),
                });
        }

        // -- [GH-20] Validate 8-band material coefficients ------------------------------------- --
        // Verifies that an absorption or scattering list has 8 values within [0.00, 1.00].
        private bool ValidateCoefficients(List<double> values, string input)
        {
            if (values.Count != Bands.Count)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, Messages.Connect(input, "Band table", "BAND"));
                return false;
            }

            if (values.Any(x => !(x >= 0 && x <= 1)))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"{input}: values must be between 0.00 and 1.00.");
                return false;
            }

            return true;
        }
    }
}

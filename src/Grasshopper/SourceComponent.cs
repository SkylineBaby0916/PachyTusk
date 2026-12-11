// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace PachyTusk.Grasshopper
{
    public class SourceComponent : GH_Component
    {
        public SourceComponent()
            : base("Source", "SRC", "Source positions, numbered S01, S02, ... in order.", Tab.Name, Tab.Simulation)
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a05");

        protected override Bitmap Icon => Icons.Get("SRC");

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter("Points", "P", "Source positions.", GH_ParamAccess.list);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Sources", "SRC", "Sources (SRC).", GH_ParamAccess.list);
        }

        // -- [GH-53] Emit numbered sound source points ----------------------------------------- --
        // Reads source Point3d inputs and outputs sequentially labeled S01..Snn NamedPoint items.
        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            dataAccess.SetDataList(0, PointsComponent.Read(dataAccess, "S"));
        }
    }
}

// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace PachyTusk.Grasshopper
{
    public class ReceiverComponent : GH_Component
    {
        public ReceiverComponent()
            : base("Receiver", "REC", "Receiver positions, numbered R01, R02, ... in order.", Tab.Name, Tab.Simulation)
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a06");

        protected override Bitmap Icon => Icons.Get("REC");

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddPointParameter("Points", "P", "Receiver positions.", GH_ParamAccess.list);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Receivers", "REC", "Receivers (REC).", GH_ParamAccess.list);
        }

        // -- [GH-35] Emit numbered receiver points --------------------------------------------- --
        // Reads receiver Point3d inputs and outputs sequentially labeled R01..Rnn NamedPoint items.
        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            dataAccess.SetDataList(0, PointsComponent.Read(dataAccess, "R"));
        }
    }
}

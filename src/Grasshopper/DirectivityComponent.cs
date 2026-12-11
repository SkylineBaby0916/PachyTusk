// PachyTusk. Licensed under the GNU General Public License v3 or later.

using Grasshopper.Kernel;
using PachyTusk.Grasshopper.Editor;
using PachyTusk.Synthesis;
using Rhino.UI;

namespace PachyTusk.Grasshopper
{
    public abstract class DirectivityComponent : GH_Component
    {
        protected DirectivityComponent(string name, string nickname, string description)
            : base(name, nickname, description, Tab.Name, Tab.Synthesis)
        {
        }

        public abstract void OpenEditor();

        public override void CreateAttributes()
        {
            m_attributes = new EditorAttributes(this);
        }

        // -- [GH-15] Register directivity orientation inputs ----------------------------------- --
        // Registers Yaw, Pitch, and Roll degree inputs shared by DIR-S and DIR-R components.
        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddNumberParameter("Yaw", "Y", "Rotation about the Z axis in deg.", GH_ParamAccess.item, 0);
            p.AddNumberParameter("Pitch", "P", "Rotation up from the XY plane in deg.", GH_ParamAccess.item, 0);
            p.AddNumberParameter("Roll", "R", "Rotation about the main axis in deg.", GH_ParamAccess.item, 0);
        }

        // -- [GH-16] Read directivity yaw, pitch, and roll ------------------------------------- --
        // Reads Yaw, Pitch, and Roll input angles in degrees and returns an Orientation value.
        protected Orientation ReadOrientation(IGH_DataAccess dataAccess)
        {
            double yawDeg = 0;
            double pitchDeg = 0;
            double rollDeg = 0;
            dataAccess.GetData(0, ref yawDeg);
            dataAccess.GetData(1, ref pitchDeg);
            dataAccess.GetData(2, ref rollDeg);
            return new Orientation(yawDeg, pitchDeg, rollDeg);
        }

        protected override void AppendAdditionalComponentMenuItems(System.Windows.Forms.ToolStripDropDown menu)
        {
            Menu_AppendItem(menu, "Edit...", (sender, args) => OpenEditor());
        }

        protected bool ShowEditor(EditorState state, string title)
        {
            return new DirectivityEditor(state, title).ShowModal(RhinoEtoApp.MainWindow);
        }
    }
}

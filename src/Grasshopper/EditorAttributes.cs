// PachyTusk. Licensed under the GNU General Public License v3 or later.

using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;

namespace PachyTusk.Grasshopper
{
    internal sealed class EditorAttributes : GH_ComponentAttributes
    {
        public EditorAttributes(IGH_Component owner)
            : base(owner)
        {
        }

        // -- [GH-17] Handle component double-click to edit ------------------------------------- --
        // Opens the directivity editor when the user double-clicks a DIR-S or DIR-R component.
        public override GH_ObjectResponse RespondToMouseDoubleClick(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (Owner is DirectivityComponent editorComponent)
            {
                editorComponent.OpenEditor();
                return GH_ObjectResponse.Handled;
            }

            return base.RespondToMouseDoubleClick(sender, e);
        }
    }
}

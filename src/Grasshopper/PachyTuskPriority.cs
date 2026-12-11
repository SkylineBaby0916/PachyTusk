// PachyTusk. Licensed under the GNU General Public License v3 or later.

using Grasshopper.Kernel;

namespace PachyTusk.Grasshopper
{
    public class PachyTuskPriority : GH_AssemblyPriority
    {
        // -- [GH-30] Register Grasshopper tab icon --------------------------------------------- --
        // Registers the PachyTusk ribbon tab icon and symbol during Grasshopper startup.
        public override GH_LoadingInstruction PriorityLoad()
        {
            global::Grasshopper.Instances.ComponentServer.AddCategoryIcon(Tab.Name, Icons.Get("PachyTusk_Tab"));
            global::Grasshopper.Instances.ComponentServer.AddCategorySymbolName(Tab.Name, 'P');
            return GH_LoadingInstruction.Proceed;
        }
    }
}

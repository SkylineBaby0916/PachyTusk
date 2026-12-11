// PachyTusk. Licensed under the GNU General Public License v3 or later.

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;

namespace PachyTusk.Grasshopper
{
    internal static class Unwrap
    {
        // -- [GH-66] Extract typed Grasshopper parameter --------------------------------------- --
        // Unwraps a GH_ObjectWrapper or IGH_Goo item from an input parameter into target type T.
        public static bool Get<T>(IGH_DataAccess dataAccess, int index, out T value)
            where T : class
        {
            value = null;
            object raw = null;
            if (!dataAccess.GetData(index, ref raw) || raw == null)
            {
                return false;
            }

            if (raw is GH_ObjectWrapper wrapper)
            {
                raw = wrapper.Value;
            }
            else if (raw is IGH_Goo goo)
            {
                raw = goo.ScriptVariable();
            }

            value = raw as T;
            return value != null;
        }

        public static T As<T>(object item)
            where T : class
        {
            return (item as GH_ObjectWrapper)?.Value as T ?? item as T;
        }
    }
}

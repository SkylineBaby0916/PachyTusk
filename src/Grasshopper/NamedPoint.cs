// PachyTusk. Licensed under the GNU General Public License v3 or later.

using Rhino.Geometry;

namespace PachyTusk.Grasshopper
{
    public sealed class NamedPoint
    {
        public Point3d Point;
        public string Name;

        // -- [GH-28] Format named point summary ------------------------------------------------ --
        // Formats a labeled source or receiver position with two-decimal meter coordinates.
        public override string ToString()
        {
            return $"{Name} ({Point.X:F2}, {Point.Y:F2}, {Point.Z:F2})";
        }
    }
}

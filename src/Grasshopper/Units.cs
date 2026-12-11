// PachyTusk. Licensed under the GNU General Public License v3 or later.

using Rhino;
using Rhino.Geometry;

namespace PachyTusk.Grasshopper
{
    internal static class Units
    {
        public const string MetersRequiredMessage = "Breps: set the Rhino units to meters.";

        public static bool IsMeterUnitSystem =>
            RhinoDoc.ActiveDoc == null || RhinoDoc.ActiveDoc.ModelUnitSystem == UnitSystem.Meters;

        // -- [GH-65] Convert Rhino point to engine point --------------------------------------- --
        // Copies Rhino Point3d coordinates directly into an engine Point without unit scaling.
        public static Engine.Geometry.Point ToEnginePoint(Point3d point)
        {
            return new Engine.Geometry.Point(point.X, point.Y, point.Z);
        }
    }
}

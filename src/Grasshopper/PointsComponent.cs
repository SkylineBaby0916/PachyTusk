// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System.Collections.Generic;
using System.Linq;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace PachyTusk.Grasshopper
{
    internal static class PointsComponent
    {
        // -- [GH-31] Read numbered points from parameter --------------------------------------- --
        // Reads Rhino Point3d inputs and assigns sequential 1-based labels with the given prefix.
        public static List<NamedPoint> Read(IGH_DataAccess dataAccess, string prefix)
        {
            List<Point3d> points = new List<Point3d>();
            dataAccess.GetDataList(0, points);
            return points
                .Select((point, index) => new NamedPoint { Point = point, Name = $"{prefix}{index + 1:00}" })
                .ToList();
        }
    }
}

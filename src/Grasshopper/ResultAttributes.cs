// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;
using PachyTusk.Engine.Result;
using Rhino.Geometry;

namespace PachyTusk.Grasshopper
{
    internal static class ResultAttributes
    {
        // -- [GH-38] Parse simulation result JSON attributes ----------------------------------- --
        // Deserializes the JSON attribute block stored inside a .tusk result file.
        public static Dictionary<string, object> Parse(string json)
        {
            return (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = int.MaxValue }
                .DeserializeObject(json);
        }

        // -- [GH-39] Parse 3D point from JSON attributes --------------------------------------- --
        // Reads a 3-element coordinate array from parsed attributes into a Rhino Point3d.
        public static Point3d Point(Dictionary<string, object> attributes, string key)
        {
            double[] coordinates = ((IEnumerable)attributes[key])
                .Cast<object>()
                .Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))
                .ToArray();
            return new Point3d(coordinates[0], coordinates[1], coordinates[2]);
        }

        // -- [GH-40] Format source-receiver pair label ----------------------------------------- --
        // Extracts 1-based source and receiver indices from attributes as an Sxx Ryy label.
        public static string Pair(string json)
        {
            Dictionary<string, object> attributes = Parse(BatchData.Strip(json));
            int sourceIndex = Convert.ToInt32(attributes["source_index"]);
            int receiverIndex = Convert.ToInt32(attributes["receiver_index"]);
            return $"S{sourceIndex:00} R{receiverIndex:00}";
        }
    }
}

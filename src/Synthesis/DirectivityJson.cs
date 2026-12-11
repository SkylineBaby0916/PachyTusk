// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace PachyTusk.Synthesis
{
    internal static class DirectivityJson
    {
        private static readonly CultureInfo _invariant = CultureInfo.InvariantCulture;

        // -- [SYN-07] Parse directivity JSON object -------------------------------------------- --
        // Deserializes a JSON dictionary and wraps format or validation failures with "JSON file:".
        public static T Read<T>(string json, Func<Dictionary<string, object>, T> build)
        {
            try
            {
                if (!(new JavaScriptSerializer().DeserializeObject(json) is Dictionary<string, object> fields))
                {
                    throw new ArgumentException("not a JSON object.");
                }

                return build(fields);
            }
            catch (Exception ex) when (ex is ArgumentException
                || ex is InvalidCastException
                || ex is FormatException
                || ex is InvalidOperationException
                || ex is OverflowException)
            {
                throw new ArgumentException(
                    "JSON file: " + (ex is ArgumentException ? ex.Message : "unreadable value."),
                    ex);
            }
        }

        // -- [SYN-08] Require directivity JSON key --------------------------------------------- --
        // Retrieves a required key from the JSON dictionary or throws if it is missing.
        public static object Need(Dictionary<string, object> fields, string key)
        {
            if (!fields.ContainsKey(key))
            {
                throw new ArgumentException($"key '{key}' is missing.");
            }

            return fields[key];
        }

        // -- [SYN-09] Parse directivity grid divisions ----------------------------------------- --
        // Validates that a JSON key is an integer division count from 1 to MaxDivisions.
        public static int Divisions(Dictionary<string, object> fields, string key)
        {
            double value = Number(Need(fields, key));
            if (!Directions.ValidDivisions(value))
            {
                throw new ArgumentException($"'{key}' must be an integer from 1 to {Directions.MaxDivisions}.");
            }

            return (int)value;
        }

        public static double Number(object value)
        {
            return Convert.ToDouble(value, _invariant);
        }

        public static double[] Numbers(object value)
        {
            return ((IEnumerable)value).Cast<object>().Select(Number).ToArray();
        }

        public static double[][] Matrix(object value)
        {
            return ((IEnumerable)value).Cast<object>().Select(Numbers).ToArray();
        }

        public static string Text(double value)
        {
            return Math.Round(value, 3).ToString("0.###", _invariant);
        }

        public static string Array(double[] values)
        {
            return "[" + string.Join(", ", values.Select(Text)) + "]";
        }

        public static string Rows(double[][] matrix)
        {
            return "[\n    " + string.Join(",\n    ", matrix.Select(Array)) + "\n  ]";
        }

        public static string Object(params (string Key, string Value)[] items)
        {
            return "{\n" + string.Join(",\n", items.Select(item => $"  \"{item.Key}\": {item.Value}")) + "\n}\n";
        }
    }
}

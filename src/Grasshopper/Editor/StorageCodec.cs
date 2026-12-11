// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PachyTusk.Grasshopper.Editor
{
    internal static class StorageCodec
    {
        private static readonly CultureInfo _invariant = CultureInfo.InvariantCulture;

        // -- [EDT-71] Encode and decode .gh storage strings ------------------------------------ --
        // Serializes and parses semicolon-delimited key-value records with round-trip doubles.
        public static string FormatNumbers(double[] values)
        {
            return string.Join(" ", values.Select(x => x.ToString("R", _invariant)));
        }

        public static double[] ParseNumbers(string text)
        {
            return text
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => double.Parse(x, NumberStyles.Float, _invariant))
                .ToArray();
        }

        public static string Join(params (string key, string value)[] items)
        {
            return string.Join(";", items.Select(item => $"{item.key}={item.value}"));
        }

        // -- [EDT-72] Parse semicolon-delimited storage map ------------------------------------ --
        // Splits key=value pairs from a serialized directivity string into a lookup dictionary.
        public static Dictionary<string, string> Split(string text)
        {
            return text
                .Split(';')
                .Select(line => line.Trim())
                .Where(line => line.Contains('='))
                .ToDictionary(
                    line => line.Substring(0, line.IndexOf('=')),
                    line => line.Substring(line.IndexOf('=') + 1));
        }
    }
}

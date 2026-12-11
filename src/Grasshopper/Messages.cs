// PachyTusk. Licensed under the GNU General Public License v3 or later.

namespace PachyTusk.Grasshopper
{
    internal static class Messages
    {
        public const string Folder = "Output path: give a folder.";

        // -- [GH-21] Format missing component input message ------------------------------------ --
        // Formats standardized connection and multiplicity messages for Grasshopper components.
        public static string Connect(string input, string component, string nickname)
        {
            return $"{input}: connect a {component} ({nickname}) component.";
        }

        public static string Multiple(string input)
        {
            return $"{input}: multiple values are not available.";
        }
    }
}

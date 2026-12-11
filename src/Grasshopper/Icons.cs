// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace PachyTusk.Grasshopper
{
    internal static class Icons
    {
        private static readonly Dictionary<string, Bitmap> _cache = new Dictionary<string, Bitmap>();

        // -- [GH-18] Load embedded component icon ---------------------------------------------- --
        // Loads and caches a PNG icon bitmap from the assembly embedded resources.
        public static Bitmap Get(string name)
        {
            lock (_cache)
            {
                if (_cache.TryGetValue(name, out Bitmap bitmap))
                {
                    return bitmap;
                }

                using (Stream stream = typeof(Icons).Assembly.GetManifestResourceStream($"Icons.{name}.png"))
                {
                    bitmap = stream == null ? null : new Bitmap(stream);
                }

                _cache[name] = bitmap;
                return bitmap;
            }
        }
    }
}

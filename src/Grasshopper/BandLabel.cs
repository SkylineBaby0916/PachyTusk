// PachyTusk. Licensed under the GNU General Public License v3 or later.

using PachyTusk.Engine.Result;

namespace PachyTusk.Grasshopper
{
    internal static class BandLabel
    {
        // -- [GH-13] Format octave band label -------------------------------------------------- --
        // Formats an octave band center frequency as Hz or kHz for component and editor labels.
        public static string Hz(int band)
        {
            return Bands.CentersHz[band] >= 1000
                ? $"{Bands.CentersHz[band] / 1000} kHz"
                : $"{Bands.CentersHz[band]} Hz";
        }
    }
}

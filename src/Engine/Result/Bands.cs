// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;

namespace PachyTusk.Engine.Result
{
    public static class Bands
    {
        public const int Count = 8;
        public static readonly double[] CentersHz = { 63, 125, 250, 500, 1000, 2000, 4000, 8000 };
        public static readonly double BandRatio = Math.Pow(10, 0.3);

        // -- [RES-01] Compute exact octave mid-band frequency ---------------------------------- --
        // Computes IEC 61260-1 base-10 mid-band frequency 1000 * 10^(0.3 * (band - 4)) Hz.
        public static double ExactHz(int band)
        {
            return 1000.0 * Math.Pow(BandRatio, band - 4);
        }

        public static string Name(int band)
        {
            return CentersHz[band] >= 1000 ? $"{CentersHz[band] / 1000}k" : $"{CentersHz[band]}";
        }
    }
}

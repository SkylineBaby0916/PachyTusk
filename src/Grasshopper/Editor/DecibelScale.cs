// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;

namespace PachyTusk.Grasshopper.Editor
{
    public static class DecibelScale
    {
        public const double FloorDb = -60;
        public const double MaxDb = 10;

        // -- [EDT-01] Clamp and round editor decibel levels ------------------------------------ --
        // Clamps dB values into [-60, +10] and rounds dragged levels to 0.5 dB increments.
        public static double Clamp(double valueDb)
        {
            return Math.Max(FloorDb, Math.Min(MaxDb, valueDb));
        }

        public static double RoundHalf(double valueDb)
        {
            return Math.Round(valueDb * 2) / 2;
        }
    }
}

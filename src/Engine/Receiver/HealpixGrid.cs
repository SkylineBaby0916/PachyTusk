// Port of ang2pix_ring_z_phi / pix2ang_ring_z_phi from HEALPix chealpix.c
// (https://raw.githubusercontent.com/healpy/healpixmirror/master/src/C/subs/chealpix.c,
//  Copyright (C) 1997-2016 K. M. Gorski, E. Hivon, M. Reinecke, B. D. Wandelt, A. J. Banday,
//  M. Bartelmann, R. Ansari & K. M. Ganga; GPL v2 or later).
// Modified for PachyTusk (2026); the methods are described in METHODS.md.

using System;

namespace PachyTusk.Engine.Receiver
{
    public sealed class HealpixGrid
    {
        private const double TwoThird = 2.0 / 3.0;
        private const double HalfPi = Math.PI / 2;
        private const double InverseHalfPi = 2 / Math.PI;

        // -- [RCV-09] Construct HEALPix RING grid ---------------------------------------------- --
        // Validates Nside and precomputes total bin count and uniform per-bin solid angle.
        public HealpixGrid(int nside)
        {
            if (nside < 1 || nside > 8192)
            {
                throw new ArgumentOutOfRangeException(nameof(nside));
            }

            Nside = nside;
            DirectionBinCount = 12 * nside * nside;
            BinSolidAngleSr = Math.PI / (3.0 * nside * nside);
        }

        public int Nside { get; }

        public int DirectionBinCount { get; }

        public double BinSolidAngleSr { get; }

        // -- [RCV-10] Map spherical angle to HEALPix bin --------------------------------------- --
        // Maps (z = cos theta, phi) to a 0-based HEALPix RING bin index across caps and belt.
        public int DirectionBin(double z, double phi)
        {
            int n = Nside;
            double absZ = Math.Abs(z);
            double quadrant = FloatModulo(phi, 2 * Math.PI) * InverseHalfPi;
            if (absZ <= TwoThird)
            {
                double term1 = n * (0.5 + quadrant);
                double term2 = n * z * 0.75;
                int ascendingIndex = (int)(term1 - term2);
                int descendingIndex = (int)(term1 + term2);
                int ringIndex = n + 1 + ascendingIndex - descendingIndex;
                int shift = 1 - (ringIndex & 1);
                int phiIndex = (ascendingIndex + descendingIndex - n + shift + 1) / 2;
                phiIndex = IntModulo(phiIndex, 4 * n);
                return n * (n - 1) * 2 + (ringIndex - 1) * 4 * n + phiIndex;
            }
            else
            {
                double frac = quadrant - (int)quadrant;
                double root = n * Math.Sqrt(3 * (1 - absZ));
                int ascendingIndex = (int)(frac * root);
                int descendingIndex = (int)((1.0 - frac) * root);
                int ringIndex = ascendingIndex + descendingIndex + 1;
                int phiIndex = (int)(quadrant * ringIndex);
                phiIndex = IntModulo(phiIndex, 4 * ringIndex);
                if (z > 0)
                {
                    return 2 * ringIndex * (ringIndex - 1) + phiIndex;
                }

                return 12 * n * n - 2 * ringIndex * (ringIndex + 1) + phiIndex;
            }
        }

        // -- [RCV-11] Map direction vector to HEALPix bin -------------------------------------- --
        // Normalizes a Cartesian direction vector and returns its HEALPix RING bin index.
        public int DirectionBin(double x, double y, double z)
        {
            double length = Math.Sqrt(x * x + y * y + z * z);
            if (!(length > 0))
            {
                throw new ArgumentException("Zero-length direction.");
            }

            return DirectionBin(z / length, Math.Atan2(y, x));
        }

        // -- [RCV-12] Compute HEALPix bin center angles ---------------------------------------- --
        // Computes the spherical coordinates (z = cos theta, phi) of a RING bin center.
        public void Center(int binIndex, out double z, out double phi)
        {
            if ((uint)binIndex >= (uint)DirectionBinCount)
            {
                throw new ArgumentOutOfRangeException(nameof(binIndex));
            }

            int n = Nside;
            long capBins = (long)n * (n - 1) * 2;
            long totalBins = DirectionBinCount;
            double fact2 = 4.0 / totalBins;
            if (binIndex < capBins)
            {
                int ringIndex = (1 + IntSqrt(1 + 2 * binIndex)) >> 1;
                int phiIndex = (binIndex + 1) - 2 * ringIndex * (ringIndex - 1);
                z = 1.0 - (ringIndex * ringIndex) * fact2;
                phi = (phiIndex - 0.5) * HalfPi / ringIndex;
            }
            else if (binIndex < (totalBins - capBins))
            {
                double fact1 = (n << 1) * fact2;
                int offset = (int)(binIndex - capBins);
                int ringIndex = offset / (4 * n) + n;
                int phiIndex = offset % (4 * n) + 1;
                double halfShift = ((ringIndex + n) & 1) != 0 ? 1 : 0.5;
                int doubleN = 2 * n;
                z = (doubleN - ringIndex) * fact1;
                phi = (phiIndex - halfShift) * Math.PI / doubleN;
            }
            else
            {
                int offset = (int)(totalBins - binIndex);
                int ringIndex = (1 + IntSqrt(2 * offset - 1)) >> 1;
                int phiIndex = 4 * ringIndex + 1 - (offset - 2 * ringIndex * (ringIndex - 1));
                z = -1.0 + (ringIndex * ringIndex) * fact2;
                phi = (phiIndex - 0.5) * HalfPi / ringIndex;
            }
        }

        // -- [RCV-13] Compute HEALPix bin center unit vector ----------------------------------- --
        // Converts the spherical center of a RING bin to a Cartesian unit vector.
        public void CenterVector(int binIndex, out double x, out double y, out double z)
        {
            Center(binIndex, out z, out double phi);
            double sinTheta = Math.Sqrt(Math.Max(0, 1 - z * z));
            x = sinTheta * Math.Cos(phi);
            y = sinTheta * Math.Sin(phi);
        }

        // -- [RCV-14] Wrap floating-point angle into modulus ----------------------------------- --
        // Computes a non-negative floating-point remainder in [0, divisor) for azimuth wrapping.
        private static double FloatModulo(double dividend, double divisor)
        {
            if (dividend >= 0)
            {
                return dividend < divisor ? dividend : dividend % divisor;
            }

            double remainder = dividend % divisor + divisor;
            return remainder == divisor ? 0.0 : remainder;
        }

        private static int IntModulo(int dividend, int divisor)
        {
            int remainder = dividend % divisor;
            return remainder >= 0 ? remainder : remainder + divisor;
        }

        private static int IntSqrt(int value)
        {
            return (int)Math.Sqrt(value + 0.5);
        }
    }
}

// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Numerics;

namespace PachyTusk.Synthesis
{
    public static class MinimumPhase
    {
        public const double FloorDb = -60;
        public const int DefaultFftLength = 32768;
        public const int DefaultKeep = 8192;

        // -- [SYN-24] Truncate minimum-phase impulse response ---------------------------------- --
        // Computes a minimum-phase filter from magnitude bins and truncates to keep samples.
        public static double[] FromMagnitude(double[] magnitude, int keep)
        {
            double[] response = FromMagnitude(magnitude);
            if (keep >= response.Length)
            {
                return response;
            }

            double[] truncated = new double[keep];
            Array.Copy(response, truncated, keep);
            return truncated;
        }

        // -- [SYN-25] Compute minimum-phase cepstrum filter ------------------------------------ --
        // Folds the real cepstrum of floored log-magnitude to build a causal minimum-phase IR.
        public static double[] FromMagnitude(double[] magnitude)
        {
            int half = magnitude.Length - 1;
            int length = 2 * half;
            double peak = 0;
            foreach (double value in magnitude)
            {
                peak = Math.Max(peak, value);
            }

            if (!(peak > 0))
            {
                return new double[length];
            }

            double floor = peak * Math.Pow(10, FloorDb / 20);
            Complex[] spectrum = new Complex[length];
            for (int k = 0; k <= half; k++)
            {
                double logMagnitude = Math.Log(Math.Max(magnitude[k], floor));
                spectrum[k] = new Complex(logMagnitude, 0);
                if (k > 0 && k < half)
                {
                    spectrum[length - k] = spectrum[k];
                }
            }

            Fft.Inverse(spectrum);
            spectrum[0] = new Complex(spectrum[0].Real, 0);
            for (int i = 1; i < half; i++)
            {
                spectrum[i] = new Complex(2 * spectrum[i].Real, 0);
            }

            spectrum[half] = new Complex(spectrum[half].Real, 0);
            for (int i = half + 1; i < length; i++)
            {
                spectrum[i] = Complex.Zero;
            }

            Fft.Forward(spectrum);
            for (int k = 0; k < length; k++)
            {
                spectrum[k] = Complex.Exp(spectrum[k]);
            }

            Fft.Inverse(spectrum);
            double[] response = new double[length];
            for (int i = 0; i < length; i++)
            {
                response[i] = spectrum[i].Real;
            }

            return response;
        }
    }
}

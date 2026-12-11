// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Concurrent;
using System.Numerics;

namespace PachyTusk.Synthesis
{
    public static class Fft
    {
        private static readonly ConcurrentDictionary<int, Complex[]> _twiddles =
            new ConcurrentDictionary<int, Complex[]>();

        public static void Forward(Complex[] values)
        {
            Transform(values, false);
        }

        // -- [SYN-13] Execute inverse FFT with 1/N scaling ------------------------------------- --
        // Computes the inverse radix-2 FFT in place and normalizes each sample by 1 / N.
        public static void Inverse(Complex[] values)
        {
            Transform(values, true);
            double scale = 1.0 / values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                values[i] *= scale;
            }
        }

        // -- [SYN-14] Execute radix-2 Cooley-Tukey FFT ----------------------------------------- --
        // Performs bit-reversal permutation and butterfly stages with cached twiddle factors.
        private static void Transform(Complex[] values, bool inverse)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            int count = values.Length;
            if (count == 0 || (count & (count - 1)) != 0)
            {
                throw new ArgumentException("FFT length must be a power of two.");
            }

            for (int i = 1, j = 0; i < count; i++)
            {
                int bit = count >> 1;
                for (; (j & bit) != 0; bit >>= 1)
                {
                    j ^= bit;
                }

                j ^= bit;
                if (i < j)
                {
                    Complex swap = values[i];
                    values[i] = values[j];
                    values[j] = swap;
                }
            }

            Complex[] twiddles = _twiddles.GetOrAdd(count, BuildTwiddles);
            for (int blockLength = 2; blockLength <= count; blockLength <<= 1)
            {
                int half = blockLength >> 1;
                int step = count / blockLength;
                for (int i = 0; i < count; i += blockLength)
                {
                    for (int k = 0; k < half; k++)
                    {
                        Complex twiddle = inverse ? Complex.Conjugate(twiddles[k * step]) : twiddles[k * step];
                        Complex product = values[i + k + half] * twiddle;
                        values[i + k + half] = values[i + k] - product;
                        values[i + k] += product;
                    }
                }
            }
        }

        // -- [SYN-15] Precompute FFT twiddle factor table -------------------------------------- --
        // Computes exp(-2 pi i k / count) directly with cos and sin for k = 0..count/2 - 1.
        private static Complex[] BuildTwiddles(int count)
        {
            Complex[] table = new Complex[Math.Max(1, count / 2)];
            for (int k = 0; k < table.Length; k++)
            {
                double angle = -2 * Math.PI * k / count;
                table[k] = new Complex(Math.Cos(angle), Math.Sin(angle));
            }

            return table;
        }
    }
}

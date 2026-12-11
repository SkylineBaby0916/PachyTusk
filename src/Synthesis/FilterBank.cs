// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using PachyTusk.Engine.Result;

namespace PachyTusk.Synthesis
{
    public sealed class FilterBank
    {
        public const double RampBands = 0.5;

        public readonly int FftLength;
        public readonly double[][] Power;

        // -- [SYN-16] Build octave filter bank ------------------------------------------------- --
        // Evaluates zero-phase raised-cosine squared-magnitude octave responses on an FFT grid.
        public FilterBank(int fftLength, double sampleRateHz)
        {
            if (fftLength < 16 || (fftLength & (fftLength - 1)) != 0)
            {
                throw new ArgumentException("FFT length must be a power of two.");
            }

            FftLength = fftLength;
            int half = fftLength / 2;
            Power = new double[Bands.Count][];
            for (int b = 0; b < Bands.Count; b++)
            {
                Power[b] = new double[half + 1];
                double lowEdge = Math.Log(Bands.ExactHz(b), Bands.BandRatio) - 0.5;
                double highEdge = lowEdge + 1;
                for (int k = 1; k <= half; k++)
                {
                    double frequencyHz = k * sampleRateHz / fftLength;
                    double logFrequency = Math.Log(frequencyHz, Bands.BandRatio);
                    double rise = b == 0 ? Rise(logFrequency, lowEdge - RampBands) : Rise(logFrequency, lowEdge);
                    double fall = b == Bands.Count - 1
                        ? Rise(logFrequency, highEdge + RampBands)
                        : Rise(logFrequency, highEdge);
                    Power[b][k] = rise * (1 - fall);
                }
            }
        }

        // -- [SYN-17] Synthesize magnitude from band gains ------------------------------------- --
        // Computes |H(f)| = sqrt(sum_b bandGain[b] * |H_b(f)|^2) for bins 0..N/2.
        public double[] MagnitudeFromBandEnergies(double[] bandGain)
        {
            int half = FftLength / 2;
            double[] magnitude = new double[half + 1];
            for (int k = 0; k <= half; k++)
            {
                double powerSum = 0;
                for (int b = 0; b < Bands.Count; b++)
                {
                    if (bandGain[b] > 0)
                    {
                        powerSum += bandGain[b] * Power[b][k];
                    }
                }

                magnitude[k] = Math.Sqrt(powerSum);
            }

            return magnitude;
        }

        // -- [SYN-18] Evaluate raised-cosine band ramp ----------------------------------------- --
        // Evaluates the squared-magnitude sin^2 transition ramp across a band crossover edge.
        private static double Rise(double logFrequency, double edge)
        {
            double normalized = (logFrequency - (edge - RampBands)) / (2 * RampBands);
            if (normalized <= 0)
            {
                return 0;
            }

            if (normalized >= 1)
            {
                return 1;
            }

            double sine = Math.Sin(0.5 * Math.PI * normalized);
            return sine * sine;
        }
    }
}

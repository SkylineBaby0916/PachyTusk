// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using PachyTusk.Engine.Receiver;
using PachyTusk.Engine.Result;

namespace PachyTusk.Synthesis
{
    public sealed class Renderer
    {
        public const int SampleRateHz = 48000;

        // -- [SYN-34] Render directional impulse responses ------------------------------------- --
        // Synthesizes minimum-phase deterministic paths, early pulses, and correlated late noise.
        public double[][] Render(
            ResultData data,
            Microphone microphone,
            OutputLayout layout,
            SourceDirectivity source)
        {
            double sampleRate = SampleRateHz;
            int channelCount = layout.Channels.Count;
            int keep = MinimumPhase.DefaultKeep;
            int outputLength = (int)Math.Ceiling(data.CutoffTimeS * sampleRate) + keep;
            double[][] output = new double[channelCount][];
            for (int c = 0; c < channelCount; c++)
            {
                output[c] = new double[outputLength];
            }

            double[] referenceEnergy = Enumerable.Range(0, Bands.Count).Select(data.ReferenceEnergy).ToArray();

            if (data.Deterministic.Count > 0)
            {
                FilterBank minimumPhaseBank = new FilterBank(MinimumPhase.DefaultFftLength, sampleRate);
                object[] channelLocks = Enumerable.Range(0, channelCount).Select(_ => new object()).ToArray();
                Parallel.For(0, data.Deterministic.Count * channelCount, job =>
                {
                    DeterministicPath path = data.Deterministic[job / channelCount];
                    int channelIndex = job % channelCount;
                    Channel channel = layout.Channels[channelIndex];
                    double[] bandGains = new double[Bands.Count];
                    bool hasEnergy = false;
                    for (int b = 0; b < Bands.Count; b++)
                    {
                        double micGain = microphone.Gain(
                            b,
                            channel.X,
                            channel.Y,
                            channel.Z,
                            path.ArrivalX,
                            path.ArrivalY,
                            path.ArrivalZ);
                        bandGains[b] = path.Energy[b]
                            / referenceEnergy[b]
                            * micGain
                            * source.Gain(b, path.DepartureX, path.DepartureY, path.DepartureZ);
                        hasEnergy |= bandGains[b] > 0;
                    }

                    if (!hasEnergy)
                    {
                        return;
                    }

                    double[] filter = MinimumPhase.FromMagnitude(
                        minimumPhaseBank.MagnitudeFromBandEnergies(bandGains),
                        keep);
                    int startSample = (int)Math.Round(path.TimeS * sampleRate);
                    lock (channelLocks[channelIndex])
                    {
                        double[] destination = output[channelIndex];
                        for (int i = 0; i < filter.Length && startSample + i < outputLength; i++)
                        {
                            if (startSample + i >= 0)
                            {
                                destination[startSample + i] += filter[i];
                            }
                        }
                    }
                });
            }

            bool hasLate = data.Late != null;
            bool hasEarly = data.EarlyArrivals.Count > 0;
            if (!hasLate && !hasEarly)
            {
                return output;
            }

            HealpixGrid arrivalGrid = new HealpixGrid(data.Settings.ArrivalNside);
            HealpixGrid departureGrid = new HealpixGrid(data.Settings.DepartureNside);
            int arrivalCount = arrivalGrid.DirectionBinCount;
            int departureCount = departureGrid.DirectionBinCount;
            int excitationLength = (int)Math.Ceiling(data.CutoffTimeS * sampleRate);
            int fftLength = 1;
            while (fftLength < excitationLength + 2 * keep)
            {
                fftLength <<= 1;
            }

            int pad = keep;
            FilterBank filterBank = new FilterBank(fftLength, sampleRate);

            double[][] arrivalCenters = new double[arrivalCount][];
            for (int a = 0; a < arrivalCount; a++)
            {
                arrivalGrid.CenterVector(a, out double x, out double y, out double z);
                arrivalCenters[a] = new[] { x, y, z };
            }

            Parallel.For(0, Bands.Count, band =>
            {
                double[][] excitation = new double[channelCount][];
                for (int c = 0; c < channelCount; c++)
                {
                    excitation[c] = new double[fftLength];
                }

                if (hasEarly)
                {
                    Random random = new Random(DeriveSeed(data.RandomSeed, 1000 + band));
                    foreach (Arrival arrival in data.EarlyArrivals)
                    {
                        if (arrival.Band != band)
                        {
                            continue;
                        }

                        double sign = random.NextDouble() < 0.5 ? -1 : 1;
                        double sourceWeighted = arrival.Energy
                            / referenceEnergy[band]
                            * source.Gain(band, arrival.DepartureX, arrival.DepartureY, arrival.DepartureZ);
                        int sampleIndex = (int)Math.Round(arrival.TimeS * sampleRate) + pad;
                        if (sampleIndex < 0 || sampleIndex >= fftLength)
                        {
                            continue;
                        }

                        for (int c = 0; c < channelCount; c++)
                        {
                            Channel channel = layout.Channels[c];
                            excitation[c][sampleIndex] += sign * Math.Sqrt(
                                sourceWeighted * microphone.Gain(
                                    band,
                                    channel.X,
                                    channel.Y,
                                    channel.Z,
                                    arrival.ArrivalX,
                                    arrival.ArrivalY,
                                    arrival.ArrivalZ));
                        }
                    }
                }

                if (hasLate)
                {
                    double[] departureGains = DepartureBinGains(source, departureGrid, band);
                    double[] envelope = new double[data.LateBinCount];
                    double[] noise = new double[excitationLength];
                    double[] channelWeights = new double[channelCount];
                    for (int a = 0; a < arrivalCount; a++)
                    {
                        bool anyEnergy = false;
                        for (int t = 0; t < data.LateBinCount; t++)
                        {
                            double weighted = 0;
                            for (int d = 0; d < departureCount; d++)
                            {
                                long lateIndex = (((long)t * arrivalCount + a) * departureCount + d)
                                    * Bands.Count + band;
                                weighted += data.Late[lateIndex] * departureGains[d];
                            }

                            envelope[t] = weighted / referenceEnergy[band];
                            anyEnergy |= weighted > 0;
                        }

                        if (!anyEnergy)
                        {
                            continue;
                        }

                        Random random = new Random(DeriveSeed(data.RandomSeed, (a + 1) * 64 + band));
                        Array.Clear(noise, 0, noise.Length);
                        for (int t = 0; t < data.LateBinCount; t++)
                        {
                            if (envelope[t] <= 0)
                            {
                                continue;
                            }

                            int startSample = (int)Math.Round(t * data.Settings.LateBinS * sampleRate);
                            int endSample = Math.Min(
                                excitationLength,
                                (int)Math.Round((t + 1) * data.Settings.LateBinS * sampleRate));
                            double amplitude = Math.Sqrt(envelope[t] / Math.Max(1, endSample - startSample));
                            for (int i = startSample; i < endSample; i++)
                            {
                                noise[i] = amplitude * NextGaussian(random);
                            }
                        }

                        for (int c = 0; c < channelCount; c++)
                        {
                            Channel channel = layout.Channels[c];
                            channelWeights[c] = Math.Sqrt(microphone.Gain(
                                band,
                                channel.X,
                                channel.Y,
                                channel.Z,
                                arrivalCenters[a][0],
                                arrivalCenters[a][1],
                                arrivalCenters[a][2]));
                        }

                        for (int c = 0; c < channelCount; c++)
                        {
                            double weight = channelWeights[c];
                            if (weight == 0)
                            {
                                continue;
                            }

                            double[] channelExcitation = excitation[c];
                            for (int i = 0; i < excitationLength; i++)
                            {
                                channelExcitation[i + pad] += weight * noise[i];
                            }
                        }
                    }
                }

                double[] response = new double[fftLength / 2 + 1];
                for (int k = 0; k <= fftLength / 2; k++)
                {
                    response[k] = Math.Sqrt(filterBank.Power[band][k]);
                }

                for (int c = 0; c < channelCount; c++)
                {
                    Complex[] spectrum = new Complex[fftLength];
                    double[] channelExcitation = excitation[c];
                    for (int i = 0; i < fftLength; i++)
                    {
                        spectrum[i] = channelExcitation[i];
                    }

                    Fft.Forward(spectrum);
                    for (int k = 0; k <= fftLength / 2; k++)
                    {
                        spectrum[k] *= response[k];
                        if (k > 0 && k < fftLength / 2)
                        {
                            spectrum[fftLength - k] *= response[k];
                        }
                    }

                    Fft.Inverse(spectrum);
                    lock (output[c])
                    {
                        double[] destination = output[c];
                        for (int i = 0; i < outputLength; i++)
                        {
                            destination[i] += spectrum[i + pad].Real;
                        }
                    }
                }
            });

            return output;
        }

        // -- [SYN-35] Average source gain over departure bins ---------------------------------- --
        // Averages linear source energy gain across 256 equal-area sub-bins per departure bin.
        public static double[] DepartureBinGains(SourceDirectivity source, HealpixGrid grid, int band)
        {
            HealpixGrid fineGrid = new HealpixGrid(grid.Nside * 16);
            double[] sums = new double[grid.DirectionBinCount];
            int[] counts = new int[grid.DirectionBinCount];
            for (int i = 0; i < fineGrid.DirectionBinCount; i++)
            {
                fineGrid.CenterVector(i, out double x, out double y, out double z);
                int bin = grid.DirectionBin(x, y, z);
                sums[bin] += source.Gain(band, x, y, z);
                counts[bin]++;
            }

            for (int p = 0; p < sums.Length; p++)
            {
                sums[p] /= counts[p];
            }

            return sums;
        }

        // -- [SYN-36] Derive SplitMix64 synthesis stream seed ---------------------------------- --
        // Mixes pair seed and stream index into a reproducible 31-bit non-negative RNG seed.
        private static int DeriveSeed(int pairSeed, int stream)
        {
            unchecked
            {
                ulong state = ((ulong)(uint)pairSeed << 32) | (uint)stream;
                state += 0x9E3779B97F4A7C15UL;
                state = (state ^ (state >> 30)) * 0xBF58476D1CE4E5B9UL;
                state = (state ^ (state >> 27)) * 0x94D049BB133111EBUL;
                state ^= state >> 31;
                return (int)(state >> 33);
            }
        }

        private static double NextGaussian(Random random)
        {
            double u1 = 1.0 - random.NextDouble();
            double u2 = random.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        }
    }
}

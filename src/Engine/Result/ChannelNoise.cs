// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Globalization;
using System.Linq;
using PachyTusk.Engine.Receiver;
using PachyTusk.Synthesis;

namespace PachyTusk.Engine.Result
{
    public sealed class ChannelNoise
    {
        public const double JndDb = 1.0;
        private static readonly CultureInfo _invariant = CultureInfo.InvariantCulture;

        public int Channels;
        public int Batches;
        public int Rays;
        public string[] Names;
        public double[,] EarlySeDb;
        public double[,] LateSeDb;
        public double[,] ClarityC80;
        public double[,] C80SeDb;
        public double[,] StrengthG;
        public double[,] StrengthGSeDb;

        // -- [RES-05] Compute per-channel jackknife SE ----------------------------------------- --
        // Evaluates exact channel C80/G and batch-rescaled jackknife SE per channel and octave.
        public static ChannelNoise Compute(
            ResultData data,
            BatchData batchData,
            Microphone microphone,
            OutputLayout layout,
            SourceDirectivity source)
        {
            int channelCount = layout.Channels.Count;
            int bandCount = Bands.Count;
            int batchCount = batchData.Batches;
            int rayCount = batchData.Rays;
            HealpixGrid noiseGrid = new HealpixGrid(batchData.Nside);
            int directionBinCount = noiseGrid.DirectionBinCount;
            HealpixGrid arrivalGrid = new HealpixGrid(data.Settings.ArrivalNside);
            HealpixGrid departureGrid = new HealpixGrid(data.Settings.DepartureNside);
            double[] referenceEnergy = Enumerable.Range(0, bandCount).Select(data.ReferenceEnergy).ToArray();
            ChannelNoise report = new ChannelNoise
            {
                Channels = channelCount,
                Batches = batchCount,
                Rays = rayCount,
                Names = layout.Channels.Select(c => c.Name).ToArray(),
                EarlySeDb = new double[channelCount, bandCount],
                LateSeDb = new double[channelCount, bandCount],
                ClarityC80 = new double[channelCount, bandCount],
                C80SeDb = new double[channelCount, bandCount],
                StrengthG = new double[channelCount, bandCount],
                StrengthGSeDb = new double[channelCount, bandCount],
            };

            double[][] noiseCenters = new double[directionBinCount][];
            for (int p = 0; p < directionBinCount; p++)
            {
                noiseGrid.CenterVector(p, out double x, out double y, out double z);
                noiseCenters[p] = new[] { x, y, z };
            }

            double[][] arrivalCenters = new double[arrivalGrid.DirectionBinCount][];
            for (int a = 0; a < arrivalCenters.Length; a++)
            {
                arrivalGrid.CenterVector(a, out double x, out double y, out double z);
                arrivalCenters[a] = new[] { x, y, z };
            }

            double[][] departureGainsByBand = Enumerable.Range(0, bandCount)
                .Select(b => Renderer.DepartureBinGains(source, departureGrid, b))
                .ToArray();

            for (int c = 0; c < channelCount; c++)
            {
                Channel channel = layout.Channels[c];
                for (int b = 0; b < bandCount; b++)
                {
                    double[] deterministic = new double[2];
                    foreach (DeterministicPath path in data.Deterministic)
                    {
                        double micGain = microphone.Gain(
                            b,
                            channel.X,
                            channel.Y,
                            channel.Z,
                            path.ArrivalX,
                            path.ArrivalY,
                            path.ArrivalZ);
                        deterministic[path.TimeS < batchData.SplitS ? 0 : 1] += path.Energy[b]
                            * micGain
                            * source.Gain(b, path.DepartureX, path.DepartureY, path.DepartureZ);
                    }

                    double[] tracedExact = new double[2];
                    foreach (Arrival arrival in data.EarlyArrivals)
                    {
                        if (arrival.Band == b)
                        {
                            tracedExact[arrival.TimeS < batchData.SplitS ? 0 : 1] += arrival.Energy
                                * microphone.Gain(
                                    b,
                                    channel.X,
                                    channel.Y,
                                    channel.Z,
                                    arrival.ArrivalX,
                                    arrival.ArrivalY,
                                    arrival.ArrivalZ)
                                * source.Gain(b, arrival.DepartureX, arrival.DepartureY, arrival.DepartureZ);
                        }
                    }

                    if (data.Late != null)
                    {
                        int arrivalCount = arrivalCenters.Length;
                        int departureCount = departureGrid.DirectionBinCount;
                        double[] departureGains = departureGainsByBand[b];
                        for (int t = 0; t < data.LateBinCount; t++)
                        {
                            int window = Math.Max(
                                t * data.Settings.LateBinS,
                                batchData.SplitS - 0.080 + data.Settings.EarlyWindowS) < batchData.SplitS ? 0 : 1;
                            for (int a = 0; a < arrivalCount; a++)
                            {
                                double weighted = 0;
                                for (int d = 0; d < departureCount; d++)
                                {
                                    long lateIndex = (((long)t * arrivalCount + a) * departureCount + d)
                                        * bandCount + b;
                                    weighted += data.Late[lateIndex] * departureGains[d];
                                }

                                if (weighted > 0)
                                {
                                    tracedExact[window] += weighted * microphone.Gain(
                                        b,
                                        channel.X,
                                        channel.Y,
                                        channel.Z,
                                        arrivalCenters[a][0],
                                        arrivalCenters[a][1],
                                        arrivalCenters[a][2]);
                                }
                            }
                        }
                    }

                    double[,] perBatch = new double[batchCount, 2];
                    for (int p = 0; p < directionBinCount; p++)
                    {
                        double gain = microphone.Gain(
                            b,
                            channel.X,
                            channel.Y,
                            channel.Z,
                            noiseCenters[p][0],
                            noiseCenters[p][1],
                            noiseCenters[p][2]);
                        if (gain == 0)
                        {
                            continue;
                        }

                        for (int i = 0; i < batchCount; i++)
                        {
                            for (int w = 0; w < 2; w++)
                            {
                                perBatch[i, w] += gain * batchData.Raw(i, b, p, w);
                            }
                        }
                    }

                    double[] total = new double[2];
                    for (int i = 0; i < batchCount; i++)
                    {
                        for (int w = 0; w < 2; w++)
                        {
                            total[w] += perBatch[i, w];
                        }
                    }

                    double[] Replicate(int omitBatch)
                    {
                        double[] values = new double[2];
                        for (int w = 0; w < 2; w++)
                        {
                            double full = total[w] / rayCount;
                            double leaveOneOut = (total[w] - perBatch[omitBatch, w])
                                / (rayCount - batchData.RaysPerBatch[omitBatch]);
                            values[w] = deterministic[w] + (full > 0 ? tracedExact[w] * leaveOneOut / full : 0);
                        }

                        return values;
                    }

                    double earlyFull = deterministic[0] + tracedExact[0];
                    double lateFull = deterministic[1] + tracedExact[1];
                    report.ClarityC80[c, b] = 10 * Math.Log10(earlyFull / lateFull);
                    report.StrengthG[c, b] = 10 * Math.Log10((earlyFull + lateFull) / referenceEnergy[b]);
                    double[] earlyValues = new double[batchCount];
                    double[] lateValues = new double[batchCount];
                    double[] c80Values = new double[batchCount];
                    double[] strengthValues = new double[batchCount];
                    for (int i = 0; i < batchCount; i++)
                    {
                        double[] values = Replicate(i);
                        earlyValues[i] = 10 * Math.Log10(values[0]);
                        lateValues[i] = 10 * Math.Log10(values[1]);
                        c80Values[i] = 10 * Math.Log10(values[0] / values[1]);
                        strengthValues[i] = 10 * Math.Log10((values[0] + values[1]) / referenceEnergy[b]);
                    }

                    report.EarlySeDb[c, b] = NoiseReport.Jackknife(earlyValues);
                    report.LateSeDb[c, b] = NoiseReport.Jackknife(lateValues);
                    report.C80SeDb[c, b] = NoiseReport.Jackknife(c80Values);
                    report.StrengthGSeDb[c, b] = NoiseReport.Jackknife(strengthValues);
                }
            }

            return report;
        }

        // -- [RES-06] Format channel stability summary line ------------------------------------ --
        // Formats worst channel-band SE across G, C80, early energy, and late energy.
        public string OneLine()
        {
            string WorstText(double[,] matrix)
            {
                (double value, int channelIndex, int bandIndex) = Worst(matrix);
                if (channelIndex < 0)
                {
                    return "n/a";
                }

                string bandText = Bands.CentersHz[bandIndex].ToString(_invariant);
                return $"{value.ToString("F2", _invariant)} dB @{Names[channelIndex]} {bandText}";
            }

            int flagged = 0;
            for (int c = 0; c < Channels; c++)
            {
                for (int b = 0; b < Bands.Count; b++)
                {
                    if (StrengthGSeDb[c, b] > JndDb / 2 || C80SeDb[c, b] > JndDb / 2)
                    {
                        flagged++;
                    }
                }
            }

            bool over = flagged > 0;
            string status = over
                ? $" - NOISY in {flagged} of {Channels * Bands.Count} channel-bands"
                : " - ok";
            return "channel stability (SE, worst channel x band; limit JND/2: C80/G 0.5 dB): "
                + $"G {WorstText(StrengthGSeDb)}, "
                + $"C80 {WorstText(C80SeDb)}, "
                + $"early energy {WorstText(EarlySeDb)}, "
                + $"late {WorstText(LateSeDb)}"
                + status;
        }

        // -- [RES-07] Serialize channel stability JSON ----------------------------------------- --
        // Emits per-channel, per-band G/C80 and SE matrices for WAV dirI metadata embedding.
        public string ToJson()
        {
            string FormatMatrix(double[,] matrix) => "["
                + string.Join(
                    ",",
                    Enumerable.Range(0, matrix.GetLength(0)).Select(c => "["
                        + string.Join(
                            ",",
                            Enumerable.Range(0, matrix.GetLength(1)).Select(b =>
                                double.IsNaN(matrix[c, b]) || double.IsInfinity(matrix[c, b])
                                    ? "null"
                                    : matrix[c, b].ToString("G5", _invariant)))
                        + "]"))
                + "]";
            string bandsText = string.Join(",", Bands.CentersHz.Select(x => x.ToString(_invariant)));
            string note = ",\"note\":\"[channel][band]; statistical (ray count) uncertainty only; "
                + "the batch fluctuation is estimated on the 192-pixel grid without source directivity "
                + "(exact for an omni source). Not included: the random fluctuation of a single synthesis "
                + "of the ray-traced part (random-sign pulses and noise), standard deviation "
                + "about 1.7 dB at 63 Hz, 1.4 dB at 125 Hz, 0.8 dB at 250 Hz, 0.6 dB at 500 Hz, "
                + "0.3 dB at 1 kHz and at most 0.3 dB above, for that part alone\"}";
            return "{"
                + $"\"method\":\"delete-one-batch jackknife, {Batches} batches, {Rays} rays\","
                + $"\"bands_hz\":[{bandsText}],"
                + "\"limit\":\"SE of G or C80 > 0.5 dB (JND/2)\""
                + ",\"g_db\":" + FormatMatrix(StrengthG) + ",\"g_se_db\":" + FormatMatrix(StrengthGSeDb)
                + ",\"c80_db\":" + FormatMatrix(ClarityC80) + ",\"c80_se_db\":" + FormatMatrix(C80SeDb)
                + ",\"early_energy_se_db\":" + FormatMatrix(EarlySeDb)
                + ",\"late_energy_se_db\":" + FormatMatrix(LateSeDb)
                + note;
        }

        // -- [RES-08] Find maximum finite channel-band value ----------------------------------- --
        // Scans a [channel, band] matrix and returns the largest non-NaN value with its indices.
        private static (double Value, int ChannelIndex, int BandIndex) Worst(double[,] matrix)
        {
            double value = double.NaN;
            int channelIndex = -1;
            int bandIndex = -1;
            for (int c = 0; c < matrix.GetLength(0); c++)
            {
                for (int b = 0; b < matrix.GetLength(1); b++)
                {
                    if (!double.IsNaN(matrix[c, b]) && (double.IsNaN(value) || matrix[c, b] > value))
                    {
                        value = matrix[c, b];
                        channelIndex = c;
                        bandIndex = b;
                    }
                }
            }

            return (value, channelIndex, bandIndex);
        }
    }
}

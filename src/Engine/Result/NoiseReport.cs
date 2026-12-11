// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PachyTusk.Engine.Receiver;

namespace PachyTusk.Engine.Result
{
    public sealed class NoiseReport
    {
        public const double JndReverbPercent = 5;
        public const double JndC80Db = 1;
        public const double JndLevelDb = 1;
        private static readonly CultureInfo _invariant = CultureInfo.InvariantCulture;

        public int Batches;
        public int Rays;
        public int[] BatchRays;
        public double[] Edt = new double[Bands.Count];
        public double[] EdtSePercent = new double[Bands.Count];
        public double[] ReverbT30 = new double[Bands.Count];
        public double[] T30SePercent = new double[Bands.Count];
        public double[] ClarityC80 = new double[Bands.Count];
        public double[] C80SeDb = new double[Bands.Count];
        public double[] LevelSeDb = new double[Bands.Count];
        public double[] DirectionalEarlyMedianDb = new double[Bands.Count];
        public double[] DirectionalEarlyP90Db = new double[Bands.Count];
        public double[] DirectionalLateMedianDb = new double[Bands.Count];
        public double[] DirectionalLateP90Db = new double[Bands.Count];
        public int DirectionBinCount;
        public double[] Level = new double[Bands.Count];
        public double[] StrengthG = new double[Bands.Count];
        public double[,] BinLateDb;
        public double[,] BinLateSeDb;
        public double BatchSumRelativeError;

        // -- [RES-09] Compute jackknife noise report ------------------------------------------- --
        // Computes per-band ISO 3382 metrics and directional bin standard errors across batches.
        public static NoiseReport Compute(
            DirectionalReceiver receiver,
            IList<DeterministicPath> deterministic,
            int primaryRays,
            double[] sourcePowerW = null)
        {
            double[] referenceEnergy = sourcePowerW?.Select(w => w / (4 * Math.PI * 100.0)).ToArray();
            int batchCount = receiver.NoiseBatches;
            int timeBinCount = receiver.LateBinCount;
            int directionBinCount = receiver.NoiseGrid.DirectionBinCount;
            double binDurationS = receiver.Settings.LateBinS;
            double directTimeS = receiver.DirectTimeS;
            int[] raysPerBatch = new int[batchCount];
            for (int k = 0; k < primaryRays; k++)
            {
                raysPerBatch[receiver.BatchOf(k)]++;
            }

            int[] usedBatches = Enumerable.Range(0, batchCount).ToArray();
            NoiseReport report = new NoiseReport
            {
                Batches = usedBatches.Length,
                Rays = primaryRays,
                BatchRays = usedBatches.Select(b => raysPerBatch[b]).ToArray(),
                DirectionBinCount = directionBinCount,
                BinLateDb = new double[Bands.Count, directionBinCount],
                BinLateSeDb = new double[Bands.Count, directionBinCount],
            };

            List<Arrival> early = receiver.EarlyArrivals();
            for (int band = 0; band < Bands.Count; band++)
            {
                double kept = early.Where(a => a.Band == band).Sum(a => (double)a.Energy);
                for (int timeBin = 0; timeBin < timeBinCount; timeBin++)
                {
                    for (int a = 0; a < receiver.ArrivalGrid.DirectionBinCount; a++)
                    {
                        for (int d = 0; d < receiver.DepartureGrid.DirectionBinCount; d++)
                        {
                            kept += receiver.Late(timeBin, a, d, band);
                        }
                    }
                }

                double sum = 0;
                for (int b = 0; b < batchCount; b++)
                {
                    for (int timeBin = 0; timeBin < timeBinCount; timeBin++)
                    {
                        sum += receiver.BatchOmniRaw(b, band, timeBin);
                    }
                }

                double directionalSum = 0;
                for (int b = 0; b < batchCount; b++)
                {
                    for (int bin = 0; bin < directionBinCount; bin++)
                    {
                        directionalSum += receiver.BatchDirectionalRaw(b, band, bin, 0)
                            + receiver.BatchDirectionalRaw(b, band, bin, 1);
                    }
                }

                if (sum > 0)
                {
                    report.BatchSumRelativeError = Math.Max(
                        report.BatchSumRelativeError,
                        Math.Abs(directionalSum / sum - 1));
                }

                sum /= primaryRays;
                if (kept > 0)
                {
                    report.BatchSumRelativeError = Math.Max(
                        report.BatchSumRelativeError,
                        Math.Abs(sum / kept - 1));
                }
            }

            double[,] deterministicBins = new double[Bands.Count, timeBinCount];
            double[,,] deterministicDirectional = new double[Bands.Count, directionBinCount, 2];
            foreach (DeterministicPath path in deterministic)
            {
                int timeBin = Math.Min(timeBinCount - 1, (int)(path.TimeS / binDurationS));
                if (timeBin < 0)
                {
                    continue;
                }

                int directionBin = receiver.NoiseGrid.DirectionBin(path.ArrivalX, path.ArrivalY, path.ArrivalZ);
                int window = path.TimeS < directTimeS + 0.080 ? 0 : 1;
                for (int b = 0; b < Bands.Count; b++)
                {
                    deterministicBins[b, timeBin] += path.Energy[b];
                    deterministicDirectional[b, directionBin, window] += path.Energy[b];
                }
            }

            for (int band = 0; band < Bands.Count; band++)
            {
                double[] Curve(int omitBatch)
                {
                    double scale = 1.0 / (primaryRays - (omitBatch < 0 ? 0 : raysPerBatch[omitBatch]));
                    double[] energy = new double[timeBinCount];
                    for (int timeBin = 0; timeBin < timeBinCount; timeBin++)
                    {
                        double sum = 0;
                        for (int b = 0; b < batchCount; b++)
                        {
                            if (b != omitBatch)
                            {
                                sum += receiver.BatchOmniRaw(b, band, timeBin);
                            }
                        }

                        energy[timeBin] = deterministicBins[band, timeBin] + sum * scale;
                    }

                    return energy;
                }

                double[] Windows(int omitBatch, out double[,] perBin)
                {
                    double scale = 1.0 / (primaryRays - (omitBatch < 0 ? 0 : raysPerBatch[omitBatch]));
                    perBin = new double[directionBinCount, 2];
                    double[] totals = new double[2];
                    for (int bin = 0; bin < directionBinCount; bin++)
                    {
                        for (int w = 0; w < 2; w++)
                        {
                            double sum = 0;
                            for (int b = 0; b < batchCount; b++)
                            {
                                if (b != omitBatch)
                                {
                                    sum += receiver.BatchDirectionalRaw(b, band, bin, w);
                                }
                            }

                            perBin[bin, w] = deterministicDirectional[band, bin, w] + sum * scale;
                            totals[w] += perBin[bin, w];
                        }
                    }

                    return totals;
                }

                double[] fullCurve = Curve(-1);
                double[] fullWindows = Windows(-1, out double[,] fullPerBin);
                report.Edt[band] = DecayTime(fullCurve, binDurationS, directTimeS, 0, -10);
                report.ReverbT30[band] = DecayTime(fullCurve, binDurationS, directTimeS, -5, -35);
                report.ClarityC80[band] = 10 * Math.Log10(fullWindows[0] / fullWindows[1]);
                report.Level[band] = 10 * Math.Log10(fullWindows[0] + fullWindows[1]);
                for (int p = 0; p < directionBinCount; p++)
                {
                    report.BinLateDb[band, p] = fullPerBin[p, 1] > 0
                        ? 10 * Math.Log10(fullPerBin[p, 1])
                        : double.NaN;
                }

                report.StrengthG[band] = referenceEnergy != null && referenceEnergy[band] > 0
                    ? 10 * Math.Log10((fullWindows[0] + fullWindows[1]) / referenceEnergy[band])
                    : double.NaN;

                int replicateCount = usedBatches.Length;
                double[] edt = new double[replicateCount];
                double[] t30 = new double[replicateCount];
                double[] c80 = new double[replicateCount];
                double[] level = new double[replicateCount];
                double[,,] binDb = new double[replicateCount, directionBinCount, 2];
                for (int i = 0; i < replicateCount; i++)
                {
                    double[] energy = Curve(usedBatches[i]);
                    double[] windows = Windows(usedBatches[i], out double[,] binEnergy);
                    edt[i] = DecayTime(energy, binDurationS, directTimeS, 0, -10);
                    t30[i] = DecayTime(energy, binDurationS, directTimeS, -5, -35);
                    c80[i] = 10 * Math.Log10(windows[0] / windows[1]);
                    level[i] = 10 * Math.Log10(windows[0] + windows[1]);
                    for (int p = 0; p < directionBinCount; p++)
                    {
                        for (int w = 0; w < 2; w++)
                        {
                            binDb[i, p, w] = binEnergy[p, w] > 0
                                ? 10 * Math.Log10(binEnergy[p, w])
                                : double.NaN;
                        }
                    }
                }

                report.EdtSePercent[band] = 100 * Jackknife(edt) / report.Edt[band];
                report.T30SePercent[band] = 100 * Jackknife(t30) / report.ReverbT30[band];
                report.C80SeDb[band] = Jackknife(c80);
                report.LevelSeDb[band] = Jackknife(level);

                for (int w = 0; w < 2; w++)
                {
                    List<double> standardErrors = new List<double>();
                    for (int p = 0; p < directionBinCount; p++)
                    {
                        double[] values = new double[replicateCount];
                        for (int i = 0; i < replicateCount; i++)
                        {
                            values[i] = binDb[i, p, w];
                        }

                        double se = Jackknife(values);
                        if (!double.IsNaN(se))
                        {
                            standardErrors.Add(se);
                        }

                        if (w == 1)
                        {
                            report.BinLateSeDb[band, p] = se;
                        }
                    }

                    standardErrors.Sort();
                    double median = standardErrors.Count > 0 ? standardErrors[standardErrors.Count / 2] : double.NaN;
                    int p90Index = Math.Min(
                        standardErrors.Count - 1,
                        (int)Math.Ceiling(0.9 * standardErrors.Count) - 1);
                    double percentile90 = standardErrors.Count > 0 ? standardErrors[p90Index] : double.NaN;
                    if (w == 0)
                    {
                        report.DirectionalEarlyMedianDb[band] = median;
                        report.DirectionalEarlyP90Db[band] = percentile90;
                    }
                    else
                    {
                        report.DirectionalLateMedianDb[band] = median;
                        report.DirectionalLateP90Db[band] = percentile90;
                    }
                }
            }

            return report;
        }

        // -- [RES-10] Compute delete-one jackknife SE ------------------------------------------ --
        // Evaluates Efron-Tibshirani delete-one jackknife SE across batch replicates.
        public static double Jackknife(double[] replicates)
        {
            if (replicates.Any(x => double.IsNaN(x) || double.IsInfinity(x)))
            {
                return double.NaN;
            }

            int count = replicates.Length;
            double mean = replicates.Average();
            return Math.Sqrt((count - 1.0) / count * replicates.Sum(x => (x - mean) * (x - mean)));
        }

        // -- [RES-11] Fit Schroeder decay time ------------------------------------------------- --
        // Integrates binned energy backward from end and fits a least-squares slope over [hi, lo].
        public static double DecayTime(
            double[] energy,
            double binDurationS,
            double directTimeS,
            double highDb,
            double lowDb)
        {
            int start = Math.Max(0, (int)(directTimeS / binDurationS));
            int count = energy.Length - start;
            if (count < 3)
            {
                return double.NaN;
            }

            double[] schroeder = new double[count];
            double accumulated = 0;
            for (int i = energy.Length - 1; i >= start; i--)
            {
                accumulated += energy[i];
                schroeder[i - start] = accumulated;
            }

            if (accumulated <= 0)
            {
                return double.NaN;
            }

            double sumX = 0;
            double sumY = 0;
            double sumXX = 0;
            double sumXY = 0;
            int samples = 0;
            bool reached = false;
            for (int i = 0; i < count; i++)
            {
                if (schroeder[i] <= 0)
                {
                    break;
                }

                double db = 10 * Math.Log10(schroeder[i] / accumulated);
                if (db < lowDb)
                {
                    reached = true;
                    break;
                }

                if (db > highDb)
                {
                    continue;
                }

                double timeS = (i + start) * binDurationS;
                sumX += timeS;
                sumY += db;
                sumXX += timeS * timeS;
                sumXY += timeS * db;
                samples++;
            }

            if (!reached || samples < 2)
            {
                return double.NaN;
            }

            double slope = (samples * sumXY - sumX * sumY) / (samples * sumXX - sumX * sumX);
            return slope < 0 ? -60 / slope : double.NaN;
        }

        // -- [RES-12] Check whether band exceeds JND/2 limit ----------------------------------- --
        // Returns true if any defined ISO 3382 metric standard error exceeds half its JND.
        public bool Noisy(int band)
        {
            bool Over(double se, double limit) => !double.IsNaN(se) && se > limit;
            return Over(EdtSePercent[band], JndReverbPercent / 2)
                || Over(T30SePercent[band], JndReverbPercent / 2)
                || Over(C80SeDb[band], JndC80Db / 2)
                || Over(LevelSeDb[band], JndLevelDb / 2);
        }

        // -- [RES-13] Format omni stability summary line --------------------------------------- --
        // Formats worst-band SE across EDT, T30, C80, and G with JND/2 threshold flagging.
        public string OneLine()
        {
            string WorstText(double[] values, string unit, string format)
            {
                int bestBand = -1;
                double worst = double.NaN;
                for (int b = 0; b < values.Length; b++)
                {
                    if (!double.IsNaN(values[b]) && (double.IsNaN(worst) || values[b] > worst))
                    {
                        worst = values[b];
                        bestBand = b;
                    }
                }

                return bestBand < 0
                    ? "n/a"
                    : worst.ToString(format, _invariant) + unit + " @" + Bands.CentersHz[bestBand].ToString(_invariant);
            }

            List<string> flagged = Enumerable.Range(0, Bands.Count)
                .Where(Noisy)
                .Select(b => Bands.CentersHz[b].ToString(_invariant))
                .ToList();
            string status = flagged.Count == 0
                ? " - ok"
                : " - NOISY in " + string.Join(", ", flagged) + " Hz";
            return "omni stability (SE, worst band; limit JND/2: EDT/T30 2.5 %, C80/G 0.5 dB): "
                + $"EDT {WorstText(EdtSePercent, " %", "F1")}, "
                + $"T30 {WorstText(T30SePercent, " %", "F1")}, "
                + $"C80 {WorstText(C80SeDb, " dB", "F2")}, "
                + $"G {WorstText(LevelSeDb, " dB", "F2")}"
                + status;
        }

        // -- [RES-14] Serialize noise report to JSON ------------------------------------------- --
        // Emits the JSON noise_report object written into TUSK01 result file attributes.
        public string ToJson()
        {
            string FormatArray(double[] values) => "["
                + string.Join(
                    ",",
                    values.Select(x => double.IsNaN(x) || double.IsInfinity(x) ? "null" : x.ToString("G6", _invariant)))
                + "]";
            string note = ",\"note\":\"omni source and omni 1 m receiver; "
                + "SE = statistical (ray count) only, not model accuracy; "
                + "metrics from 5 ms energy bins\"";
            return "{" + string.Format(
                _invariant,
                "\"method\":\"delete-one-batch jackknife\",\"batches\":{0},\"rays\":{1},\"direction_pixels\":{2}",
                Batches,
                Rays,
                DirectionBinCount)
                + ",\"edt_s\":" + FormatArray(Edt) + ",\"edt_se_percent\":" + FormatArray(EdtSePercent)
                + ",\"t30_s\":" + FormatArray(ReverbT30) + ",\"t30_se_percent\":" + FormatArray(T30SePercent)
                + ",\"c80_db\":" + FormatArray(ClarityC80) + ",\"c80_se_db\":" + FormatArray(C80SeDb)
                + ",\"g_db\":" + FormatArray(StrengthG) + ",\"g_se_db\":" + FormatArray(LevelSeDb)
                + note
                + ",\"dir_early_se_db_median\":" + FormatArray(DirectionalEarlyMedianDb)
                + ",\"dir_early_se_db_p90\":" + FormatArray(DirectionalEarlyP90Db)
                + ",\"dir_late_se_db_median\":" + FormatArray(DirectionalLateMedianDb)
                + ",\"dir_late_se_db_p90\":" + FormatArray(DirectionalLateP90Db) + "}";
        }
    }
}

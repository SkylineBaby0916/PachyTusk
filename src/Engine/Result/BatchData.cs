// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using PachyTusk.Engine.Receiver;

namespace PachyTusk.Engine.Result
{
    public sealed class BatchData
    {
        public const string Key = ",\"noise_batches\":";

        public int Batches;
        public int Rays;
        public int Nside;
        public int[] RaysPerBatch;
        public double SplitS;
        public float[] Energy;

        // -- [RES-02] Extract per-batch directional energies ----------------------------------- --
        // Copies raw per-batch directional window energies from a finished receiver into BatchData.
        public static BatchData From(DirectionalReceiver receiver, int primaryRays)
        {
            int batchCount = receiver.NoiseBatches;
            int directionBinCount = receiver.NoiseGrid.DirectionBinCount;
            int[] counts = new int[batchCount];
            for (int k = 0; k < primaryRays; k++)
            {
                counts[receiver.BatchOf(k)]++;
            }

            int[] usedBatches = Enumerable.Range(0, batchCount).ToArray();
            float[] energy = new float[usedBatches.Length * Bands.Count * directionBinCount * 2];
            for (int i = 0; i < usedBatches.Length; i++)
            {
                for (int band = 0; band < Bands.Count; band++)
                {
                    for (int bin = 0; bin < directionBinCount; bin++)
                    {
                        for (int window = 0; window < 2; window++)
                        {
                            energy[((i * Bands.Count + band) * directionBinCount + bin) * 2 + window] =
                                (float)receiver.BatchDirectionalRaw(usedBatches[i], band, bin, window);
                        }
                    }
                }
            }

            return new BatchData
            {
                Batches = usedBatches.Length,
                Rays = primaryRays,
                Nside = receiver.Settings.NoiseNside,
                RaysPerBatch = usedBatches.Select(b => counts[b]).ToArray(),
                SplitS = receiver.DirectTimeS + 0.080,
                Energy = energy,
            };
        }

        public static string Strip(string attributesJson)
        {
            int index = attributesJson.IndexOf(Key, StringComparison.Ordinal);
            return index < 0 ? attributesJson : attributesJson.Substring(0, index) + "}";
        }

        // -- [RES-03] Deserialize BatchData from JSON ------------------------------------------ --
        // Parses the trailing noise_batches JSON object and decodes its base64 float32 payload.
        public static BatchData FromAttributes(string attributesJson)
        {
            int index = attributesJson.IndexOf(Key, StringComparison.Ordinal);
            string payload = index < 0
                ? "null"
                : attributesJson.Substring(index + Key.Length, attributesJson.Length - 1 - (index + Key.Length));
            if (payload.Trim() == "null")
            {
                throw new InvalidDataException("no noise batches in the record");
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            Dictionary<string, object> fields = (Dictionary<string, object>)serializer.DeserializeObject(payload);
            byte[] bytes = Convert.FromBase64String((string)fields["energy_f32_b64"]);
            float[] energy = new float[bytes.Length / 4];
            Buffer.BlockCopy(bytes, 0, energy, 0, bytes.Length);
            int ReadInt(string key) => Convert.ToInt32(fields[key], CultureInfo.InvariantCulture);
            return new BatchData
            {
                Batches = ReadInt("batches"),
                Rays = ReadInt("rays"),
                Nside = ReadInt("nside"),
                SplitS = Convert.ToDouble(fields["split_s"], CultureInfo.InvariantCulture),
                RaysPerBatch = ((object[])fields["rays_per_batch"])
                    .Select(x => Convert.ToInt32(x, CultureInfo.InvariantCulture))
                    .ToArray(),
                Energy = energy,
            };
        }

        public float Raw(int batch, int band, int directionBin, int window)
        {
            return Energy[((batch * Bands.Count + band) * (12 * Nside * Nside) + directionBin) * 2 + window];
        }

        // -- [RES-04] Serialize BatchData to JSON ---------------------------------------------- --
        // Encodes batch metadata and float32 energies as base64 for TUSK01 file attributes.
        public string ToJson()
        {
            byte[] bytes = new byte[Energy.Length * 4];
            Buffer.BlockCopy(Energy, 0, bytes, 0, bytes.Length);
            string format = "\"batches\":{0},\"rays\":{1},\"nside\":{2},\"split_s\":{3},"
                + "\"rays_per_batch\":[{4}],"
                + "\"layout\":\"[batch][band][pixel][window] float32 little-endian, raw energy "
                + "(divide by the ray count)\","
                + "\"energy_f32_b64\":\"";
            return "{" + string.Format(
                CultureInfo.InvariantCulture,
                format,
                Batches,
                Rays,
                Nside,
                SplitS.ToString("R", CultureInfo.InvariantCulture),
                string.Join(",", RaysPerBatch)) + Convert.ToBase64String(bytes) + "\"}";
        }
    }
}

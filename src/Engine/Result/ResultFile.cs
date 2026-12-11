// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System.IO;
using System.Text;
using PachyTusk.Engine.Receiver;

namespace PachyTusk.Engine.Result
{
    public static class ResultFile
    {
        public const int Version = 1;
        private const string Magic = "TUSK01";
        private const string UnrecognizedFile = "Simulation result: unrecognized file.";

        // -- [RES-17] Write binary TUSK01 result file ------------------------------------------ --
        // Serializes JSON attributes, deterministic paths, early arrivals, and late grid to disk.
        public static void Write(string path, ResultData data, string attributesJson)
        {
            using (BinaryWriter writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(Encoding.ASCII.GetBytes(Magic));
                byte[] jsonBytes = Encoding.UTF8.GetBytes(attributesJson ?? "{}");
                writer.Write(jsonBytes.Length);
                writer.Write(jsonBytes);
                for (int band = 0; band < Bands.Count; band++)
                {
                    writer.Write(data.SourcePowerW[band]);
                }

                writer.Write(data.CutoffTimeS);
                writer.Write(data.Settings.EarlyWindowS);
                writer.Write(data.Settings.LateBinS);
                writer.Write(data.Settings.ArrivalNside);
                writer.Write(data.Settings.DepartureNside);
                writer.Write(data.LateBinCount);
                writer.Write(data.RandomSeed);

                writer.Write(data.Deterministic.Count);
                foreach (DeterministicPath item in data.Deterministic)
                {
                    writer.Write(item.TimeS);
                    writer.Write(item.Order);
                    for (int band = 0; band < Bands.Count; band++)
                    {
                        writer.Write(item.Energy[band]);
                    }

                    writer.Write(item.ArrivalX);
                    writer.Write(item.ArrivalY);
                    writer.Write(item.ArrivalZ);
                    writer.Write(item.DepartureX);
                    writer.Write(item.DepartureY);
                    writer.Write(item.DepartureZ);
                }

                writer.Write(data.EarlyArrivals.Count);
                foreach (Arrival arrival in data.EarlyArrivals)
                {
                    writer.Write(arrival.TimeS);
                    writer.Write(arrival.Band);
                    writer.Write(arrival.Energy);
                    writer.Write(arrival.ArrivalX);
                    writer.Write(arrival.ArrivalY);
                    writer.Write(arrival.ArrivalZ);
                    writer.Write(arrival.DepartureX);
                    writer.Write(arrival.DepartureY);
                    writer.Write(arrival.DepartureZ);
                }

                long lateLength = data.Late?.LongLength ?? 0;
                writer.Write(lateLength);
                for (long i = 0; i < lateLength; i++)
                {
                    writer.Write((float)data.Late[i]);
                }
            }
        }

        // -- [RES-18] Read JSON attributes from TUSK01 file ------------------------------------ --
        // Validates the TUSK01 header and reads only the embedded UTF-8 JSON attributes block.
        public static string ReadAttributes(string path)
        {
            using (BinaryReader reader = new BinaryReader(File.OpenRead(path)))
            {
                CheckHeader(reader);
                return Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
            }
        }

        // -- [RES-19] Read full binary TUSK01 result file -------------------------------------- --
        // Deserializes JSON attributes and all deterministic, early, and late arrival payloads.
        public static ResultData Read(string path, out string attributesJson)
        {
            using (BinaryReader reader = new BinaryReader(File.OpenRead(path)))
            {
                CheckHeader(reader);
                attributesJson = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
                ResultData data = new ResultData();
                for (int band = 0; band < Bands.Count; band++)
                {
                    data.SourcePowerW[band] = reader.ReadDouble();
                }

                data.CutoffTimeS = reader.ReadDouble();
                data.Settings = new DirectionalSettings
                {
                    EarlyWindowS = reader.ReadDouble(),
                    LateBinS = reader.ReadDouble(),
                    ArrivalNside = reader.ReadInt32(),
                    DepartureNside = reader.ReadInt32(),
                };
                data.LateBinCount = reader.ReadInt32();
                data.RandomSeed = reader.ReadInt32();

                int deterministicCount = reader.ReadInt32();
                for (int i = 0; i < deterministicCount; i++)
                {
                    DeterministicPath item = new DeterministicPath
                    {
                        TimeS = reader.ReadDouble(),
                        Order = reader.ReadInt32(),
                    };
                    for (int band = 0; band < Bands.Count; band++)
                    {
                        item.Energy[band] = reader.ReadDouble();
                    }

                    item.ArrivalX = reader.ReadDouble();
                    item.ArrivalY = reader.ReadDouble();
                    item.ArrivalZ = reader.ReadDouble();
                    item.DepartureX = reader.ReadDouble();
                    item.DepartureY = reader.ReadDouble();
                    item.DepartureZ = reader.ReadDouble();
                    data.Deterministic.Add(item);
                }

                int earlyCount = reader.ReadInt32();
                for (int i = 0; i < earlyCount; i++)
                {
                    data.EarlyArrivals.Add(new Arrival
                    {
                        TimeS = reader.ReadSingle(),
                        Band = reader.ReadByte(),
                        Energy = reader.ReadSingle(),
                        ArrivalX = reader.ReadSingle(),
                        ArrivalY = reader.ReadSingle(),
                        ArrivalZ = reader.ReadSingle(),
                        DepartureX = reader.ReadSingle(),
                        DepartureY = reader.ReadSingle(),
                        DepartureZ = reader.ReadSingle(),
                    });
                }

                long lateLength = reader.ReadInt64();
                if (lateLength > 0)
                {
                    data.Late = new double[lateLength];
                    for (long i = 0; i < lateLength; i++)
                    {
                        data.Late[i] = reader.ReadSingle();
                    }
                }

                return data;
            }
        }

        // -- [RES-20] Validate TUSK01 binary file magic ---------------------------------------- --
        // Checks file length and the 6-byte ASCII TUSK01 magic prefix before reading payload.
        private static void CheckHeader(BinaryReader reader)
        {
            if (reader.BaseStream.Length < 10
                || Encoding.ASCII.GetString(reader.ReadBytes(Magic.Length)) != Magic)
            {
                throw new InvalidDataException(UnrecognizedFile);
            }
        }
    }
}

// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.IO;
using System.Text;

namespace PachyTusk.Synthesis
{
    public static class WavFile
    {
        public const string MetadataChunkId = "dirI";
        private static readonly Guid _ieeeFloat = new Guid("00000003-0000-0010-8000-00aa00389b71");

        // -- [SYN-44] Write 32-bit float extensible WAV file ----------------------------------- --
        // Writes WAVEFORMATEXTENSIBLE float32 audio with fact chunk and optional dirI JSON chunk.
        public static void Write(string path, double[][] channels, int sampleRateHz, string metadataJson = null)
        {
            int channelCount = channels.Length;
            int sampleCount = channels[0].Length;
            foreach (double[] channel in channels)
            {
                if (channel.Length != sampleCount)
                {
                    throw new ArgumentException("All channels must have the same length.");
                }
            }

            byte[] metadataBytes = metadataJson == null ? null : Encoding.UTF8.GetBytes(metadataJson);
            using (BinaryWriter writer = new BinaryWriter(File.Create(path)))
            {
                long dataBytes = (long)sampleCount * channelCount * 4;
                if (dataBytes > uint.MaxValue - 1000)
                {
                    throw new InvalidOperationException("WAV larger than 4 GB.");
                }

                int metadataChunkBytes = metadataBytes == null
                    ? 0
                    : 8 + metadataBytes.Length + (metadataBytes.Length & 1);
                long riffSize = 4 + (8 + 40) + (8 + 4) + metadataChunkBytes + (8 + dataBytes);
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write((uint)riffSize);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(40);
                writer.Write((ushort)0xFFFE);
                writer.Write((ushort)channelCount);
                writer.Write(sampleRateHz);
                writer.Write(sampleRateHz * channelCount * 4);
                writer.Write((ushort)(channelCount * 4));
                writer.Write((ushort)32);
                writer.Write((ushort)22);
                writer.Write((ushort)32);
                writer.Write(0u);
                writer.Write(_ieeeFloat.ToByteArray());
                writer.Write(Encoding.ASCII.GetBytes("fact"));
                writer.Write(4);
                writer.Write((uint)sampleCount);
                if (metadataBytes != null)
                {
                    writer.Write(Encoding.ASCII.GetBytes(MetadataChunkId));
                    writer.Write(metadataBytes.Length);
                    writer.Write(metadataBytes);
                    if ((metadataBytes.Length & 1) == 1)
                    {
                        writer.Write((byte)0);
                    }
                }

                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write((uint)dataBytes);
                for (int i = 0; i < sampleCount; i++)
                {
                    for (int c = 0; c < channelCount; c++)
                    {
                        writer.Write((float)channels[c][i]);
                    }
                }
            }
        }
    }
}

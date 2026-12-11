// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PachyTusk.Engine.Result;
using PachyTusk.Synthesis;

namespace PachyTusk.Grasshopper.Editor
{
    public sealed class ReceiverShape
    {
        public static readonly int[] Steps = { 15, 30 };

        public string Name = "omnidirectional";
        public int Step = 15;
        public double[][] PolarDb;
        public int Horizontal = 1;
        public int Vertical = 1;

        private Microphone _engine;

        public ReceiverShape()
        {
            PolarDb = Enumerable.Range(0, Bands.Count).Select(_ => new double[Angles().Length]).ToArray();
        }

        // -- [EDT-44] Build receiver shape from specification ---------------------------------- --
        // Preserves 15 or 30 deg angle tables or resamples arbitrary tables onto a 15 deg grid.
        public static ReceiverShape FromSpec(ReceiverDirectivitySpec spec)
        {
            Microphone microphone = spec.Build();
            double[] angles = microphone.AnglesDeg;
            int matchedStep = Steps.FirstOrDefault(step =>
                angles.Length == 180 / step + 1
                && angles.Select((angle, index) => Math.Abs(angle - index * step) < 1e-9).All(ok => ok));
            ReceiverShape shape = new ReceiverShape
            {
                Name = spec.Name,
                Step = matchedStep == 0 ? 15 : matchedStep,
                Horizontal = spec.Horizontal,
                Vertical = spec.Vertical,
            };
            shape.PolarDb = Enumerable.Range(0, Bands.Count)
                .Select(band => shape.Angles()
                    .Select(theta => DecibelScale.Clamp(microphone.PatternDb(band, theta)))
                    .ToArray())
                .ToArray();
            return shape;
        }

        // -- [EDT-45] Deserialize receiver shape from storage ---------------------------------- --
        // Restores and validates a ReceiverShape from its semicolon-delimited .gh storage string.
        public static ReceiverShape FromStorage(string text)
        {
            Dictionary<string, string> map = StorageCodec.Split(text);
            ReceiverShape shape = new ReceiverShape
            {
                Name = Uri.UnescapeDataString(map["name"]),
                Step = int.Parse(map["step"], CultureInfo.InvariantCulture),
                Horizontal = int.Parse(map["h"], CultureInfo.InvariantCulture),
                Vertical = int.Parse(map["v"], CultureInfo.InvariantCulture),
                PolarDb = map["polar"].Split('|').Select(StorageCodec.ParseNumbers).ToArray(),
            };
            if (!Steps.Contains(shape.Step) || shape.Horizontal < 1 || shape.Vertical < 1)
            {
                throw new FormatException("Damaged receiver directivity data.");
            }

            shape.ToSpec().Build();
            return shape;
        }

        public double[] Angles()
        {
            return Enumerable.Range(0, 180 / Step + 1).Select(index => (double)(index * Step)).ToArray();
        }

        public double Value(int band, double thetaDeg)
        {
            return Directivity.PatternDb(band, thetaDeg);
        }

        public double DirectivityIndex(int band)
        {
            return Directivity.DirectivityIndex(band);
        }

        // -- [EDT-46] Resample receiver polar table -------------------------------------------- --
        // Interpolates existing band polar gains onto a new angular step size in degrees.
        public void Resample(int newStep)
        {
            Microphone previous = Directivity;
            Step = newStep;
            PolarDb = Enumerable.Range(0, Bands.Count)
                .Select(band => Angles().Select(theta => previous.PatternDb(band, theta)).ToArray())
                .ToArray();
            InvalidateCache();
        }

        // -- [EDT-47] Set receiver polar gain across bands ------------------------------------- --
        // Clamps and writes one level in dB to the selected angle index for all specified bands.
        public void Set(IEnumerable<int> bands, int index, double valueDb)
        {
            foreach (int band in bands)
            {
                PolarDb[band][index] = DecibelScale.Clamp(valueDb);
            }

            InvalidateCache();
        }

        // -- [EDT-48] Set per-band receiver polar gains ---------------------------------------- --
        // Clamps and writes individual per-band dB levels to the selected polar angle index.
        public void SetEach(IDictionary<int, double> valuesDb, int index)
        {
            foreach (KeyValuePair<int, double> entry in valuesDb)
            {
                PolarDb[entry.Key][index] = DecibelScale.Clamp(entry.Value);
            }

            InvalidateCache();
        }

        // -- [EDT-49] Apply receiver directivity preset ---------------------------------------- --
        // Evaluates a named microphone preset across polar angles for the selected octave bands.
        public void Preset(string name, IEnumerable<int> bands)
        {
            foreach (int band in bands)
            {
                PolarDb[band] = Angles()
                    .Select(theta => DecibelScale.Clamp(DirectivityPresets.GainDb(name, band, theta)))
                    .ToArray();
            }

            Name = name;
            InvalidateCache();
        }

        public void SetDivisions(int horizontal, int vertical)
        {
            Horizontal = horizontal;
            Vertical = vertical;
        }

        public OutputLayout Layout()
        {
            return OutputLayout.Divisions(Horizontal, Vertical);
        }

        // -- [EDT-50] Export receiver shape to spec -------------------------------------------- --
        // Clones polar tables and channel layout divisions into a ReceiverDirectivitySpec object.
        public ReceiverDirectivitySpec ToSpec()
        {
            return new ReceiverDirectivitySpec
            {
                Name = Name,
                AnglesDeg = Angles(),
                PolarDb = PolarDb.Select(band => (double[])band.Clone()).ToArray(),
                Horizontal = Horizontal,
                Vertical = Vertical,
            };
        }

        public ReceiverShape Clone()
        {
            return FromStorage(ToStorage());
        }

        // -- [EDT-51] Serialize receiver shape to storage -------------------------------------- --
        // Encodes name, angular step, divisions, and exact polar gains for .gh file persistence.
        public string ToStorage()
        {
            return StorageCodec.Join(
                ("name", Uri.EscapeDataString(Name ?? string.Empty)),
                ("step", Step.ToString(CultureInfo.InvariantCulture)),
                ("h", Horizontal.ToString(CultureInfo.InvariantCulture)),
                ("v", Vertical.ToString(CultureInfo.InvariantCulture)),
                ("polar", string.Join("|", PolarDb.Select(StorageCodec.FormatNumbers))));
        }

        private Microphone Directivity => _engine ?? (_engine = new Microphone(Name, Angles(), PolarDb));

        private void InvalidateCache()
        {
            _engine = null;
        }
    }
}

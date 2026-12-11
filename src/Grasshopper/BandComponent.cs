// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using PachyTusk.Engine.Result;

namespace PachyTusk.Grasshopper
{
    public class BandComponent : GH_Component
    {
        public const double Default = 0.01;
        public const int All = -1;
        private const string StorageKey = "PachyTusk.BandValues";

        private readonly double[] _values = Enumerable.Repeat(Default, Bands.Count).ToArray();

        // -- [GH-08] Construct BAND slider component ------------------------------------------- --
        // Initializes the Band table component metadata under the Simulation sub-category.
        public BandComponent()
            : base(
                "Band table",
                "BAND",
                "Octave band values (63 Hz to 8 kHz): drag a slider or click its value.",
                Tab.Name,
                Tab.Simulation)
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a16");

        protected override Bitmap Icon => Icons.Get("BAND");

        public double Value(int band)
        {
            return band != All ? _values[band] : _values.Average();
        }

        // -- [GH-09] Update BAND slider value with undo ---------------------------------------- --
        // Validates and rounds a band or All slider value to 0.01, logs undo, and re-solves.
        public bool SetValue(int band, double value, bool saveUndo)
        {
            if (!(value >= 0 && value <= 1))
            {
                return false;
            }

            value = Math.Round(value, 2);
            if (band == All ? _values.All(x => x == value) : value == _values[band])
            {
                return true;
            }

            if (saveUndo)
            {
                RecordUndoEvent(band == All ? "Set all bands" : $"Set {BandLabel.Hz(band)}");
            }

            if (band == All)
            {
                for (int b = 0; b < _values.Length; b++)
                {
                    _values[b] = value;
                }
            }
            else
            {
                _values[band] = value;
            }

            ExpireSolution(true);
            return true;
        }

        public override void CreateAttributes()
        {
            m_attributes = new BandAttributes(this);
        }

        // -- [GH-10] Persist BAND slider values ------------------------------------------------ --
        // Serializes the 8 band values in invariant culture to the Grasshopper document archive.
        public override bool Write(GH_IWriter writer)
        {
            string serialized = string.Join(
                ",",
                _values.Select(v => v.ToString("R", CultureInfo.InvariantCulture)));
            writer.SetString(StorageKey, serialized);
            return base.Write(writer);
        }

        // -- [GH-11] Read persisted BAND slider values ----------------------------------------- --
        // Restores the 8 band values from Grasshopper document serialization with range checks.
        public override bool Read(GH_IReader reader)
        {
            for (int b = 0; b < Bands.Count; b++)
            {
                _values[b] = Default;
            }

            if (reader.ItemExists(StorageKey))
            {
                string[] parts = reader.GetString(StorageKey).Split(',');
                for (int b = 0; b < Bands.Count && b < parts.Length; b++)
                {
                    if (double.TryParse(
                            parts[b],
                            NumberStyles.Float,
                            CultureInfo.InvariantCulture,
                            out double parsed)
                        && parsed >= 0
                        && parsed <= 1)
                    {
                        _values[b] = parsed;
                    }
                }
            }

            return base.Read(reader);
        }

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddNumberParameter("Values", "V", "Band values (BAND).", GH_ParamAccess.list);
        }

        // -- [GH-12] Output BAND values and range remarks -------------------------------------- --
        // Emits remarks for values outside 0.10 to 0.90 and writes the 8 band values to output.
        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            for (int b = 0; b < Bands.Count; b++)
            {
                if (_values[b] < 0.1 || _values[b] > 0.9)
                {
                    AddRuntimeMessage(
                        GH_RuntimeMessageLevel.Remark,
                        $"{BandLabel.Hz(b)}: {_values[b]:0.00} is outside 0.10 to 0.90; check the value.");
                }
            }

            dataAccess.SetDataList(0, _values);
        }
    }
}

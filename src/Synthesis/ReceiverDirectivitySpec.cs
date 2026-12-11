// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Linq;
using PachyTusk.Engine.Result;

namespace PachyTusk.Synthesis
{
    public sealed class ReceiverDirectivitySpec
    {
        public string Name = "omnidirectional";
        public double[] AnglesDeg = { 0, 180 };
        public double[][] PolarDb = Enumerable.Range(0, Bands.Count).Select(_ => new double[2]).ToArray();
        public int Horizontal = 1;
        public int Vertical = 1;
        public Orientation Orientation = Orientation.None;

        public OutputLayout LocalLayout => OutputLayout.Divisions(Horizontal, Vertical);

        public OutputLayout Layout => LocalLayout.Rotated(Orientation);

        // -- [SYN-31] Parse receiver directivity JSON ------------------------------------------ --
        // Deserializes polar angles, 8-band dB matrix, and channel grid divisions and validates.
        public static ReceiverDirectivitySpec FromJson(string json)
        {
            return DirectivityJson.Read(json, fields =>
            {
                ReceiverDirectivitySpec spec = new ReceiverDirectivitySpec
                {
                    Name = fields.ContainsKey("name") ? Convert.ToString(fields["name"]) : "receiver",
                    AnglesDeg = DirectivityJson.Numbers(DirectivityJson.Need(fields, "angles_deg")),
                    PolarDb = DirectivityJson.Matrix(DirectivityJson.Need(fields, "polar_db")),
                    Horizontal = DirectivityJson.Divisions(fields, "horizontal_divisions"),
                    Vertical = DirectivityJson.Divisions(fields, "vertical_divisions"),
                };
                spec.Build();
                return spec;
            });
        }

        public Microphone Build()
        {
            return new Microphone(Name, AnglesDeg, PolarDb);
        }

        public override string ToString()
        {
            int channelCount = Directions.GridCount(Horizontal, Vertical);
            return $"Receiver directivity: {Name}, {channelCount} channels, {Orientation}";
        }

        // -- [SYN-32] Copy receiver spec with new orientation ---------------------------------- --
        // Returns a shallow copy of this receiver specification with an updated orientation.
        public ReceiverDirectivitySpec Oriented(Orientation orientation)
        {
            return new ReceiverDirectivitySpec
            {
                Name = Name,
                AnglesDeg = AnglesDeg,
                PolarDb = PolarDb,
                Horizontal = Horizontal,
                Vertical = Vertical,
                Orientation = orientation,
            };
        }

        // -- [SYN-33] Serialize receiver directivity to JSON ----------------------------------- --
        // Formats name, polar angles, 8-band dB matrix, and grid divisions as JSON text.
        public string ToJson()
        {
            return DirectivityJson.Object(
                ("name", Simulation.JsonString(Name)),
                ("angles_deg", DirectivityJson.Array(AnglesDeg)),
                ("polar_db", DirectivityJson.Rows(PolarDb)),
                ("horizontal_divisions", Horizontal.ToString()),
                ("vertical_divisions", Vertical.ToString()));
        }
    }
}

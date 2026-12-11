// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Linq;
using PachyTusk.Engine.Result;

namespace PachyTusk.Synthesis
{
    public sealed class SourceDirectivitySpec
    {
        public string Name = "omnidirectional";
        public int Horizontal = 1;
        public int Vertical = 1;
        public double[][] PointsDb = Enumerable.Range(0, Bands.Count).Select(_ => new double[6]).ToArray();
        public double GainDb;
        public Orientation Orientation = Orientation.None;

        // -- [SYN-41] Parse source directivity JSON -------------------------------------------- --
        // Deserializes grid divisions, 8-band point gains, and overall gain and validates them.
        public static SourceDirectivitySpec FromJson(string json)
        {
            return DirectivityJson.Read(json, fields =>
            {
                SourceDirectivitySpec spec = new SourceDirectivitySpec
                {
                    Name = fields.ContainsKey("name") ? Convert.ToString(fields["name"]) : "source",
                    Horizontal = DirectivityJson.Divisions(fields, "horizontal_divisions"),
                    Vertical = DirectivityJson.Divisions(fields, "vertical_divisions"),
                    PointsDb = DirectivityJson.Matrix(DirectivityJson.Need(fields, "points_db")),
                    GainDb = DirectivityJson.Number(DirectivityJson.Need(fields, "gain_db")),
                };
                spec.Build();
                return spec;
            });
        }

        public SourceDirectivity Build()
        {
            return new SourceDirectivity(Horizontal, Vertical, PointsDb, GainDb, Orientation);
        }

        public override string ToString()
        {
            return $"Source directivity: {Name}, {Directions.GridCount(Horizontal, Vertical)} points, {Orientation}";
        }

        // -- [SYN-42] Copy source spec with new orientation ------------------------------------ --
        // Returns a shallow copy of this source specification with an updated orientation.
        public SourceDirectivitySpec Oriented(Orientation orientation)
        {
            return new SourceDirectivitySpec
            {
                Name = Name,
                Horizontal = Horizontal,
                Vertical = Vertical,
                PointsDb = PointsDb,
                GainDb = GainDb,
                Orientation = orientation,
            };
        }

        // -- [SYN-43] Serialize source directivity to JSON ------------------------------------- --
        // Formats name, grid divisions, 8-band point gains, and overall gain as JSON text.
        public string ToJson()
        {
            return DirectivityJson.Object(
                ("name", Simulation.JsonString(Name)),
                ("horizontal_divisions", Horizontal.ToString()),
                ("vertical_divisions", Vertical.ToString()),
                ("points_db", DirectivityJson.Rows(PointsDb)),
                ("gain_db", DirectivityJson.Text(GainDb)));
        }
    }
}

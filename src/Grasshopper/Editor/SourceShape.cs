// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PachyTusk.Engine.Result;
using PachyTusk.Synthesis;

namespace PachyTusk.Grasshopper.Editor
{
    public sealed class SourceShape
    {
        public string Name = "omnidirectional";
        public int Horizontal = 3;
        public int Vertical = 3;
        public double[][] PointsDb;
        public double GainDb;

        private SourceDirectivity _engine;

        public SourceShape()
        {
            PointsDb = Enumerable.Range(0, Bands.Count).Select(_ => new double[Points().Count]).ToArray();
        }

        // -- [EDT-52] Build source grid points from divisions ---------------------------------- --
        // Generates azimuth, elevation, ring index, and pole flags for a source grid subdivision.
        public static List<GridPoint> Points(int horizontal, int vertical)
        {
            double[] elevations = Directions.Elevations(vertical);
            return Directions.Grid(horizontal, vertical)
                .Select(direction => new GridPoint
                {
                    AzimuthDeg = direction[0],
                    ElevationDeg = direction[1],
                    Ring = Array.IndexOf(elevations, direction[1]),
                    IsPole = Math.Abs(Math.Abs(direction[1]) - 90) < 1e-9,
                })
                .ToList();
        }

        // -- [EDT-53] Build source shape from specification ------------------------------------ --
        // Validates a SourceDirectivitySpec and clones its clamped 8-band grid into SourceShape.
        public static SourceShape FromSpec(SourceDirectivitySpec spec)
        {
            spec.Build();
            return new SourceShape
            {
                Name = spec.Name,
                Horizontal = spec.Horizontal,
                Vertical = spec.Vertical,
                GainDb = spec.GainDb,
                PointsDb = spec.PointsDb.Select(band => band.Select(DecibelScale.Clamp).ToArray()).ToArray(),
            };
        }

        // -- [EDT-54] Deserialize source shape from storage ------------------------------------ --
        // Restores and validates a SourceShape from its semicolon-delimited .gh storage string.
        public static SourceShape FromStorage(string text)
        {
            Dictionary<string, string> map = StorageCodec.Split(text);
            SourceShape shape = new SourceShape
            {
                Name = Uri.UnescapeDataString(map["name"]),
                Horizontal = int.Parse(map["h"], CultureInfo.InvariantCulture),
                Vertical = int.Parse(map["v"], CultureInfo.InvariantCulture),
                GainDb = double.Parse(map["gain"], CultureInfo.InvariantCulture),
                PointsDb = map["points"].Split('|').Select(StorageCodec.ParseNumbers).ToArray(),
            };
            shape.ToSpec().Build();
            return shape;
        }

        public List<GridPoint> Points()
        {
            return Points(Horizontal, Vertical);
        }

        public double Value(int band, double azimuthDeg, double elevationDeg)
        {
            return Directivity.LocalDb(band, azimuthDeg, elevationDeg);
        }

        public double DirectivityIndex(int band)
        {
            return Directivity.DirectivityIndex(band);
        }

        // -- [EDT-55] Resample source grid to new divisions ------------------------------------ --
        // Interpolates existing band gains onto a new horizontal and vertical grid subdivision.
        public void Resample(int horizontal, int vertical)
        {
            List<GridPoint> points = Points(horizontal, vertical);
            PointsDb = Enumerable.Range(0, Bands.Count)
                .Select(band => points
                    .Select(point => DecibelScale.Clamp(Value(band, point.AzimuthDeg, point.ElevationDeg)))
                    .ToArray())
                .ToArray();
            Horizontal = horizontal;
            Vertical = vertical;
            InvalidateCache();
        }

        // -- [EDT-56] Set source grid gain across bands ---------------------------------------- --
        // Clamps and writes one level in dB to the selected grid point for all specified bands.
        public void Set(IEnumerable<int> bands, int index, double valueDb)
        {
            foreach (int band in bands)
            {
                PointsDb[band][index] = DecibelScale.Clamp(valueDb);
            }

            InvalidateCache();
        }

        // -- [EDT-57] Set per-band source grid gains ------------------------------------------- --
        // Clamps and writes individual per-band dB levels to the selected source grid point.
        public void SetEach(IDictionary<int, double> valuesDb, int index)
        {
            foreach (KeyValuePair<int, double> entry in valuesDb)
            {
                PointsDb[entry.Key][index] = DecibelScale.Clamp(entry.Value);
            }

            InvalidateCache();
        }

        // -- [EDT-58] Copy point gain across elevation ring ------------------------------------ --
        // Copies the selected point's level to every grid point sharing the same elevation ring.
        public void ApplyToRing(IEnumerable<int> bands, int index)
        {
            List<GridPoint> points = Points();
            GridPoint selected = points[index];
            if (selected.IsPole)
            {
                return;
            }

            foreach (int band in bands)
            {
                double levelDb = PointsDb[band][index];
                for (int k = 0; k < points.Count; k++)
                {
                    if (points[k].Ring == selected.Ring)
                    {
                        PointsDb[band][k] = levelDb;
                    }
                }
            }

            InvalidateCache();
        }

        // -- [EDT-59] Apply source directivity preset ------------------------------------------ --
        // Evaluates a named preset over all grid points for the selected octave bands.
        public void Preset(string name, IEnumerable<int> bands)
        {
            List<GridPoint> points = Points();
            foreach (int band in bands)
            {
                PointsDb[band] = points
                    .Select(point => DecibelScale.Clamp(DirectivityPresets.GainDb(
                        name,
                        band,
                        EditorGeometry.AngleDeg(
                            EditorGeometry.Direction(point.AzimuthDeg, point.ElevationDeg),
                            EditorGeometry.MainAxis))))
                    .ToArray();
            }

            Name = name;
            InvalidateCache();
        }

        public void SetGain(double gainDb)
        {
            GainDb = gainDb;
            InvalidateCache();
        }

        // -- [EDT-60] Export source shape to spec ---------------------------------------------- --
        // Clones grid points and overall gain into a SourceDirectivitySpec for synthesis output.
        public SourceDirectivitySpec ToSpec()
        {
            return new SourceDirectivitySpec
            {
                Name = Name,
                Horizontal = Horizontal,
                Vertical = Vertical,
                PointsDb = PointsDb.Select(band => (double[])band.Clone()).ToArray(),
                GainDb = GainDb,
            };
        }

        public SourceShape Clone()
        {
            return FromStorage(ToStorage());
        }

        // -- [EDT-61] Serialize source shape to storage ---------------------------------------- --
        // Encodes name, divisions, gain, and exact grid points for .gh file and undo storage.
        public string ToStorage()
        {
            return StorageCodec.Join(
                ("name", Uri.EscapeDataString(Name ?? string.Empty)),
                ("h", Horizontal.ToString(CultureInfo.InvariantCulture)),
                ("v", Vertical.ToString(CultureInfo.InvariantCulture)),
                ("gain", GainDb.ToString("R", CultureInfo.InvariantCulture)),
                ("points", string.Join("|", PointsDb.Select(StorageCodec.FormatNumbers))));
        }

        private SourceDirectivity Directivity =>
            _engine ?? (_engine = new SourceDirectivity(Horizontal, Vertical, PointsDb, GainDb));

        private void InvalidateCache()
        {
            _engine = null;
        }
    }
}

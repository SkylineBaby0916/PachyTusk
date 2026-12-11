// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using Grasshopper.Kernel;
using PachyTusk.Engine.Result;
using Rhino.Geometry;

namespace PachyTusk.Grasshopper
{
    public class ReadResultComponent : GH_Component
    {
        public ReadResultComponent()
            : base("Read simulation result", "READ", "Read a simulation result (.tusk).", Tab.Name, Tab.Synthesis)
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a15");

        protected override Bitmap Icon => Icons.Get("READ");

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddTextParameter("Simulation result", "R", "Simulation result (.tusk).", GH_ParamAccess.item);
        }

        // -- [GH-32] Register READ component outputs ------------------------------------------- --
        // Registers Summary and per-band Room parameters text outputs for READ.
        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddTextParameter("Summary", "S", "Result summary.", GH_ParamAccess.item);
            p.AddTextParameter(
                "Room parameters",
                "RP",
                "EDT, T30, C80 and G per octave band (omnidirectional source and receiver).",
                GH_ParamAccess.item);
        }

        // -- [GH-33] Read and summarize .tusk result file -------------------------------------- --
        // Loads a .tusk result file and formats its summary metadata and per-band parameters.
        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            string path = null;
            if (!dataAccess.GetData(0, ref path))
            {
                return;
            }

            if (!File.Exists(path))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Simulation result: file not found.");
                return;
            }

            ResultData resultData;
            string attributesText;
            try
            {
                resultData = ResultFile.Read(path, out attributesText);
            }
            catch (InvalidDataException)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Simulation result: unrecognized file.");
                return;
            }

            Dictionary<string, object> attributes = ResultAttributes.Parse(BatchData.Strip(attributesText));
            CultureInfo invariant = CultureInfo.InvariantCulture;
            string ReadString(string key) => Convert.ToString(attributes[key], invariant);
            double ReadDouble(string key) => Convert.ToDouble(attributes[key], invariant);
            IEnumerable<string> materials = ((IEnumerable)attributes["materials"])
                .Cast<Dictionary<string, object>>()
                .Select(item => Convert.ToString(item["name"], invariant))
                .Distinct();
            Dictionary<string, object> model = (Dictionary<string, object>)attributes["model"];
            string FormatPoint(string key)
            {
                Point3d point = ResultAttributes.Point(attributes, key);
                return string.Format(invariant, "({0:F2}, {1:F2}, {2:F2})", point.X, point.Y, point.Z);
            }

            List<string> lines = new List<string>
            {
                $"Result: {ResultAttributes.Pair(attributesText)}, PachyTusk {ReadString("tool_version")}, "
                + $"{ReadString("created_utc")}",
                $"Positions: source {FormatPoint("source")} m, receiver {FormatPoint("receiver")} m",
                $"Air: {ReadDouble("temperature_c").ToString("0.#", invariant)} degC, "
                + $"{ReadDouble("humidity_percent").ToString("0.#", invariant)} %, "
                + $"c = {ReadDouble("sound_speed_m_s").ToString("F2", invariant)} m/s",
                $"Rays: {ReadString("turns")} turns ({ReadString("primary_rays")} rays), "
                + $"seed {ReadString("master_seed")}, cut-off {ReadString("cutoff_s")} s, "
                + $"lost {ReadDouble("lost_percent").ToString("F2", invariant)} %",
                $"Geometry: {Convert.ToString(model["polygons"], invariant)} polygons; "
                + $"materials: {string.Join(", ", materials)}",
                $"Paths: {resultData.Deterministic.Count} deterministic paths, "
                + $"{resultData.EarlyArrivals.Count} early ray arrivals, "
                + $"{resultData.LateBinCount} late time bins",
                ReadString("noise_summary"),
            };
            dataAccess.SetData(0, string.Join(Environment.NewLine, lines));
            dataAccess.SetData(1, FormatAcousticParameters((Dictionary<string, object>)attributes["noise_report"]));
        }

        // -- [GH-34] Format per-band acoustic parameters --------------------------------------- --
        // Formats EDT, T30, C80, and G with jackknife standard errors from the noise report.
        private static string FormatAcousticParameters(Dictionary<string, object> noise)
        {
            CultureInfo invariant = CultureInfo.InvariantCulture;
            double[] ReadArray(string key) => ((IEnumerable)noise[key])
                .Cast<object>()
                .Select(x => x == null ? double.NaN : Convert.ToDouble(x, invariant))
                .ToArray();
            double[] edtS = ReadArray("edt_s");
            double[] edtSePercent = ReadArray("edt_se_percent");
            double[] reverbT30S = ReadArray("t30_s");
            double[] reverbT30SePercent = ReadArray("t30_se_percent");
            double[] clarityC80Db = ReadArray("c80_db");
            double[] clarityC80SeDb = ReadArray("c80_se_db");
            double[] strengthGDb = ReadArray("g_db");
            double[] strengthGSeDb = ReadArray("g_se_db");

            string FormatMetric(double value, double se, string format, string seFormat, string unit) =>
                double.IsNaN(value)
                    ? "n/a"
                    : value.ToString(format, invariant)
                        + " ("
                        + (double.IsNaN(se) ? "n/a" : se.ToString(seFormat, invariant) + unit)
                        + ")";

            List<string> lines = new List<string> { "Band: EDT s (SE), T30 s (SE), C80 dB (SE), G dB (SE)" };
            for (int b = 0; b < Bands.Count; b++)
            {
                lines.Add(
                    $"{BandLabel.Hz(b)}: "
                    + $"{FormatMetric(edtS[b], edtSePercent[b], "F2", "F1", " %")}, "
                    + $"{FormatMetric(reverbT30S[b], reverbT30SePercent[b], "F2", "F1", " %")}, "
                    + $"{FormatMetric(clarityC80Db[b], clarityC80SeDb[b], "F1", "F2", " dB")}, "
                    + $"{FormatMetric(strengthGDb[b], strengthGSeDb[b], "F1", "F2", " dB")}");
            }

            return string.Join(Environment.NewLine, lines);
        }
    }
}

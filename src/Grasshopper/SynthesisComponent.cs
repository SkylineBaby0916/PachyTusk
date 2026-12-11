// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Grasshopper.Kernel;
using PachyTusk.Engine.Result;
using PachyTusk.Synthesis;
using Rhino.Geometry;

namespace PachyTusk.Grasshopper
{
    public class SynthesisComponent : RunButtonComponent
    {
        private const int PreviewBand = 4;
        private const double PreviewRadiusM = 1.0;
        private const double PreviewRangeDb = 40;

        private readonly List<Mesh> _balloons = new List<Mesh>();
        private readonly List<Line> _beams = new List<Line>();

        public SynthesisComponent()
            : base("Impulse response synthesis", "IR", "Synthesize one WAV per simulation result.", Tab.Synthesis)
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a11");

        public override BoundingBox ClippingBox
        {
            get
            {
                BoundingBox box = BoundingBox.Empty;
                foreach (Mesh mesh in _balloons)
                {
                    box.Union(mesh.GetBoundingBox(false));
                }

                foreach (Line line in _beams)
                {
                    box.Union(line.BoundingBox);
                }

                return box;
            }
        }

        protected override Bitmap Icon => Icons.Get("IR");

        protected override int RunInput => 4;

        // -- [GH-56] Draw shaded directivity balloons ------------------------------------------ --
        // Draws 1 kHz source directivity balloon meshes in the Rhino viewport preview.
        public override void DrawViewportMeshes(IGH_PreviewArgs args)
        {
            Rhino.Display.DisplayMaterial material = Attributes.Selected
                ? args.ShadeMaterial_Selected
                : args.ShadeMaterial;
            foreach (Mesh mesh in _balloons)
            {
                args.Display.DrawMeshShaded(mesh, material);
            }
        }

        // -- [GH-57] Draw directivity wires and beams ------------------------------------------ --
        // Draws balloon wireframes and receiver channel pointing beams in the Rhino viewport.
        public override void DrawViewportWires(IGH_PreviewArgs args)
        {
            Color color = Attributes.Selected ? args.WireColour_Selected : args.WireColour;
            foreach (Mesh mesh in _balloons)
            {
                args.Display.DrawMeshWires(mesh, color);
            }

            foreach (Line line in _beams)
            {
                args.Display.DrawLine(line, color, 2);
            }
        }

        // -- [GH-58] Register IR component inputs ---------------------------------------------- --
        // Registers optional result paths, source/receiver directivities, output folder, and Run.
        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddTextParameter("Results", "R", "Simulation results (.tusk).", GH_ParamAccess.list);
            p.AddGenericParameter("Source directivity", "DS", "Source directivity (DIR-S).", GH_ParamAccess.item);
            p.AddGenericParameter("Receiver directivity", "DR", "Receiver directivity (DIR-R).", GH_ParamAccess.item);
            p.AddTextParameter("Output path", "O", "Folder for the WAV files.", GH_ParamAccess.item);
            AddRun(p, "synthesis");
            for (int i = 0; i < 4; i++)
            {
                p[i].Optional = true;
            }
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddTextParameter("WAV", "W", "WAV files.", GH_ParamAccess.list);
            p.AddTextParameter("Summary", "S", "Synthesis summary.", GH_ParamAccess.item);
        }

        // -- [GH-59] Check missing IR component inputs ----------------------------------------- --
        // Treats empty or whitespace-only Results and Folder paths as missing input warnings.
        protected override IEnumerable<string> Missing(IGH_DataAccess dataAccess)
        {
            if (ReadResultPaths(dataAccess).Count == 0)
            {
                yield return "Results: connect simulation results (.tusk).";
            }

            if (IsInputEmpty(1))
            {
                yield return Messages.Connect("Source directivity", "Source directivity", "DIR-S");
            }

            if (IsInputEmpty(2))
            {
                yield return Messages.Connect("Receiver directivity", "Receiver directivity", "DIR-R");
            }

            if (Folder(dataAccess, 3) == null)
            {
                yield return Messages.Folder;
            }
        }

        // -- [GH-60] Collect and validate IR inputs -------------------------------------------- --
        // Reads non-blank result file paths, directivity specifications, and output directory.
        protected override object Collect(IGH_DataAccess dataAccess)
        {
            List<string> results = ReadResultPaths(dataAccess);
            if (!Unwrap.Get(dataAccess, 1, out SourceDirectivitySpec sourceSpec))
            {
                AddRuntimeMessage(
                    GH_RuntimeMessageLevel.Error,
                    Messages.Connect("Source directivity", "Source directivity", "DIR-S"));
                return null;
            }

            if (!Unwrap.Get(dataAccess, 2, out ReceiverDirectivitySpec receiverSpec))
            {
                AddRuntimeMessage(
                    GH_RuntimeMessageLevel.Error,
                    Messages.Connect("Receiver directivity", "Receiver directivity", "DIR-R"));
                return null;
            }

            return new SynthesisInput
            {
                Results = results,
                Source = sourceSpec,
                Receiver = receiverSpec,
                Folder = Folder(dataAccess, 3),
            };
        }

        // -- [GH-61] Synthesize directional WAV responses -------------------------------------- --
        // Renders multi-channel IRs, computes channel noise, writes WAV files, and logs summaries.
        protected override object Work(object input, IProgress<string> report, CancellationToken cancel)
        {
            SynthesisInput data = (SynthesisInput)input;
            Directory.CreateDirectory(data.Folder);
            Microphone microphone = data.Receiver.Build();
            OutputLayout layout = data.Receiver.Layout;
            SourceDirectivity source = data.Source.Build();
            Renderer renderer = new Renderer();
            List<string> outputs = new List<string>();
            List<string> log = new List<string>();
            CultureInfo invariant = CultureInfo.InvariantCulture;

            foreach (string path in data.Results)
            {
                cancel.ThrowIfCancellationRequested();
                report.Report(Path.GetFileName(path));
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException($"Results: {Path.GetFileName(path)} not found.");
                }

                ResultData resultData;
                string attributes;
                BatchData batchData;
                try
                {
                    resultData = ResultFile.Read(path, out attributes);
                    batchData = BatchData.FromAttributes(attributes);
                }
                catch (InvalidDataException)
                {
                    throw new InvalidDataException($"Results: {Path.GetFileName(path)} is an unrecognized file.");
                }

                double[][] impulseResponses = renderer.Render(resultData, microphone, layout, source);
                ChannelNoise channelNoise = ChannelNoise.Compute(resultData, batchData, microphone, layout, source);
                string wavPath = Path.Combine(
                    data.Folder,
                    Path.GetFileNameWithoutExtension(path) + $"_{impulseResponses.Length}ch.wav");
                string channelsJson = string.Join(
                    ",",
                    layout.Channels.Select(channel =>
                        "{\"name\":" + Simulation.JsonString(channel.Name)
                        + $",\"azimuth_deg\":{channel.AzimuthDeg.ToString("R", invariant)}"
                        + $",\"elevation_deg\":{channel.ElevationDeg.ToString("R", invariant)}}}"));
                string metadata = "{\"result\":" + Simulation.JsonString(Path.GetFileName(path))
                    + ",\"receiver_directivity\":" + Simulation.JsonString(data.Receiver.Name)
                    + ",\"source_directivity\":" + Simulation.JsonString(data.Source.Name)
                    + ",\"sample_rate\":" + Renderer.SampleRateHz
                    + ",\"channels\":[" + channelsJson + "]"
                    + ",\"scale\":\"free field at 10 m: level = gain + direction gain (dB); "
                    + "0 dB = flat transfer function |H| = 1\",\"time_zero\":\"emission\""
                    + ",\"channel_uncertainty\":" + channelNoise.ToJson()
                    + ",\"simulation\":" + BatchData.Strip(attributes) + "}";
                WavFile.Write(wavPath, impulseResponses, Renderer.SampleRateHz, metadata);
                outputs.Add(wavPath);
                double durationS = impulseResponses[0].Length / (double)Renderer.SampleRateHz;
                log.Add(
                    $"{Path.GetFileName(wavPath)}: {impulseResponses.Length} channels, "
                    + $"{durationS.ToString("F3", invariant)} s");
                log.Add($"{ResultAttributes.Pair(attributes)} {channelNoise.OneLine()}");
            }

            return new Tuple<List<string>, string>(outputs, string.Join(Environment.NewLine, log));
        }

        // -- [GH-62] Write synthesis results to outputs ---------------------------------------- --
        // Publishes generated WAV paths and per-channel synthesis summary lines to IR outputs.
        protected override void Output(IGH_DataAccess dataAccess, object result)
        {
            if (!(result is Tuple<List<string>, string> output))
            {
                return;
            }

            dataAccess.SetDataList(0, output.Item1);
            dataAccess.SetData(1, output.Item2);
        }

        // -- [GH-63] Build viewport directivity previews --------------------------------------- --
        // Generates 1 kHz source directivity balloons and receiver channel beams in the viewport.
        protected override void Preview(IGH_DataAccess dataAccess)
        {
            _balloons.Clear();
            _beams.Clear();
            List<string> results = ReadResultPaths(dataAccess);
            Unwrap.Get(dataAccess, 1, out SourceDirectivitySpec sourceSpec);
            Unwrap.Get(dataAccess, 2, out ReceiverDirectivitySpec receiverSpec);
            List<Point3d> sources = new List<Point3d>();
            List<Point3d> receivers = new List<Point3d>();
            foreach (string path in results)
            {
                try
                {
                    Dictionary<string, object> parsed = ResultAttributes.Parse(ResultFile.ReadAttributes(path));
                    Point3d sourcePoint = ResultAttributes.Point(parsed, "source");
                    Point3d receiverPoint = ResultAttributes.Point(parsed, "receiver");
                    if (!sources.Any(point => point.DistanceTo(sourcePoint) < 1e-9))
                    {
                        sources.Add(sourcePoint);
                    }

                    if (!receivers.Any(point => point.DistanceTo(receiverPoint) < 1e-9))
                    {
                        receivers.Add(receiverPoint);
                    }
                }
                catch
                {
                }
            }

            if (sourceSpec != null)
            {
                SourceDirectivity directivity = sourceSpec.Build();
                foreach (Point3d sourcePoint in sources)
                {
                    _balloons.Add(BuildBalloon(directivity, sourcePoint));
                }
            }

            if (receiverSpec != null)
            {
                foreach (Point3d receiverPoint in receivers)
                {
                    foreach (Channel channel in receiverSpec.Layout.Channels)
                    {
                        _beams.Add(new Line(
                            receiverPoint,
                            receiverPoint + new Vector3d(channel.X, channel.Y, channel.Z) * PreviewRadiusM));
                    }
                }
            }
        }

        private static List<string> ReadResultPaths(IGH_DataAccess dataAccess)
        {
            List<string> raw = new List<string>();
            dataAccess.GetDataList(0, raw);
            return raw.Where(path => !string.IsNullOrWhiteSpace(path)).ToList();
        }

        // -- [GH-64] Build 3D source directivity preview mesh ---------------------------------- --
        // Samples 1 kHz source gain on an azimuth-elevation grid and builds a Rhino preview mesh.
        private static Mesh BuildBalloon(SourceDirectivity directivity, Point3d center)
        {
            const int azimuthSteps = 48;
            const int elevationSteps = 24;
            double[,] levelsDb = new double[elevationSteps + 1, azimuthSteps];
            double peakDb = double.MinValue;
            for (int i = 0; i <= elevationSteps; i++)
            {
                for (int j = 0; j < azimuthSteps; j++)
                {
                    Directions.Vector(
                        j * 360.0 / azimuthSteps,
                        90 - i * 180.0 / elevationSteps,
                        out double x,
                        out double y,
                        out double z);
                    levelsDb[i, j] = 10 * Math.Log10(directivity.Gain(PreviewBand, x, y, z));
                    peakDb = Math.Max(peakDb, levelsDb[i, j]);
                }
            }

            Mesh mesh = new Mesh();
            for (int i = 0; i <= elevationSteps; i++)
            {
                for (int j = 0; j < azimuthSteps; j++)
                {
                    Directions.Vector(
                        j * 360.0 / azimuthSteps,
                        90 - i * 180.0 / elevationSteps,
                        out double x,
                        out double y,
                        out double z);
                    double radiusM = PreviewRadiusM
                        * Math.Max(0, (levelsDb[i, j] - peakDb + PreviewRangeDb) / PreviewRangeDb);
                    mesh.Vertices.Add(center + new Vector3d(x, y, z) * radiusM);
                }
            }

            for (int i = 0; i < elevationSteps; i++)
            {
                for (int j = 0; j < azimuthSteps; j++)
                {
                    mesh.Faces.AddFace(
                        i * azimuthSteps + j,
                        i * azimuthSteps + (j + 1) % azimuthSteps,
                        (i + 1) * azimuthSteps + (j + 1) % azimuthSteps,
                        (i + 1) * azimuthSteps + j);
                }
            }

            mesh.Normals.ComputeNormals();
            mesh.Compact();
            return mesh;
        }

        private sealed class SynthesisInput
        {
            public List<string> Results;
            public SourceDirectivitySpec Source;
            public ReceiverDirectivitySpec Receiver;
            public string Folder;
        }
    }
}

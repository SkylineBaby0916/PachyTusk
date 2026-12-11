// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using PachyTusk.Engine.Geometry;
using PachyTusk.Engine.ImageSource;
using PachyTusk.Engine.RayTracing;
using PachyTusk.Engine.Receiver;
using PachyTusk.Engine.Source;

namespace PachyTusk.Engine.Result
{
    public static class Simulation
    {
        public const string ToolVersion = "1.0.0";
        private static readonly CultureInfo _invariant = CultureInfo.InvariantCulture;

        // -- [RES-21] Run full acoustic simulation driver -------------------------------------- --
        // Executes direct sound, image sources, split ray tracing, and TUSK01 export.
        public static SimulationResult Run(
            Point[][][] model,
            IList<SurfaceMaterial> materials,
            IList<Point> sources,
            IList<Point> receivers,
            SimulationSettings settings,
            string outputFolder,
            IProgress<string> progress = null,
            CancellationToken cancel = default)
        {
            if (model == null || model.Length == 0)
            {
                throw new ArgumentException("Empty model.");
            }

            if (materials == null || materials.Count != model.Length)
            {
                throw new ArgumentException("One material per model object.");
            }

            if (sources == null || sources.Count == 0 || receivers == null || receivers.Count == 0)
            {
                throw new ArgumentException("At least one source and one receiver.");
            }

            Directory.CreateDirectory(outputFolder);
            StringBuilder log = new StringBuilder();
            void Log(string message)
            {
                log.AppendLine(message);
                progress?.Report(message);
            }

            Stopwatch totalWatch = Stopwatch.StartNew();
            int masterSeed = settings.Seed ?? (int)(DateTime.Now.ToFileTimeUtc() & 0x7fffffff);

            Scene scene = new Scene(
                settings.TemperatureC,
                settings.HumidityPercent,
                SimulationSettings.PressureHpa);
            List<Material> absorptionMaterials = materials
                .Select(m => new Material((double[])m.Absorption.Clone()))
                .ToList();
            List<LambertScattering> scatteringMaterials = materials
                .Select(m => new LambertScattering((double[])m.Scattering.Clone()))
                .ToList();
            scene.Construct(model, absorptionMaterials, scatteringMaterials);
            List<Point> partitionPoints = new List<Point>(sources);
            partitionPoints.AddRange(receivers);
            scene.Partition(partitionPoints);
            if (!scene.IsValid)
            {
                throw new InvalidOperationException("The scene is invalid.");
            }

            double soundSpeedMPerS = scene.SoundSpeedMPerS();
            double diagonalM = (scene.Max() - scene.Min()).Length();
            int rays = settings.Rays;
            int traceRays = (int)Math.Min(2_000_000, Math.Ceiling(4 * Math.Pow(4 * diagonalM, 2) * Math.Log(100)));
            Log(
                $"Scene: {scene.ObjectCount} objects, {scene.PolygonCount()} polygons, "
                + $"diagonal {diagonalM:F1} m, c = {soundSpeedMPerS:F2} m/s; "
                + $"{rays} rays, {traceRays} image-source search rays, seed {masterSeed}");

            SimulationResult result = new SimulationResult();
            for (int s = 0; s < sources.Count; s++)
            {
                cancel.ThrowIfCancellationRequested();
                Stopwatch sourceWatch = Stopwatch.StartNew();
                GeodesicSource source = new GeodesicSource(
                    Enumerable.Repeat(120.0, Bands.Count).ToArray(),
                    sources[s],
                    s);
                double cutoffTimeS = settings.CutoffTimeS;
                ReceiverBank directBank = new ReceiverBank(receivers.ToArray(), scene, 44100, cutoffTimeS);

                DirectSound.DirectSound directSound = new DirectSound.DirectSound(
                    source,
                    directBank,
                    scene,
                    Enumerable.Range(0, Bands.Count).ToArray());
                directSound.Begin();
                Wait(directSound, cancel);
                directSound.CombineThreadLocalResults();

                ImageSourceData imageSource = new ImageSourceData(
                    source,
                    directBank,
                    directSound,
                    scene,
                    new[] { 0, Bands.Count - 1 },
                    1);
                imageSource.Begin();
                Wait(imageSource, cancel);
                imageSource.CombineThreadLocalResults();

                ImageSourceTracer sequenceTracer = new ImageSourceTracer(
                    source,
                    directBank,
                    scene,
                    cutoffTimeS * soundSpeedMPerS,
                    traceRays,
                    1)
                {
                    MaxTracedOrder = SimulationSettings.ImageSourceOrder,
                    Seed = Mix(masterSeed, 1000 + s),
                };
                sequenceTracer.Begin();
                Wait(sequenceTracer, cancel);
                sequenceTracer.CombineThreadLocalResults();
                imageSource.LookupSequences(sequenceTracer.DiscoveredSequences());
                double deterministicTimeS = sourceWatch.Elapsed.TotalSeconds;

                ReceiverBank traceBank = new ReceiverBank(receivers.ToArray(), scene, 44100, cutoffTimeS);
                DirectionalReceiver[] directionalReceivers = DirectionalReceiver.Install(
                    traceBank,
                    scene,
                    sources[s],
                    settings.Directional);
                SplitRayTracer rayTracer = new SplitRayTracer(
                    source,
                    traceBank,
                    scene,
                    cutoffTimeS * soundSpeedMPerS,
                    new[] { 0, Bands.Count - 1 },
                    SimulationSettings.ImageSourceOrder,
                    rays)
                {
                    Seed = Mix(masterSeed, s),
                };
                try
                {
                    rayTracer.Begin();
                    rayTracer.Wait(cancel);
                    rayTracer.CombineThreadLocalResults();
                    foreach (DirectionalReceiver directional in directionalReceivers)
                    {
                        directional.Finish(rayTracer.CurrentRayCount[0]);
                    }
                }
                finally
                {
                    foreach (DirectionalReceiver directional in directionalReceivers)
                    {
                        directional.Dispose();
                    }
                }

                double rayTraceTimeS = sourceWatch.Elapsed.TotalSeconds - deterministicTimeS;
                Log(
                    $"Source S{s + 1:00}: deterministic paths {deterministicTimeS:F1} s, "
                    + $"ray tracing {rayTraceTimeS:F1} s, {rayTracer.CurrentRayCount[0]} rays, "
                    + $"{rayTracer.TracedRayCount[0]} sub-rays, lost {rayTracer.PercentLost:F2} %, "
                    + $"seed {rayTracer.UsedSeed} (reproduce: Turns {settings.Turns}, Seed {masterSeed})");

                for (int r = 0; r < receivers.Count; r++)
                {
                    ResultData pairResult = ResultBuilder.Build(
                        source,
                        directSound,
                        imageSource,
                        directionalReceivers[r],
                        r,
                        Mix(masterSeed, 100000 + s * 1000 + r));
                    NoiseReport noise = NoiseReport.Compute(
                        directionalReceivers[r],
                        pairResult.Deterministic,
                        rays,
                        pairResult.SourcePowerW);
                    Log($"S{s + 1:00} R{r + 1:00} " + noise.OneLine());
                    result.Noise.Add(noise);
                    string path = Path.Combine(outputFolder, $"S{s + 1:00}_R{r + 1:00}.tusk");
                    BatchData batches = BatchData.From(directionalReceivers[r], rays);
                    ResultFile.Write(
                        path,
                        pairResult,
                        BuildAttributes(
                            settings,
                            scene,
                            materials,
                            sources[s],
                            receivers[r],
                            s,
                            r,
                            rays,
                            traceRays,
                            rayTracer,
                            masterSeed,
                            diagonalM,
                            noise,
                            batches));
                    result.ResultFiles.Add(path);
                }
            }

            string doneMessage = $"Done in {totalWatch.Elapsed.TotalSeconds:F1} s: "
                + $"{result.ResultFiles.Count} results in {outputFolder}";
            Log(doneMessage);
            result.Summary = log.ToString();
            return result;
        }

        public static string EngineInfo()
        {
            AssemblyName assemblyName = typeof(Simulation).Assembly.GetName();
            return $"{assemblyName.Name} {assemblyName.Version}";
        }

        // -- [RES-22] Escape JSON string literal ----------------------------------------------- --
        // Formats a string as an RFC 8259 JSON literal escaping quotes, backslashes, and controls.
        public static string JsonString(string value)
        {
            StringBuilder builder = new StringBuilder("\"");
            foreach (char ch in value ?? string.Empty)
            {
                switch (ch)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (ch < 0x20)
                        {
                            builder.Append("\\u").Append(((int)ch).ToString("x4"));
                        }
                        else
                        {
                            builder.Append(ch);
                        }

                        break;
                }
            }

            return builder.Append('"').ToString();
        }

        // -- [RES-23] Poll simulation task with cancellation ----------------------------------- --
        // Sleeps in 10 ms increments until the worker task finishes or cancellation is requested.
        private static void Wait(SimulationTask task, CancellationToken cancel)
        {
            while (task.ThreadState() != System.Threading.ThreadState.Stopped)
            {
                cancel.ThrowIfCancellationRequested();
                Thread.Sleep(10);
            }
        }

        private static int Mix(int a, int b)
        {
            return SplitRayTracer.RaySeed(a, b);
        }

        // -- [RES-24] Build TUSK01 JSON metadata attributes ------------------------------------ --
        // Assembles the JSON header with simulation parameters, materials, noise, and batch data.
        private static string BuildAttributes(
            SimulationSettings settings,
            Scene scene,
            IList<SurfaceMaterial> materials,
            Point source,
            Point receiver,
            int sourceIndex,
            int receiverIndex,
            int rays,
            int traceRays,
            SplitRayTracer rayTracer,
            int seed,
            double diagonalM,
            NoiseReport noise,
            BatchData batches)
        {
            string FormatVector(double[] values) =>
                "[" + string.Join(",", values.Select(x => x.ToString("R", _invariant))) + "]";
            string FormatPoint(Point point) =>
                string.Format(_invariant, "[{0:R},{1:R},{2:R}]", point.X, point.Y, point.Z);

            StringBuilder builder = new StringBuilder("{");
            builder.Append("\"tool\":\"PachyTusk\",\"tool_version\":").Append(JsonString(ToolVersion))
                .Append(",\"result_version\":").Append(ResultFile.Version);
            builder.Append(",\"created_utc\":\"").Append(DateTime.UtcNow.ToString("o")).Append('"');
            builder.Append(",\"source_index\":").Append(sourceIndex + 1)
                .Append(",\"receiver_index\":").Append(receiverIndex + 1);
            builder.Append(",\"source\":").Append(FormatPoint(source))
                .Append(",\"receiver\":").Append(FormatPoint(receiver));
            builder.Append(string.Format(
                _invariant,
                ",\"temperature_c\":{0:R},\"humidity_percent\":{1:R},"
                + "\"pressure_hpa\":{2:R},\"sound_speed_m_s\":{3:R}",
                settings.TemperatureC,
                settings.HumidityPercent,
                SimulationSettings.PressureHpa,
                scene.SoundSpeedMPerS()));
            builder.Append(",\"air_attenuation_db_per_m\":")
                .Append(FormatVector(scene.AttenuationDbPerM()));
            builder.Append(string.Format(
                _invariant,
                ",\"cutoff_s\":{0:R},\"turns\":{1},\"primary_rays\":{2},"
                + "\"sub_rays\":{3},\"lost_percent\":{4:R}",
                settings.CutoffTimeS,
                settings.Turns,
                rays,
                rayTracer.TracedRayCount[0],
                rayTracer.PercentLost));
            builder.Append(string.Format(
                _invariant,
                ",\"image_source_order\":{0},"
                + "\"is_trace_rays\":{1},\"master_seed\":{2},\"ray_tracing_seed\":{3}",
                SimulationSettings.ImageSourceOrder,
                traceRays,
                seed,
                rayTracer.UsedSeed));
            builder.Append(string.Format(
                _invariant,
                ",\"model\":{{\"objects\":{0},\"polygons\":{1},\"diagonal_m\":{2}",
                scene.ObjectCount,
                scene.PolygonCount(),
                diagonalM.ToString("R", _invariant))).Append('}');
            builder.Append(",\"materials\":[")
                .Append(string.Join(
                    ",",
                    materials.Select(m => "{\"name\":" + JsonString(m.Name)
                        + ",\"absorption\":" + FormatVector(m.Absorption)
                        + ",\"scattering\":" + FormatVector(m.Scattering) + "}")))
                .Append(']');
            builder.Append(string.Format(
                _invariant,
                ",\"directional\":{{\"early_window_after_direct_s\":{0:R},"
                + "\"late_bin_s\":{1:R},\"arrival_nside\":{2},\"departure_nside\":{3}}}",
                settings.Directional.EarlyWindowS,
                settings.Directional.LateBinS,
                settings.Directional.ArrivalNside,
                settings.Directional.DepartureNside));
            builder.Append(",\"engine\":").Append(JsonString(EngineInfo()));
            builder.Append(",\"noise_report\":").Append(noise.ToJson());
            string noiseLine = $"S{sourceIndex + 1:00} R{receiverIndex + 1:00} " + noise.OneLine();
            builder.Append(",\"noise_summary\":").Append(JsonString(noiseLine));
            builder.Append(BatchData.Key).Append(batches.ToJson()).Append('}');
            return builder.ToString();
        }
    }
}

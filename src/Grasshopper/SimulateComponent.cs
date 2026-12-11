// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using Grasshopper.Kernel;
using PachyTusk.Engine.Result;

namespace PachyTusk.Grasshopper
{
    public class SimulateComponent : RunButtonComponent
    {
        // -- [GH-46] Construct SIM component metadata ------------------------------------------ --
        // Initializes the Simulation component name, nickname, description, and sub-category.
        public SimulateComponent()
            : base(
                "Simulation",
                "SIM",
                "Run the simulation and save one result (.tusk) per source and receiver pair.",
                Tab.Simulation)
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a07");

        protected override Bitmap Icon => Icons.Get("SIM");

        protected override int RunInput => 5;

        // -- [GH-47] Register SIM component inputs --------------------------------------------- --
        // Registers optional settings, geometry, sources, receivers, output folder, and Run toggle.
        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Settings", "SET", "Settings (SET).", GH_ParamAccess.item);
            p.AddGenericParameter("Geometry", "GEO", "Geometry (GEO).", GH_ParamAccess.list);
            p.AddGenericParameter("Sources", "SRC", "Sources (SRC).", GH_ParamAccess.list);
            p.AddGenericParameter("Receivers", "REC", "Receivers (REC).", GH_ParamAccess.list);
            p.AddTextParameter("Output path", "O", "Folder for the simulation results.", GH_ParamAccess.item);
            AddRun(p, "simulation");
            for (int i = 0; i < 5; i++)
            {
                p[i].Optional = true;
            }
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddTextParameter("Results", "R", "Simulation results (.tusk).", GH_ParamAccess.list);
            p.AddTextParameter("Summary", "S", "Simulation summary.", GH_ParamAccess.item);
        }

        // -- [GH-48] Check missing SIM component inputs ---------------------------------------- --
        // Yields standardized missing-input messages for each disconnected SIM input parameter.
        protected override IEnumerable<string> Missing(IGH_DataAccess dataAccess)
        {
            if (IsInputEmpty(0))
            {
                yield return Messages.Connect("Settings", "Settings", "SET");
            }

            if (IsInputEmpty(1))
            {
                yield return Messages.Connect("Geometry", "Geometry", "GEO");
            }

            if (IsInputEmpty(2))
            {
                yield return Messages.Connect("Sources", "Source", "SRC");
            }

            if (IsInputEmpty(3))
            {
                yield return Messages.Connect("Receivers", "Receiver", "REC");
            }

            if (Folder(dataAccess, 4) == null)
            {
                yield return Messages.Folder;
            }
        }

        // -- [GH-49] Collect and validate SIM inputs ------------------------------------------- --
        // Unwraps settings, merges geometry parts, checks unit system, and numbers positions.
        protected override object Collect(IGH_DataAccess dataAccess)
        {
            if (!Unwrap.Get(dataAccess, 0, out SimulationSettings settings))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, Messages.Connect("Settings", "Settings", "SET"));
                return null;
            }

            List<object> modelObjects = new List<object>();
            dataAccess.GetDataList(1, modelObjects);
            List<ModelData> parts = modelObjects.Select(Unwrap.As<ModelData>).ToList();
            if (!Units.IsMeterUnitSystem)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Geometry: set the Rhino units to meters.");
                return null;
            }

            if (parts.Any(part => part == null))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, Messages.Connect("Geometry", "Geometry", "GEO"));
                return null;
            }

            ModelData merged = ModelMerge.Merge(parts);
            if (merged.Polygons > ModelData.PolygonLimit)
            {
                AddRuntimeMessage(
                    GH_RuntimeMessageLevel.Warning,
                    $"Geometry: {merged.Polygons:N0} polygons in total, over {ModelData.PolygonLimit:N0}.");
            }

            List<NamedPoint> sources = ReadPoints(dataAccess, 2, "S");
            if (sources.Count == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, Messages.Connect("Sources", "Source", "SRC"));
                return null;
            }

            List<NamedPoint> receivers = ReadPoints(dataAccess, 3, "R");
            if (receivers.Count == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, Messages.Connect("Receivers", "Receiver", "REC"));
                return null;
            }

            return new SimulationInput
            {
                Settings = settings,
                Model = merged,
                Sources = sources,
                Receivers = receivers,
                Folder = Folder(dataAccess, 4),
            };
        }

        // -- [GH-50] Run acoustic simulation in background ------------------------------------- --
        // Runs Simulation.Run for all source-receiver pairs and formats result paths and summary.
        protected override object Work(object input, IProgress<string> report, CancellationToken cancel)
        {
            SimulationInput data = (SimulationInput)input;
            SimulationResult result = Simulation.Run(
                data.Model.Model,
                data.Model.Materials,
                data.Sources.Select(point => Units.ToEnginePoint(point.Point)).ToList(),
                data.Receivers.Select(point => Units.ToEnginePoint(point.Point)).ToList(),
                data.Settings,
                data.Folder,
                report,
                cancel);
            string header = data.Model.Summary()
                + Environment.NewLine
                + $"Sources: {string.Join(", ", data.Sources)}"
                + Environment.NewLine
                + $"Receivers: {string.Join(", ", data.Receivers)}";
            return new Tuple<List<string>, string>(
                result.ResultFiles,
                header + Environment.NewLine + result.Summary.TrimEnd());
        }

        // -- [GH-51] Write simulation results to outputs --------------------------------------- --
        // Publishes saved .tusk file paths and the combined simulation summary to SIM outputs.
        protected override void Output(IGH_DataAccess dataAccess, object result)
        {
            if (!(result is Tuple<List<string>, string> output))
            {
                return;
            }

            dataAccess.SetDataList(0, output.Item1);
            dataAccess.SetData(1, output.Item2);
        }

        // -- [GH-52] Number wired source or receiver points ------------------------------------ --
        // Unwraps NamedPoint items and renumbers them sequentially in wired input order.
        private static List<NamedPoint> ReadPoints(IGH_DataAccess dataAccess, int index, string prefix)
        {
            List<object> objects = new List<object>();
            dataAccess.GetDataList(index, objects);
            return objects
                .Select(Unwrap.As<NamedPoint>)
                .Where(point => point != null)
                .Select((point, itemIndex) => new NamedPoint
                {
                    Point = point.Point,
                    Name = $"{prefix}{itemIndex + 1:00}",
                })
                .ToList();
        }

        private sealed class SimulationInput
        {
            public SimulationSettings Settings;
            public ModelData Model;
            public List<NamedPoint> Sources;
            public List<NamedPoint> Receivers;
            public string Folder;
        }
    }
}

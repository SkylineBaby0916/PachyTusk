// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Drawing;
using Grasshopper.Kernel;
using PachyTusk.Engine.Result;

namespace PachyTusk.Grasshopper
{
    public class SettingsComponent : GH_Component
    {
        public SettingsComponent()
            : base("Settings", "SET", "Simulation and environment settings.", Tab.Name, Tab.Simulation)
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a10");

        protected override Bitmap Icon => Icons.Get("SET");

        // -- [GH-44] Register SET component inputs --------------------------------------------- --
        // Registers temperature, humidity, turns, cut-off time, and optional random seed inputs.
        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddNumberParameter("Temperature", "T", "Air temperature in degC (0 to 30).", GH_ParamAccess.item, 20);
            p.AddNumberParameter("Humidity", "H", "Relative humidity in % (10 to 100).", GH_ParamAccess.item, 50);
            string turnsDescription = $"Number of turns, {SimulationSettings.RaysPerTurn} rays each "
                + $"(at least {SimulationSettings.MinimumTurns}).";
            p.AddNumberParameter(
                "Turns",
                "N",
                turnsDescription,
                GH_ParamAccess.item,
                SimulationSettings.MinimumTurns);
            p.AddNumberParameter(
                "Cut-off time",
                "C",
                "Length of the impulse response in s (about 1.5 times the longest expected T30).",
                GH_ParamAccess.item,
                3.0);
            p.AddIntegerParameter(
                "Random seed",
                "S",
                "Random seed (empty = new random run; same number = same result).",
                GH_ParamAccess.item);
            p[4].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Settings", "SET", "Settings (SET).", GH_ParamAccess.item);
        }

        // -- [GH-45] Validate and output simulation settings ----------------------------------- --
        // Validates air conditions, integer turn count, cut-off time, and seed into settings.
        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            double temperatureC = 20;
            double humidityPercent = 50;
            double turns = SimulationSettings.MinimumTurns;
            double cutoffTimeS = 3;
            int seed = 0;
            dataAccess.GetData(0, ref temperatureC);
            dataAccess.GetData(1, ref humidityPercent);
            dataAccess.GetData(2, ref turns);
            dataAccess.GetData(3, ref cutoffTimeS);
            bool hasSeed = dataAccess.GetData(4, ref seed);

            SimulationSettings settings;
            try
            {
                settings = new SimulationSettings
                {
                    TemperatureC = temperatureC,
                    HumidityPercent = humidityPercent,
                };
            }
            catch (ArgumentException error)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
                return;
            }

            if (double.IsInfinity(turns) || turns != Math.Floor(turns))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Turns: must be an integer.");
                return;
            }

            try
            {
                settings.Turns = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, turns));
            }
            catch (ArgumentException error)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, error.Message);
                return;
            }

            if (!(cutoffTimeS > 0))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Cut-off time: must be positive.");
                return;
            }

            settings.CutoffTimeS = cutoffTimeS;
            settings.Seed = hasSeed ? seed : (int?)null;
            dataAccess.SetData(0, settings);
        }
    }
}

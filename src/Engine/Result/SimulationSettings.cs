// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using PachyTusk.Engine.Receiver;

namespace PachyTusk.Engine.Result
{
    public sealed class SimulationSettings
    {
        public const double PressureHpa = 1013.25;
        public const int ImageSourceOrder = 3;
        public const int RaysPerTurn = 80;
        public const int MinimumTurns = 16;
        public const int MaximumTurns = int.MaxValue / RaysPerTurn;

        public double CutoffTimeS = 3.0;
        public int? Seed;
        public DirectionalSettings Directional = new DirectionalSettings();

        private double _temperatureC = 20;
        private double _humidityPercent = 50;
        private int _turns = MinimumTurns;

        // -- [RES-25] Validate air and turn settings ------------------------------------------- --
        // Validates Cramer/ISO 9613-1 air bounds (0..30 degC, 10..100 %) and source turn counts.
        public double TemperatureC
        {
            get => _temperatureC;
            set
            {
                if (!(value >= 0 && value <= 30))
                {
                    throw new ArgumentException("Temperature: must be between 0 and 30 degC.");
                }

                _temperatureC = value;
            }
        }

        public double HumidityPercent
        {
            get => _humidityPercent;
            set
            {
                if (!(value >= 10 && value <= 100))
                {
                    throw new ArgumentException("Humidity: must be between 10 and 100 %.");
                }

                _humidityPercent = value;
            }
        }

        public int Turns
        {
            get => _turns;
            set
            {
                if (value < MinimumTurns)
                {
                    throw new ArgumentException($"Turns: must be at least {MinimumTurns}.");
                }

                if (value > MaximumTurns)
                {
                    throw new ArgumentException($"Turns: must be at most {MaximumTurns:N0}.");
                }

                _turns = value;
            }
        }

        public int Rays => _turns * RaysPerTurn;
    }
}

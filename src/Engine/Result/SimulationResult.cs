// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System.Collections.Generic;

namespace PachyTusk.Engine.Result
{
    public sealed class SimulationResult
    {
        public List<string> ResultFiles = new List<string>();
        public List<NoiseReport> Noise = new List<NoiseReport>();
        public string Summary;
    }
}

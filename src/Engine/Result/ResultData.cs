// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using PachyTusk.Engine.Receiver;

namespace PachyTusk.Engine.Result
{
    public sealed class ResultData
    {
        public double[] SourcePowerW = new double[Bands.Count];
        public List<DeterministicPath> Deterministic = new List<DeterministicPath>();
        public List<Arrival> EarlyArrivals = new List<Arrival>();
        public DirectionalSettings Settings = new DirectionalSettings();
        public double CutoffTimeS = 3.0;
        public int LateBinCount;
        public double[] Late;
        public int RandomSeed = 1;

        // -- [RES-16] Compute 10 m free-field reference energy --------------------------------- --
        // Returns W / (4 pi 100) per band as the flat-transfer-function reference energy at 10 m.
        public double ReferenceEnergy(int band)
        {
            return SourcePowerW[band] / (4 * Math.PI * 100.0);
        }
    }
}

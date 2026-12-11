// PachyTusk. Licensed under the GNU General Public License v3 or later.

namespace PachyTusk.Engine.Receiver
{
    public sealed class DirectionalSettings
    {
        public const int NoiseBatches = 8;

        public double EarlyWindowS = 0.080;
        public double LateBinS = 0.005;
        public int ArrivalNside = 4;
        public int DepartureNside = 1;
        public int NoiseNside = 4;
    }
}

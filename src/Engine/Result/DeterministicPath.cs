// PachyTusk. Licensed under the GNU General Public License v3 or later.

namespace PachyTusk.Engine.Result
{
    public sealed class DeterministicPath
    {
        public double TimeS;
        public double[] Energy = new double[Bands.Count];
        public double ArrivalX;
        public double ArrivalY;
        public double ArrivalZ;
        public double DepartureX;
        public double DepartureY;
        public double DepartureZ;
        public int Order;
    }
}

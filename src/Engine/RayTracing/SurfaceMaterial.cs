// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System.Linq;
using PachyTusk.Engine.Result;

namespace PachyTusk.Engine.RayTracing
{
    public sealed class SurfaceMaterial
    {
        public string Name = string.Empty;
        public double[] Absorption = new double[Bands.Count];
        public double[] Scattering = Enumerable.Repeat(0.1, Bands.Count).ToArray();
    }
}

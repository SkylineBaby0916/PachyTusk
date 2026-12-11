// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Drawing;
using Grasshopper.Kernel;
using PachyTusk.Engine.Result;

namespace PachyTusk.Grasshopper
{
    public class PachyTuskInfo : GH_AssemblyInfo
    {
        // -- [GH-29] Expose plug-in assembly metadata ------------------------------------------ --
        // Returns plug-in identity, description, fixed GUID, author, and application icon.
        public override string Name => "PachyTusk";

        public override string Description =>
            "Directional impulse responses from geometrical acoustics, derived from Pachyderm Acoustic (GPL).";

        public override Guid Id => new Guid("7b0c4a52-3f6e-4d7e-9a35-1f0f6d1c2a01");

        public override string Version => Simulation.ToolVersion;

        public override string AuthorName => "SkylineBaby0916";

        public override string AuthorContact => "https://github.com/SkylineBaby0916/PachyTusk";

        public override Bitmap Icon => Icons.Get("PachyTusk_App");
    }
}

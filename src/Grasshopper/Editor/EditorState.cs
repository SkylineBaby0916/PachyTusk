// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System.Collections.Generic;
using System.Linq;
using PachyTusk.Synthesis;

namespace PachyTusk.Grasshopper.Editor
{
    public sealed class EditorState
    {
        public static readonly string[] PlaneNames = { "XY plane", "XZ plane", "YZ plane" };

        public bool SourceMode;
        public SourceShape Source = new SourceShape();
        public ReceiverShape Receiver = new ReceiverShape();
        public bool[] On = { false, false, false, false, true, false, false, false };
        public int Active = 4;
        public int Selected = -1;
        public int SelectedChannel;
        public double ViewYawDeg = -35;
        public double ViewPitchDeg = 22;
        public int Plane;
        public bool MapAllChannels;
        public OutputLayout Layout;

        public IEnumerable<int> ActiveBands =>
            Enumerable.Range(0, Engine.Result.Bands.Count).Where(band => On[band]);

        // -- [EDT-34] Refresh receiver channel layout state ------------------------------------ --
        // Recomputes the receiver output layout and clamps the selected channel index if needed.
        public void UpdateLayout()
        {
            Layout = Receiver.Layout();
            if (SelectedChannel >= Layout.Channels.Count)
            {
                SelectedChannel = 0;
            }
        }
    }
}

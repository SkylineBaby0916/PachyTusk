// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Linq;

namespace PachyTusk.Synthesis
{
    public sealed class OutputLayout
    {
        // -- [SYN-28] Construct multi-channel output layout ------------------------------------ --
        // Stores a non-empty ordered list of output channels for directional synthesis.
        public OutputLayout(IEnumerable<Channel> channels)
        {
            Channels = channels.ToList();
            if (Channels.Count == 0)
            {
                throw new ArgumentException("A layout needs at least one channel.");
            }
        }

        public IReadOnlyList<Channel> Channels { get; }

        // -- [SYN-29] Build layout from spherical divisions ------------------------------------ --
        // Generates output channels on the horizontal x vertical spherical grid in local frame.
        public static OutputLayout Divisions(int horizontal, int vertical)
        {
            return new OutputLayout(
                Directions.Grid(horizontal, vertical)
                    .Select(angles => Channel.FromAngles(
                        Channel.GridName(angles[0], angles[1]),
                        angles[0],
                        angles[1])));
        }

        // -- [SYN-30] Rotate output channels into world frame ---------------------------------- --
        // Transforms every channel pointing vector by the receiver orientation keeping names.
        public OutputLayout Rotated(Orientation orientation)
        {
            return new OutputLayout(Channels.Select(channel =>
            {
                orientation.ToWorld(channel.X, channel.Y, channel.Z, out double x, out double y, out double z);
                return new Channel(channel.Name, x, y, z);
            }));
        }
    }
}

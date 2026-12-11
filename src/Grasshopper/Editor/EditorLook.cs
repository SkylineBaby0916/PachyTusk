// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using Eto.Drawing;

namespace PachyTusk.Grasshopper.Editor
{
    internal static class EditorLook
    {
        public const double TopDb = 10;
        public const double BottomDb = -40;

        public static readonly Color[] BandColors =
        {
            FromHex(0xE52B2B),
            FromHex(0xF2711C),
            FromHex(0xE0A800),
            FromHex(0x21BA45),
            FromHex(0x00B5AD),
            FromHex(0x1677FF),
            FromHex(0x5B3DF5),
            FromHex(0xD61F9A),
        };

        public static readonly Color Ink = FromHex(0x1D262B);
        public static readonly Color Muted = FromHex(0x6B777D);
        public static readonly Color Faint = FromHex(0xA9B3B8);
        public static readonly Color Grid = FromHex(0xC9D2D6);
        public static readonly Color Panel = Colors.White;
        public static readonly Color Accent = FromHex(0x1B6EC2);
        public static readonly Color Window = FromHex(0xF7F8FA);
        public static readonly Color Frame = FromHex(0xDCE2E6);
        public static readonly Color Divider = FromHex(0xD5DCE0);
        public static readonly Color Off = FromHex(0xF3F5F7);
        public static readonly Color Edge = FromHex(0xCFD6DC);
        public static readonly Color Hover = FromHex(0x52B83A);
        public static readonly Color Pick = FromHex(0x66C84D);
        public static readonly Color AxisX = FromHex(0xD64545);
        public static readonly Color AxisY = FromHex(0x3F9D4A);
        public static readonly Color AxisZ = FromHex(0x2F7FD1);

        private static readonly (double Position, Color Color)[] _heatStops =
        {
            (0, FromHex(0x143466)),
            (0.35, FromHex(0x1B6EC2)),
            (0.65, FromHex(0x8E35B8)),
            (0.85, FromHex(0xD6362C)),
            (1, FromHex(0xF5A623)),
        };

        public static Font SmallFont => SystemFonts.Default(8);

        public static float RadiusFraction(double valueDb)
        {
            return (float)Math.Max(0.02, (valueDb - BottomDb) / (TopDb - BottomDb));
        }

        public static double LevelDbAt(double along)
        {
            return DecibelScale.RoundHalf(DecibelScale.Clamp(BottomDb + (TopDb - BottomDb) * along));
        }

        public static Color FromHex(int rgb)
        {
            return Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        }

        public static Color WithAlpha(Color color, double alpha)
        {
            return Color.FromArgb(color.Rb, color.Gb, color.Bb, (int)Math.Round(255 * Math.Max(0, Math.Min(1, alpha))));
        }

        public static Color BlendOver(Color under, Color color, double alpha)
        {
            return Color.FromArgb(
                MixChannel(under.Rb, color.Rb, alpha),
                MixChannel(under.Gb, color.Gb, alpha),
                MixChannel(under.Bb, color.Bb, alpha));
        }

        public static Color Tint(Color color, double alpha)
        {
            return BlendOver(Panel, color, alpha);
        }

        // -- [EDT-33] Interpolate heat map color stop ------------------------------------------ --
        // Maps a normalized [0, 1] level across the five-stop heat color palette.
        public static Color Heat(double position)
        {
            position = Math.Max(0, Math.Min(1, position));
            int index = 0;
            while (index < _heatStops.Length - 2 && position > _heatStops[index + 1].Position)
            {
                index++;
            }

            double span = _heatStops[index + 1].Position - _heatStops[index].Position;
            return BlendOver(
                _heatStops[index].Color,
                _heatStops[index + 1].Color,
                (position - _heatStops[index].Position) / span);
        }

        public static double HeatRatio(double valueDb)
        {
            return (valueDb - BottomDb) / (TopDb - BottomDb);
        }

        public static void DrawDot(Graphics graphics, Color color, float x, float y, float radius)
        {
            graphics.FillEllipse(color, x - radius, y - radius, 2 * radius, 2 * radius);
            graphics.DrawEllipse(new Pen(Panel, 1.4f), x - radius, y - radius, 2 * radius, 2 * radius);
        }

        private static int MixChannel(int first, int second, double weight)
        {
            return (int)Math.Round(first + (second - first) * weight);
        }
    }
}

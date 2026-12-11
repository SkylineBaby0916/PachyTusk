// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Linq;
using Eto.Drawing;
using PachyTusk.Synthesis;

namespace PachyTusk.Grasshopper.Editor
{
    public sealed class MapView
    {
        public const float Left = 38;
        public const float Top = 8;
        public const float Bottom = 22;
        public const float Right = 52;

        private const int GridWidth = 180;
        private const int GridHeight = 90;
        private const float BarGap = 8;
        private const float BarWidth = 10;

        private readonly EditorState _state;
        private float _mapX;
        private float _mapY;
        private float _mapWidth;
        private float _mapHeight;

        public MapView(EditorState state)
        {
            _state = state;
        }

        // -- [EDT-38] Draw azimuth-elevation heat map ------------------------------------------ --
        // Renders the 2 deg heat map, coordinate grid, color bar, and clickable point markers.
        public void Draw(Graphics graphics, float width, float height)
        {
            UpdateFrame(width, height);
            graphics.FillRectangle(EditorLook.Panel, 0, 0, width, height);

            double[] values = new double[GridWidth * GridHeight];
            int band = _state.Active;
            OutputLayout layout = _state.Layout;
            double[] gainByCosine = null;
            if (!_state.SourceMode && _state.MapAllChannels)
            {
                gainByCosine = Enumerable.Range(0, 2001)
                    .Select(k => Math.Pow(
                        10,
                        _state.Receiver.Value(band, Math.Acos(k / 1000.0 - 1) / EditorGeometry.DegToRad) / 10))
                    .ToArray();
            }

            for (int j = 0; j < GridHeight; j++)
            {
                for (int i = 0; i < GridWidth; i++)
                {
                    double azimuthDeg = 180 - (i + 0.5) * 2;
                    double elevationDeg = 90 - (j + 0.5) * 2;
                    double levelDb;
                    if (_state.SourceMode)
                    {
                        levelDb = _state.Source.Value(band, azimuthDeg, elevationDeg);
                    }
                    else if (_state.MapAllChannels)
                    {
                        double[] vector = EditorGeometry.Direction(azimuthDeg, elevationDeg);
                        double totalGain = 0;
                        foreach (Channel channel in layout.Channels)
                        {
                            double dot = vector[0] * channel.X + vector[1] * channel.Y + vector[2] * channel.Z;
                            double scaled = (dot + 1) * 1000;
                            int index = Math.Max(0, Math.Min(1999, (int)scaled));
                            double slope = gainByCosine[index + 1] - gainByCosine[index];
                            totalGain += gainByCosine[index] + slope * (scaled - index);
                        }

                        levelDb = 10 * Math.Log10(totalGain);
                    }
                    else
                    {
                        Channel channel = layout.Channels[Math.Min(_state.SelectedChannel, layout.Channels.Count - 1)];
                        levelDb = _state.Receiver.Value(
                            band,
                            EditorGeometry.AngleDeg(
                                EditorGeometry.Direction(azimuthDeg, elevationDeg),
                                new[] { channel.X, channel.Y, channel.Z }));
                    }

                    values[j * GridWidth + i] = levelDb;
                }
            }

            bool isRelative = !_state.SourceMode && _state.MapAllChannels;
            double shiftDb = isRelative ? EditorLook.TopDb - values.Max() : 0;
            using (Bitmap bitmap = new Bitmap(GridWidth, GridHeight, PixelFormat.Format32bppRgb))
            {
                using (BitmapData data = bitmap.Lock())
                {
                    for (int k = 0; k < values.Length; k++)
                    {
                        data.SetPixel(
                            k % GridWidth,
                            k / GridWidth,
                            EditorLook.Heat(EditorLook.HeatRatio(values[k] + shiftDb)));
                    }
                }

                graphics.ImageInterpolation = ImageInterpolation.High;
                graphics.DrawImage(bitmap, _mapX, _mapY, _mapWidth, _mapHeight);
            }

            graphics.AntiAlias = true;
            Pen gridPen = new Pen(EditorLook.WithAlpha(Colors.White, 0.28), 1);
            for (int az = 45; az < 360; az += 45)
            {
                if (az != 180)
                {
                    (float X, float Y) point = ToMapPoint(az, 0);
                    graphics.DrawLine(gridPen, point.X, _mapY, point.X, _mapY + _mapHeight);
                }
            }

            for (int el = -45; el <= 45; el += 45)
            {
                (float X, float Y) point = ToMapPoint(0, el);
                graphics.DrawLine(gridPen, _mapX, point.Y, _mapX + _mapWidth, point.Y);
            }

            Font font = EditorLook.SmallFont;
            int[] azimuthLabels = { 180, 90, 0, 270, 180 };
            for (int k = 0; k < azimuthLabels.Length; k++)
            {
                string text = FormatAngleDeg(azimuthLabels[k], false);
                SizeF size = graphics.MeasureString(font, text);
                graphics.DrawText(
                    font,
                    EditorLook.Muted,
                    _mapX + _mapWidth * k / 4f - size.Width / 2,
                    _mapY + _mapHeight + 4,
                    text);
            }

            foreach (int el in new[] { 90, 45, 0, -45, -90 })
            {
                string text = FormatAngleDeg(el, true);
                SizeF size = graphics.MeasureString(font, text);
                graphics.DrawText(
                    font,
                    EditorLook.Muted,
                    _mapX - 4 - size.Width,
                    ToMapPoint(0, el).Y - size.Height / 2,
                    text);
            }

            float barX = _mapX + _mapWidth + BarGap;
            graphics.AntiAlias = false;
            for (int k = 0; k < (int)Math.Ceiling(_mapHeight); k++)
            {
                graphics.FillRectangle(
                    EditorLook.Heat(1 - (k + 0.5) / _mapHeight),
                    barX,
                    _mapY + k,
                    BarWidth,
                    Math.Min(1, _mapHeight - k));
            }

            graphics.AntiAlias = true;
            graphics.DrawRectangle(
                new Pen(EditorLook.Frame, 1),
                barX - 0.5f,
                _mapY - 0.5f,
                BarWidth + 1,
                _mapHeight + 1);
            foreach (int db in new[] { 10, 0, -20, -40 })
            {
                string text = isRelative ? (db == 10 ? "max" : (db - 10).ToString()) : db.ToString("+0;-0;0");
                SizeF size = graphics.MeasureString(font, text);
                float labelY = _mapY
                    + _mapHeight * (float)((EditorLook.TopDb - db) / (EditorLook.TopDb - EditorLook.BottomDb))
                    - size.Height / 2;
                graphics.DrawText(font, EditorLook.Muted, barX + BarWidth + 4, labelY, text);
            }

            graphics.DrawText(font, EditorLook.Muted, barX + BarWidth + 4, _mapY + _mapHeight + 4, "dB");

            Pen darkPen = new Pen(EditorLook.WithAlpha(EditorLook.Ink, 0.85), 1);
            void DrawMarker(float x, float y, bool isSelected, float radius)
            {
                if (isSelected)
                {
                    radius += 1.5f;
                }

                graphics.FillEllipse(
                    isSelected ? EditorLook.Pick : Colors.White,
                    x - radius,
                    y - radius,
                    2 * radius,
                    2 * radius);
                graphics.DrawEllipse(
                    isSelected ? new Pen(EditorLook.Ink, 1.4f) : darkPen,
                    x - radius,
                    y - radius,
                    2 * radius,
                    2 * radius);
            }

            if (_state.SourceMode)
            {
                List<GridPoint> points = _state.Source.Points();
                for (int i = 0; i < points.Count; i++)
                {
                    (float X, float Y) point = ToMapPoint(points[i].AzimuthDeg, points[i].ElevationDeg);
                    DrawMarker(point.X, point.Y, i == _state.Selected, 2.6f);
                }
            }
            else
            {
                for (int i = 0; i < layout.Channels.Count; i++)
                {
                    Channel channel = layout.Channels[i];
                    (float X, float Y) point = ToMapPoint(channel.AzimuthDeg, channel.ElevationDeg);
                    DrawMarker(point.X, point.Y, i == _state.SelectedChannel, 3.5f);
                    if (layout.Channels.Count > 40)
                    {
                        continue;
                    }

                    string text = (i + 1).ToString();
                    SizeF size = graphics.MeasureString(font, text);
                    float labelX = Math.Max(_mapX + 2, Math.Min(_mapX + _mapWidth - size.Width - 4, point.X + 6));
                    float labelY = Math.Max(
                        _mapY + 2,
                        Math.Min(_mapY + _mapHeight - size.Height - 2, point.Y - size.Height - 3));
                    graphics.FillPath(
                        EditorLook.WithAlpha(EditorLook.Ink, 0.55),
                        GraphicsPath.GetRoundRect(new RectangleF(labelX - 2, labelY, size.Width + 4, size.Height), 3));
                    graphics.DrawText(font, Colors.White, labelX, labelY, text);
                }
            }
        }

        // -- [EDT-39] Pick nearest point or channel on map ------------------------------------- --
        // Returns the index of the closest source grid point or receiver channel within 16 units.
        public int Pick(float x, float y, float width, float height)
        {
            UpdateFrame(width, height);
            List<(double AzimuthDeg, double ElevationDeg)> coordinates = _state.SourceMode
                ? _state.Source.Points().Select(point => (point.AzimuthDeg, point.ElevationDeg)).ToList()
                : _state.Layout.Channels.Select(channel => (channel.AzimuthDeg, channel.ElevationDeg)).ToList();
            int best = -1;
            double bestDistance = 16;
            for (int i = 0; i < coordinates.Count; i++)
            {
                (float X, float Y) point = ToMapPoint(coordinates[i].AzimuthDeg, coordinates[i].ElevationDeg);
                double distance = Math.Sqrt((point.X - x) * (point.X - x) + (point.Y - y) * (point.Y - y));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return best;
        }

        private static string FormatAngleDeg(int value, bool includeSign)
        {
            return (includeSign && value > 0 ? "+" : string.Empty) + value + "\u00B0";
        }

        private void UpdateFrame(float width, float height)
        {
            _mapX = Left;
            _mapY = Top;
            _mapWidth = width - Left - Right;
            _mapHeight = height - Top - Bottom;
        }

        private (float X, float Y) ToMapPoint(double azimuthDeg, double elevationDeg)
        {
            double wrappedAzimuth = ((azimuthDeg % 360) + 540) % 360 - 180;
            return (
                _mapX + _mapWidth * (float)(0.5 - wrappedAzimuth / 360),
                _mapY + _mapHeight * (float)(0.5 - elevationDeg / 180));
        }
    }
}

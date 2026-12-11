// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Linq;
using Eto.Drawing;

namespace PachyTusk.Grasshopper.Editor
{
    public sealed class PlaneView
    {
        private static readonly double[][] _axes =
        {
            new double[] { 1, 0, 0 },
            new double[] { 0, 1, 0 },
            new double[] { 0, 0, 1 },
        };

        private static readonly string[] _axisNames = { "X", "Y", "Z" };

        private static readonly int[][] _planeAxes =
        {
            new[] { 0, 1, 2 },
            new[] { 0, 2, 1 },
            new[] { 1, 2, 0 },
        };

        public readonly List<(int Index, float X, float Y, float UnitX, float UnitY)> Hits =
            new List<(int, float, float, float, float)>();

        private readonly EditorState _state;
        private float _radius;
        private float _originX;
        private float _originY;

        public PlaneView(EditorState state)
        {
            _state = state;
        }

        // -- [EDT-40] Draw 2D section or polar plane view -------------------------------------- --
        // Draws polar dB grid, overlaid band curves, and draggable control points on the plane.
        public void Draw(Graphics graphics, float width, float height)
        {
            graphics.AntiAlias = true;
            graphics.FillRectangle(EditorLook.Panel, 0, 0, width, height);
            _radius = Math.Min(width, height) * 0.4f;
            _originX = width / 2;
            _originY = height / 2;

            for (double db = EditorLook.TopDb; db >= EditorLook.BottomDb; db -= 10)
            {
                float ringRadius = _radius * EditorLook.RadiusFraction(db);
                graphics.DrawEllipse(
                    new Pen(db == 0 ? EditorLook.Muted : EditorLook.Grid, 1),
                    _originX - ringRadius,
                    _originY - ringRadius,
                    2 * ringRadius,
                    2 * ringRadius);
                if (db > EditorLook.BottomDb)
                {
                    graphics.DrawText(
                        EditorLook.SmallFont,
                        EditorLook.Muted,
                        _originX + 3,
                        _originY - ringRadius + 1,
                        db.ToString("+0;-0;0"));
                }
            }

            Pen gridPen = new Pen(EditorLook.Grid, 1);
            for (int angle = 0; angle < 360; angle += 30)
            {
                graphics.DrawLine(
                    gridPen,
                    _originX,
                    _originY,
                    _originX + _radius * (float)Math.Cos(angle * EditorGeometry.DegToRad),
                    _originY - _radius * (float)Math.Sin(angle * EditorGeometry.DegToRad));
            }

            int[] activeAxes = ActiveAxes;
            string horizontalAxis = _axisNames[activeAxes[0]];
            string verticalAxis = _axisNames[activeAxes[1]];
            graphics.DrawText(
                EditorLook.SmallFont,
                EditorLook.Muted,
                _originX + _radius + 4,
                _originY - 6,
                $"+{horizontalAxis}");
            graphics.DrawText(
                EditorLook.SmallFont,
                EditorLook.Muted,
                _originX - _radius - 18,
                _originY - 6,
                $"-{horizontalAxis}");
            graphics.DrawText(
                EditorLook.SmallFont,
                EditorLook.Muted,
                _originX - 8,
                _originY - _radius - 16,
                $"+{verticalAxis}");
            graphics.DrawText(
                EditorLook.SmallFont,
                EditorLook.Muted,
                _originX - 8,
                _originY + _radius + 2,
                $"-{verticalAxis}");

            void DrawCurve(int band, double alpha, float strokeWidth)
            {
                List<PointF> points = new List<PointF>();
                for (int angle = 0; angle <= 360; angle += 2)
                {
                    float r = _radius * EditorLook.RadiusFraction(ValueAt(band, angle));
                    points.Add(new PointF(
                        _originX + r * (float)Math.Cos(angle * EditorGeometry.DegToRad),
                        _originY - r * (float)Math.Sin(angle * EditorGeometry.DegToRad)));
                }

                Pen curvePen = new Pen(EditorLook.WithAlpha(EditorLook.BandColors[band], alpha), strokeWidth);
                graphics.DrawLines(curvePen, points);
            }

            foreach (int band in _state.ActiveBands.Where(band => band != _state.Active))
            {
                DrawCurve(band, 0.6, 1.2f);
            }

            DrawCurve(_state.Active, 1, 2.2f);
            Hits.Clear();

            if (_state.SourceMode)
            {
                List<GridPoint> gridPoints = _state.Source.Points();
                double[] normal = _axes[activeAxes[2]];
                for (int i = 0; i < gridPoints.Count; i++)
                {
                    double[] vector = EditorGeometry.Direction(gridPoints[i].AzimuthDeg, gridPoints[i].ElevationDeg);
                    if (Math.Abs(EditorGeometry.Dot(vector, normal)) > 1e-9)
                    {
                        continue;
                    }

                    double angleDeg = Math.Atan2(
                        EditorGeometry.Dot(vector, _axes[activeAxes[1]]),
                        EditorGeometry.Dot(vector, _axes[activeAxes[0]])) / EditorGeometry.DegToRad;
                    AddHit(graphics, i, angleDeg, _state.Source.PointsDb[_state.Active][i]);
                }
            }
            else
            {
                double[] angles = _state.Receiver.Angles();
                for (int k = 0; k < angles.Length; k++)
                {
                    AddHit(graphics, k, 90 - angles[k], _state.Receiver.PolarDb[_state.Active][k]);
                }
            }
        }

        // -- [EDT-41] Pick nearest draggable control point ------------------------------------- --
        // Finds the nearest plane control point within 14 display units of the pointer location.
        public int Pick(float x, float y)
        {
            int best = -1;
            double bestDistance = 14;
            foreach ((int index, float hx, float hy, float _, float _) in Hits)
            {
                double distance = Math.Sqrt((hx - x) * (hx - x) + (hy - y) * (hy - y));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = index;
                }
            }

            return best;
        }

        public double DragDb(int index, float x, float y)
        {
            (int Index, float X, float Y, float UnitX, float UnitY) hit = Hits.First(item => item.Index == index);
            return EditorLook.LevelDbAt(((x - _originX) * hit.UnitX + (y - _originY) * hit.UnitY) / _radius);
        }

        private int[] ActiveAxes => _planeAxes[_state.SourceMode ? _state.Plane : 0];

        // -- [EDT-42] Compute 3D direction in active plane ------------------------------------- --
        // Converts a 2D polar screen angle in degrees into a unit 3D vector in the active plane.
        private double[] DirectionAt(double angleDeg)
        {
            double[] basis1 = _axes[ActiveAxes[0]];
            double[] basis2 = _axes[ActiveAxes[1]];
            double cos = Math.Cos(angleDeg * EditorGeometry.DegToRad);
            double sin = Math.Sin(angleDeg * EditorGeometry.DegToRad);
            return new[]
            {
                basis1[0] * cos + basis2[0] * sin,
                basis1[1] * cos + basis2[1] * sin,
                basis1[2] * cos + basis2[2] * sin,
            };
        }

        private double ValueAt(int band, double angleDeg)
        {
            double[] vector = DirectionAt(angleDeg);
            return _state.SourceMode
                ? _state.Source.Value(band, EditorGeometry.AzimuthDeg(vector), EditorGeometry.ElevationDeg(vector))
                : _state.Receiver.Value(band, EditorGeometry.AngleDeg(vector, EditorGeometry.MainAxis));
        }

        // -- [EDT-43] Record and draw plane control point -------------------------------------- --
        // Projects one editable polar value onto the plane canvas, stores its hit, and draws dot.
        private void AddHit(Graphics graphics, int index, double angleDeg, double valueDb)
        {
            float unitX = (float)Math.Cos(angleDeg * EditorGeometry.DegToRad);
            float unitY = -(float)Math.Sin(angleDeg * EditorGeometry.DegToRad);
            float radius = _radius * EditorLook.RadiusFraction(valueDb);
            float x = _originX + radius * unitX;
            float y = _originY + radius * unitY;
            Hits.Add((index, x, y, unitX, unitY));
            EditorLook.DrawDot(
                graphics,
                index == _state.Selected ? EditorLook.Ink : EditorLook.BandColors[_state.Active],
                x,
                y,
                index == _state.Selected ? 6 : 4.5f);
        }
    }
}

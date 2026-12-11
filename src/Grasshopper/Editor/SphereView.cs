// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Linq;
using Eto.Drawing;
using PachyTusk.Synthesis;

namespace PachyTusk.Grasshopper.Editor
{
    public sealed class SphereView
    {
        private const double ActiveAlpha = 0.95;
        private const double OtherAlpha = 0.5;
        private const float ActiveWidth = 1.4f;
        private const float OtherWidth = 0.9f;

        public static readonly (string Name, double YawDeg, double PitchDeg)[] Views =
        {
            ("Oblique", -35, 22),
            ("XY plane", 0, 90),
            ("YZ plane", -90, 0),
            ("XZ plane", 0, 0),
        };

        public readonly List<(int Index, float X, float Y, double Z)> Nodes =
            new List<(int, float, float, double)>();

        private readonly EditorState _state;
        private float _radius;
        private float _originX;
        private float _originY;

        public SphereView(EditorState state)
        {
            _state = state;
        }

        public (float X, float Y, double Z) Project(double[] vector)
        {
            double[] rotated = RotateToView(vector);
            return (_originX + (float)rotated[0] * _radius, _originY - (float)rotated[2] * _radius, rotated[1]);
        }

        // -- [EDT-62] Draw 3D directivity sphere view ------------------------------------------ --
        // Renders the reference graticule, world axes, and active source balloon or receiver lobe.
        public void Draw(Graphics graphics, float width, float height)
        {
            graphics.AntiAlias = true;
            graphics.FillRectangle(EditorLook.Panel, 0, 0, width, height);
            _radius = Math.Min(width, height) * 0.4f;
            _originX = width / 2;
            _originY = height / 2;
            double referenceRadius = EditorLook.RadiusFraction(0);
            for (int el = -60; el <= 60; el += 30)
            {
                List<(float, float, double)> points = new List<(float, float, double)>();
                for (int az = 0; az <= 360; az += 6)
                {
                    points.Add(Project(Scale(EditorGeometry.Direction(az, el), referenceRadius)));
                }

                DrawPolyline(graphics, points, EditorLook.Grid, el == 0 ? 0.9 : 0.55, 1);
            }

            for (int az = 0; az < 180; az += 30)
            {
                List<(float, float, double)> points = new List<(float, float, double)>();
                for (int theta = 0; theta <= 360; theta += 6)
                {
                    points.Add(Project(Scale(EditorGeometry.Direction(az, theta), referenceRadius)));
                }

                DrawPolyline(graphics, points, EditorLook.Grid, 0.45, 1);
            }

            (double[] Vector, Color Color, string Label)[] axes =
            {
                (new[] { 1.15, 0, 0 }, EditorLook.AxisX, "+X"),
                (new[] { 0, 1.15, 0 }, EditorLook.AxisY, "+Y"),
                (new[] { 0, 0, 1.15 }, EditorLook.AxisZ, "+Z"),
            };
            foreach ((double[] vector, Color color, string label) in axes)
            {
                (float X, float Y, double Z) origin = Project(new double[3]);
                (float X, float Y, double Z) tip = Project(vector);
                graphics.DrawLine(new Pen(EditorLook.WithAlpha(color, 0.9), 2), origin.X, origin.Y, tip.X, tip.Y);
                graphics.DrawText(EditorLook.SmallFont, color, tip.X + 4, tip.Y - 14, label);
            }

            if (_state.SourceMode)
            {
                DrawBalloon(graphics);
            }
            else
            {
                DrawReceiver(graphics);
            }
        }

        // -- [EDT-63] Pick nearest node on sphere view ----------------------------------------- --
        // Finds the closest projected sphere node within 16 display units, penalizing back nodes.
        public int Pick(float x, float y)
        {
            int best = -1;
            double bestDistance = 16;
            foreach ((int index, float nx, float ny, double nz) in Nodes)
            {
                double distance = Math.Sqrt((nx - x) * (nx - x) + (ny - y) * (ny - y)) + (nz > 0 ? 6 : 0);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = index;
                }
            }

            return best;
        }

        private static double[] Scale(double[] vector, double factor)
        {
            return new[] { vector[0] * factor, vector[1] * factor, vector[2] * factor };
        }

        // -- [EDT-64] Draw depth-faded 3D polyline --------------------------------------------- --
        // Renders line segments on the sphere canvas with reduced opacity for back-facing arcs.
        private static void DrawPolyline(
            Graphics graphics,
            IList<(float X, float Y, double Z)> points,
            Color color,
            double alpha,
            float width)
        {
            for (int i = 0; i < points.Count - 1; i++)
            {
                bool isBack = (points[i].Z + points[i + 1].Z) / 2 > 0;
                graphics.DrawLine(
                    new Pen(EditorLook.WithAlpha(color, alpha * (isBack ? 0.4 : 1)), width),
                    points[i].X,
                    points[i].Y,
                    points[i + 1].X,
                    points[i + 1].Y);
            }
        }

        // -- [EDT-65] Compute 3D receiver lobe point ------------------------------------------- --
        // Evaluates a point on an axisymmetric receiver lobe at polar angle theta and roll psi.
        private static double[] LobePoint(
            double[] axis,
            double[] basis1,
            double[] basis2,
            double thetaDeg,
            double psiDeg,
            double radius)
        {
            double sinTheta = Math.Sin(thetaDeg * EditorGeometry.DegToRad) * radius;
            double cosTheta = Math.Cos(thetaDeg * EditorGeometry.DegToRad) * radius;
            double cosPsi = Math.Cos(psiDeg * EditorGeometry.DegToRad);
            double sinPsi = Math.Sin(psiDeg * EditorGeometry.DegToRad);
            return new[]
            {
                axis[0] * cosTheta + (basis1[0] * cosPsi + basis2[0] * sinPsi) * sinTheta,
                axis[1] * cosTheta + (basis1[1] * cosPsi + basis2[1] * sinPsi) * sinTheta,
                axis[2] * cosTheta + (basis1[2] * cosPsi + basis2[2] * sinPsi) * sinTheta,
            };
        }

        // -- [EDT-66] Rotate vector into sphere camera view ------------------------------------ --
        // Applies current view yaw and pitch rotations to map a world vector into camera space.
        private double[] RotateToView(double[] vector)
        {
            double yawRad = _state.ViewYawDeg * EditorGeometry.DegToRad;
            double pitchRad = _state.ViewPitchDeg * EditorGeometry.DegToRad;
            double x1 = vector[0] * Math.Cos(yawRad) - vector[1] * Math.Sin(yawRad);
            double y1 = vector[0] * Math.Sin(yawRad) + vector[1] * Math.Cos(yawRad);
            double z1 = vector[2];
            return new[]
            {
                x1,
                y1 * Math.Cos(pitchRad) - z1 * Math.Sin(pitchRad),
                y1 * Math.Sin(pitchRad) + z1 * Math.Cos(pitchRad),
            };
        }

        private (float X, float Y, double Z) BalloonPoint(int band, double azimuthDeg, double elevationDeg)
        {
            return Project(Scale(
                EditorGeometry.Direction(azimuthDeg, elevationDeg),
                EditorLook.RadiusFraction(_state.Source.Value(band, azimuthDeg, elevationDeg))));
        }

        // -- [EDT-67] Draw wireframe rings for source balloon ---------------------------------- --
        // Traces elevation rings every 15 deg and meridians every 30 deg for one source band.
        private void DrawBalloonLines(Graphics graphics, int band, double alpha, float width)
        {
            Color color = EditorLook.BandColors[band];
            for (int el = -75; el <= 75; el += 15)
            {
                List<(float, float, double)> points = new List<(float, float, double)>();
                for (int az = 0; az <= 360; az += 5)
                {
                    points.Add(BalloonPoint(band, az, el));
                }

                DrawPolyline(graphics, points, color, alpha, width);
            }

            for (int az = 0; az < 360; az += 30)
            {
                List<(float, float, double)> points = new List<(float, float, double)>();
                for (int el = -90; el <= 90; el += 5)
                {
                    points.Add(BalloonPoint(band, az, el));
                }

                DrawPolyline(graphics, points, color, alpha, width);
            }
        }

        // -- [EDT-68] Draw source balloon and grid nodes --------------------------------------- --
        // Renders all enabled source band balloons, main axis dash, and clickable grid dots.
        private void DrawBalloon(Graphics graphics)
        {
            SourceShape source = _state.Source;
            int active = _state.Active;
            foreach (int band in _state.ActiveBands.Where(band => band != active))
            {
                DrawBalloonLines(graphics, band, OtherAlpha, OtherWidth);
            }

            DrawBalloonLines(graphics, active, ActiveAlpha, ActiveWidth);
            (float X, float Y, double Z) origin = Project(new double[3]);
            (float X, float Y, double Z) axisTip = Project(Scale(EditorGeometry.MainAxis, 1.05));
            graphics.DrawLine(
                new Pen(EditorLook.Ink, 2) { DashStyle = DashStyles.Dash },
                origin.X,
                origin.Y,
                axisTip.X,
                axisTip.Y);

            Nodes.Clear();
            List<GridPoint> points = source.Points();
            for (int i = 0; i < points.Count; i++)
            {
                (float X, float Y, double Z) projected = Project(Scale(
                    EditorGeometry.Direction(points[i].AzimuthDeg, points[i].ElevationDeg),
                    EditorLook.RadiusFraction(source.PointsDb[active][i])));
                Nodes.Add((i, projected.X, projected.Y, projected.Z));
                bool isSelected = i == _state.Selected;
                float radius = isSelected ? 6 : 3.6f;
                Color dotColor = isSelected ? EditorLook.Ink : EditorLook.BandColors[active];
                graphics.FillEllipse(
                    EditorLook.WithAlpha(dotColor, projected.Z > 0 ? 0.45 : 1),
                    projected.X - radius,
                    projected.Y - radius,
                    2 * radius,
                    2 * radius);
            }
        }

        // -- [EDT-69] Draw wireframe lobe for receiver channel --------------------------------- --
        // Draws axisymmetric polar-pattern rings and meridians around a channel pointing vector.
        private void DrawLobe(Graphics graphics, double[] axis, int band, double alpha, float width)
        {
            double[] reference = Math.Abs(axis[2]) < 0.9 ? new double[] { 0, 0, 1 } : new double[] { 1, 0, 0 };
            double[] basis1 = EditorGeometry.Normalize(EditorGeometry.Cross(axis, reference));
            double[] basis2 = EditorGeometry.Cross(axis, basis1);
            Color color = EditorLook.BandColors[band];
            double RadiusAt(double thetaDeg) => EditorLook.RadiusFraction(_state.Receiver.Value(band, thetaDeg));

            for (int theta = 15; theta < 180; theta += 15)
            {
                List<(float, float, double)> points = new List<(float, float, double)>();
                for (int psi = 0; psi <= 360; psi += 10)
                {
                    points.Add(Project(LobePoint(axis, basis1, basis2, theta, psi, RadiusAt(theta))));
                }

                DrawPolyline(graphics, points, color, alpha, width);
            }

            for (int psi = 0; psi < 360; psi += 30)
            {
                List<(float, float, double)> points = new List<(float, float, double)>();
                for (int theta = 0; theta <= 180; theta += 5)
                {
                    points.Add(Project(LobePoint(axis, basis1, basis2, theta, psi, RadiusAt(theta))));
                }

                DrawPolyline(graphics, points, color, alpha, width);
            }
        }

        // -- [EDT-70] Draw receiver channels and active lobe ----------------------------------- --
        // Renders the selected channel's band lobes and clickable channel markers on the sphere.
        private void DrawReceiver(Graphics graphics)
        {
            Nodes.Clear();
            IReadOnlyList<Channel> channels = _state.Layout.Channels;
            if (_state.SelectedChannel < channels.Count)
            {
                Channel selected = channels[_state.SelectedChannel];
                double[] axis = { selected.X, selected.Y, selected.Z };
                foreach (int band in _state.ActiveBands.Where(band => band != _state.Active))
                {
                    DrawLobe(graphics, axis, band, OtherAlpha, OtherWidth);
                }

                DrawLobe(graphics, axis, _state.Active, ActiveAlpha, ActiveWidth);
            }

            for (int i = 0; i < channels.Count; i++)
            {
                (float X, float Y, double Z) projected = Project(new[] { channels[i].X, channels[i].Y, channels[i].Z });
                Nodes.Add((i, projected.X, projected.Y, projected.Z));
                bool isBack = projected.Z > 0;
                bool isSelected = i == _state.SelectedChannel;
                float radius = isSelected ? 6 : 4;
                graphics.FillEllipse(
                    EditorLook.WithAlpha(isSelected ? EditorLook.Ink : EditorLook.Accent, isBack ? 0.35 : 1),
                    projected.X - radius,
                    projected.Y - radius,
                    2 * radius,
                    2 * radius);
                if (channels.Count <= 40 || isSelected)
                {
                    graphics.DrawText(
                        EditorLook.SmallFont,
                        EditorLook.WithAlpha(EditorLook.Ink, isBack ? 0.35 : 1),
                        projected.X + 6,
                        projected.Y - 16,
                        (i + 1).ToString());
                }
            }
        }
    }
}

// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using PachyTusk.Engine.Result;
using PachyTusk.Grasshopper.Editor;

namespace PachyTusk.Grasshopper
{
    internal sealed class BandAttributes : GH_ComponentAttributes
    {
        private const int RowHeight = 20;
        private const int BarHeight = 10;
        private const int BoxHeight = 14;
        private const int AllGap = 7;
        private const int LabelWidth = 52;
        private const int TrackWidth = 100;
        private const int ValueWidth = 76;
        private const int Gap = 6;
        private const int Pad = 7;
        private const int GripWidth = 4;
        private const int PanelWidth = Pad + LabelWidth + Gap + TrackWidth + Gap + ValueWidth + Pad;

        private readonly BandComponent _band;
        private RectangleF _panel;
        private int _dragging = int.MinValue;

        public BandAttributes(BandComponent owner)
            : base(owner)
        {
            _band = owner;
        }

        // -- [GH-01] Handle mouse down on BAND sliders ----------------------------------------- --
        // Starts slider dragging or opens inline numeric input when clicking a slider or value box.
        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button == MouseButtons.Left)
            {
                foreach (int b in Rows())
                {
                    RectangleF track = Track(b);
                    track.Inflate(0, (RowHeight - BarHeight) / 2f);
                    if (track.Contains(e.CanvasLocation))
                    {
                        _band.RecordUndoEvent(
                            b == BandComponent.All ? "Set all bands" : $"Set {BandLabel.Hz(b)}");
                        _dragging = b;
                        _band.SetValue(b, ValueAt(b, e.CanvasLocation.X), false);
                        return GH_ObjectResponse.Capture;
                    }

                    if (ValueBox(b).Contains(e.CanvasLocation))
                    {
                        BandValueInput input = new BandValueInput(_band, b)
                        {
                            Bounds = GH_Convert.ToRectangle(ValueBox(b)),
                            Font = GH_FontServer.Small,
                        };
                        input.ShowTextInputBox(
                            sender,
                            FormatValue(_band.Value(b)),
                            true,
                            true,
                            sender.Viewport.XFormMatrix(GH_Viewport.GH_DisplayMatrix.CanvasToControl));
                        return GH_ObjectResponse.Handled;
                    }
                }
            }

            return base.RespondToMouseDown(sender, e);
        }

        // -- [GH-02] Handle BAND slider drag motion -------------------------------------------- --
        // Updates the dragged BAND slider continuously as the cursor moves across the track.
        public override GH_ObjectResponse RespondToMouseMove(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (_dragging == int.MinValue)
            {
                return base.RespondToMouseMove(sender, e);
            }

            _band.SetValue(_dragging, ValueAt(_dragging, e.CanvasLocation.X), false);
            return GH_ObjectResponse.Handled;
        }

        // -- [GH-03] End BAND slider drag interaction ------------------------------------------ --
        // Releases mouse capture when the user finishes dragging a BAND slider.
        public override GH_ObjectResponse RespondToMouseUp(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (_dragging == int.MinValue)
            {
                return base.RespondToMouseUp(sender, e);
            }

            _dragging = int.MinValue;
            return GH_ObjectResponse.Release;
        }

        // -- [GH-04] Lay out BAND slider panel bounds ------------------------------------------ --
        // Positions the All and 8 band rows and places the output grip on the right panel edge.
        protected override void Layout()
        {
            Pivot = GH_Convert.ToPoint(Pivot);
            _panel = new RectangleF(
                Pivot.X,
                Pivot.Y,
                PanelWidth,
                (Bands.Count + 1) * RowHeight + AllGap + 2 * Pad);
            m_innerBounds = _panel;
            LayoutOutputParams(Owner, _panel);
            IGH_Attributes outputAttributes = Owner.Params.Output[0].Attributes;
            outputAttributes.Bounds = new RectangleF(_panel.Right, _panel.Y, GripWidth, _panel.Height);
            outputAttributes.Pivot = new PointF(
                _panel.Right + GripWidth / 2f,
                _panel.Y + _panel.Height / 2);
            Bounds = RectangleF.Union(_panel, outputAttributes.Bounds);
        }

        // -- [GH-05] Render BAND sliders and value boxes --------------------------------------- --
        // Draws the custom capsule, All/Avg. row, 8 colored band bars, and editable value boxes.
        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        {
            if (channel != GH_CanvasChannel.Objects)
            {
                base.Render(canvas, graphics, channel);
                return;
            }

            RenderComponentCapsule(canvas, graphics, true, false, true, true, false, true);
            Font font = GH_FontServer.Small;
            Color ink = Color.FromArgb(40, 40, 40);
            using (StringFormat rightAlign = new StringFormat
            {
                Alignment = StringAlignment.Far,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap,
            })
            using (StringFormat centerAlign = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
            })
            {
                foreach (int b in Rows())
                {
                    bool isAll = b == BandComponent.All;
                    Color fillColor;
                    if (isAll)
                    {
                        fillColor = Color.FromArgb(90, 90, 90);
                    }
                    else
                    {
                        Eto.Drawing.Color bandColor = EditorLook.BandColors[b];
                        fillColor = Color.FromArgb(bandColor.Rb, bandColor.Gb, bandColor.Bb);
                    }

                    RectangleF row = Row(b);
                    RectangleF track = Track(b);
                    RectangleF valueBox = ValueBox(b);
                    double value = _band.Value(b);
                    using (SolidBrush brush = new SolidBrush(ink))
                    {
                        graphics.DrawString(
                            isAll ? "All/Avg." : BandLabel.Hz(b),
                            font,
                            brush,
                            new RectangleF(row.X, row.Y, LabelWidth, RowHeight),
                            rightAlign);
                    }

                    using (SolidBrush back = new SolidBrush(Color.FromArgb(225, 225, 225)))
                    {
                        graphics.FillRectangle(back, track);
                    }

                    using (SolidBrush fill = new SolidBrush(fillColor))
                    {
                        graphics.FillRectangle(fill, track.X, track.Y, (float)(track.Width * value), track.Height);
                    }

                    using (Pen edge = new Pen(Color.FromArgb(120, 120, 120)))
                    {
                        graphics.DrawRectangle(edge, track.X, track.Y, track.Width, track.Height);
                    }

                    using (SolidBrush box = new SolidBrush(Color.White))
                    {
                        graphics.FillRectangle(box, valueBox);
                    }

                    using (Pen edge = new Pen(Color.FromArgb(160, 160, 160)))
                    {
                        graphics.DrawRectangle(edge, valueBox.X, valueBox.Y, valueBox.Width, valueBox.Height);
                    }

                    using (SolidBrush brush = new SolidBrush(ink))
                    {
                        graphics.DrawString(FormatValue(_band.Value(b)), font, brush, valueBox, centerAlign);
                    }
                }

                float dividerY = Row(0).Y - AllGap / 2f;
                using (Pen line = new Pen(Color.FromArgb(150, 150, 150)))
                {
                    graphics.DrawLine(line, _panel.X + Pad, dividerY, _panel.Right - Pad, dividerY);
                }
            }
        }

        private static int Slot(int band)
        {
            return band == BandComponent.All ? 0 : band + 1;
        }

        private static IEnumerable<int> Rows()
        {
            return new[] { BandComponent.All }.Concat(Enumerable.Range(0, Bands.Count));
        }

        private static string FormatValue(double value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture);
        }

        // -- [GH-06] Compute BAND slider row rectangle ----------------------------------------- --
        // Computes canvas rectangle bounds for the All row or one of the 8 octave band rows.
        private RectangleF Row(int band)
        {
            int slot = Slot(band);
            return new RectangleF(
                _panel.X + Pad,
                _panel.Y + Pad + slot * RowHeight + (slot > 0 ? AllGap : 0),
                PanelWidth - 2 * Pad,
                RowHeight);
        }

        // -- [GH-07] Compute BAND slider track rectangle --------------------------------------- --
        // Computes the horizontal slider bar rectangle within a BAND row.
        private RectangleF Track(int band)
        {
            RectangleF row = Row(band);
            return new RectangleF(
                row.X + LabelWidth + Gap,
                row.Y + (RowHeight - BarHeight) / 2f,
                TrackWidth,
                BarHeight);
        }

        private RectangleF ValueBox(int band)
        {
            RectangleF row = Row(band);
            return new RectangleF(row.Right - ValueWidth, row.Y + (RowHeight - BoxHeight) / 2f, ValueWidth, BoxHeight);
        }

        private double ValueAt(int band, float x)
        {
            RectangleF track = Track(band);
            return Math.Max(0, Math.Min(1, (x - track.X) / track.Width));
        }
    }
}

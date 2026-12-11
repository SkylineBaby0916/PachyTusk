// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Linq;
using Eto.Drawing;
using Eto.Forms;

namespace PachyTusk.Grasshopper.Editor
{
    public sealed class FlatButton : Drawable
    {
        private const float CornerRadius = 4;

        private static readonly Font _regularFont = SystemFonts.Default();
        private static readonly Font _boldFont = SystemFonts.Bold();

        private string _text;
        private Mode _state;
        private Color _bandColor = EditorLook.Accent;
        private bool _isHovered;
        private bool _isPressed;

        public FlatButton(string text)
        {
            _text = text;
            Cursor = Cursors.Pointer;
            EnabledChanged += (sender, args) => Invalidate();
        }

        public event EventHandler<EventArgs> Click;

        public string Text
        {
            get => _text;
            set
            {
                if (_text == value)
                {
                    return;
                }

                _text = value;
                Invalidate();
            }
        }

        public Mode State
        {
            get => _state;
            set
            {
                if (_state == value)
                {
                    return;
                }

                _state = value;
                Invalidate();
            }
        }

        public Color BandColor
        {
            get => _bandColor;
            set
            {
                _bandColor = value;
                Invalidate();
            }
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
            Invalidate();
        }

        // -- [EDT-35] Handle flat button mouse press ------------------------------------------- --
        // Marks the button pressed on primary mouse down and requests a visual repaint.
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Buttons != MouseButtons.Primary)
            {
                return;
            }

            _isPressed = true;
            e.Handled = true;
            Invalidate();
        }

        // -- [EDT-36] Handle flat button mouse release ----------------------------------------- --
        // Fires Click when primary mouse press is released inside an enabled button boundary.
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool isInside = e.Location.X >= 0
                && e.Location.Y >= 0
                && e.Location.X < Width
                && e.Location.Y < Height;
            bool shouldClick = _isPressed && isInside && Enabled;
            _isPressed = false;
            Invalidate();
            if (shouldClick)
            {
                Click?.Invoke(this, EventArgs.Empty);
            }
        }

        // -- [EDT-37] Paint flat button surface and label -------------------------------------- --
        // Renders rounded state fill, optional band stripe, hover highlight, and centered text.
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            float width = Width;
            float height = Height;
            graphics.AntiAlias = false;
            graphics.FillRectangle(EditorLook.Window, 0, 0, width, height);
            graphics.AntiAlias = true;

            bool isBand = _state == Mode.BandOn || _state == Mode.BandActive;
            bool isActive = _state == Mode.BandActive;
            Color fill;
            Color edge;
            Color ink;
            float edgeWidth = 1;
            if (!Enabled)
            {
                fill = EditorLook.Off;
                edge = EditorLook.Frame;
                ink = EditorLook.Faint;
            }
            else if (_state == Mode.BandOff)
            {
                fill = EditorLook.Off;
                edge = EditorLook.Edge;
                ink = EditorLook.Muted;
            }
            else if (isBand)
            {
                fill = EditorLook.Tint(_bandColor, 0.12);
                edge = isActive ? _bandColor : EditorLook.Tint(_bandColor, 0.45);
                ink = EditorLook.Ink;
                if (isActive)
                {
                    edgeWidth = 2.5f;
                }
            }
            else if (_state == Mode.Selected)
            {
                fill = EditorLook.Tint(EditorLook.Accent, 0.10);
                edge = EditorLook.Accent;
                ink = EditorLook.Ink;
                edgeWidth = 2;
            }
            else
            {
                fill = EditorLook.Panel;
                edge = EditorLook.Edge;
                ink = EditorLook.Ink;
            }

            if (_isHovered && Enabled)
            {
                fill = EditorLook.BlendOver(fill, EditorLook.Pick, _isPressed ? 0.30 : 0.16);
                if (!isActive)
                {
                    edge = EditorLook.Hover;
                    edgeWidth = 2;
                }
            }

            RectangleF box = new RectangleF(edgeWidth / 2, edgeWidth / 2, width - edgeWidth, height - edgeWidth);
            graphics.FillPath(fill, GraphicsPath.GetRoundRect(box, CornerRadius));
            if (isBand)
            {
                RectangleF stripe = new RectangleF(box.X, box.Y, 3, box.Height);
                graphics.FillPath(_bandColor, GraphicsPath.GetRoundRect(stripe, 3, 0, 0, 3));
            }

            graphics.DrawPath(new Pen(edge, edgeWidth), GraphicsPath.GetRoundRect(box, CornerRadius));

            Font font = isActive ? _boldFont : _regularFont;
            string[] lines = (_text ?? string.Empty).Split('\n');
            SizeF[] sizes = lines.Select(line => graphics.MeasureString(font, line)).ToArray();
            float y = (height - sizes.Sum(size => size.Height)) / 2;
            for (int i = 0; i < lines.Length; i++)
            {
                graphics.DrawText(font, ink, (width - sizes[i].Width) / 2, y, lines[i]);
                y += sizes[i].Height;
            }
        }

        public enum Mode
        {
            Normal,
            Selected,
            BandOff,
            BandOn,
            BandActive,
        }
    }
}

// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static class StudioArt
    {
        internal static readonly Color Paper = Color.FromArgb(17, 19, 28);
        internal static readonly Color Text = Color.FromArgb(237, 237, 249);
        internal static readonly Color Panel = Color.FromArgb(33, 37, 51);

        internal static GraphicsPath Frame(Size size, float radius, float inset)
        {
            var outline = new GraphicsPath();
            float right = size.Width - inset, bottom = size.Height - inset;
            float diameter = Math.Min(2 * radius, Math.Min(right, bottom) - inset);
            outline.AddArc(inset, inset, diameter, diameter, 180, 90);
            outline.AddArc(right - diameter, inset, diameter, diameter, 270, 90);
            outline.AddArc(right - diameter, bottom - diameter, diameter, diameter, 0, 90);
            outline.AddArc(inset, bottom - diameter, diameter, diameter, 90, 90);
            outline.CloseFigure();
            return outline;
        }

        internal static void Compass(Graphics g, float x, float y, float width, Color hue, Color bg)
        {
            var old = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(x, y);
            g.ScaleTransform(width / 48, width / 48);
            using (var stroke = new Pen(hue, 1))
            using (var light = new SolidBrush(hue))
            using (var cut = new SolidBrush(bg))
            using (var tip = new GraphicsPath())
            {
                g.DrawEllipse(stroke, -17, -17, 34, 34);
                tip.AddBezier(0, -20, 1, -9, 4, -4, 0, 0);
                tip.AddBezier(0, 0, -4, -4, -1, -9, 0, -20);
                for (int i = 0; i < 4; i++)
                {
                    g.DrawLines(stroke, new[] { new Point(0, -22), new Point(5, -11), new Point(16, -16),
                                                new Point(11, -5), new Point(22, 0) });
                    g.FillPath(light, tip);
                    g.RotateTransform(90);
                }
                g.FillPolygon(light, new[] { new Point(0, -10), new Point(9, 0), new Point(0, 10),
                                             new Point(-9, 0) });
                g.FillPolygon(cut, new[] { new Point(0, -6), new Point(3, 0), new Point(0, 6),
                                           new Point(-3, 0) });
            }
            g.Restore(old);
        }
    }

    internal sealed class StudioCheck : CheckBox
    {
        internal StudioCheck()
        {
            UseMnemonic = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (SystemInformation.HighContrast || ThreeState || Height < 10 || Width < Height)
            {
                base.OnPaint(e);
                return;
            }

            Graphics g = e.Graphics;
            Color accent = Enabled ? Themes.Current.Accent : Color.FromArgb(148, 153, 176);
            Color line = Checked ? accent : Color.FromArgb(119, 126, 151);
            int side = (int)Math.Round(Height * .5);
            float unit = side / 14f;
            g.Clear(BackColor);
            var before = g.Save();
            g.TranslateTransform(1, (Height - side) / 2);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var box = StudioArt.Frame(new Size(side, side), 3 * unit, unit * .55f))
            using (var rim = new Pen(line, unit))
            using (var fill = new SolidBrush(Checked ? Color.FromArgb(36, accent) : StudioArt.Panel))
            {
                g.FillPath(fill, box);
                g.DrawPath(rim, box);
                if (Checked)
                {
                    g.ScaleTransform(unit, unit);
                    rim.Width = 1.6f;
                    rim.LineJoin = LineJoin.Round;
                    rim.StartCap = rim.EndCap = LineCap.Round;
                    g.DrawLines(rim, new[] { new PointF(3.5f, 7), new PointF(6, 9.5f), new PointF(10.5f, 4.5f) });
                }
            }
            g.Restore(before);
            int start = (int)Math.Round(20 * unit);
            var label = new Rectangle(start, 0, Width - start, Height);
            TextRenderer.DrawText(g, Text, Font, label, Enabled ? ForeColor : accent,
                                  TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                                      TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine |
                                      TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(label, -1, -1), ForeColor, BackColor);
        }
    }

    internal sealed class StudioButton : Button
    {
        bool hover;
        internal bool Primary, Selected;

        internal StudioButton()
        {
            FlatStyle = FlatStyle.Flat;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (SystemInformation.HighContrast || Width < 8 || Height < 8)
            {
                base.OnPaint(e);
                return;
            }

            Graphics g = e.Graphics;
            float unit = g.DpiX / 96;
            Color accent = Themes.Current.Accent;
            bool hot = Enabled && hover;
            bool down = hot && Capture && (MouseButtons & MouseButtons.Left) != 0;
            Color face = Primary && Enabled ? accent : StudioArt.Panel;
            Color text = !Enabled ? Color.FromArgb(151, 156, 177)
                         : Primary ? StudioArt.Paper
                         : Selected ? accent : StudioArt.Text;
            Color line = Enabled && (Primary || Selected) ? accent
                         : hot ? Color.FromArgb(106, 114, 142) : Color.FromArgb(56, 62, 82);
            g.Clear(Parent == null ? StudioArt.Paper : Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = StudioArt.Frame(ClientSize, 8 * unit, unit * .55f))
            using (var fill = new SolidBrush(face))
            using (var rim = new Pen(line, unit))
            {
                g.FillPath(fill, shape);
                if (Selected || hot)
                    using (var glow = new SolidBrush(Color.FromArgb(hot ? 38 : 19,
                                                                    Primary ? Color.White : accent)))
                        g.FillPath(glow, shape);
                g.DrawPath(rim, shape);
            }
            var bounds = ClientRectangle;
            if (down)
                bounds.Offset(0, 1);
            TextRenderer.DrawText(g, Text, Font, bounds, text,
                                  TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                      TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine |
                                      TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -5, -5), text, face);
        }
    }
}

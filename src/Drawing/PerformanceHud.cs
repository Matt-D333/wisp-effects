// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed class VitalHud : IDisposable
    {
        internal readonly VitalMeter meter = new VitalMeter();
        internal const int Width = 232, Height = 76;
        readonly double[] wave = new double[19];
        readonly Font value = new Font("Segoe UI", 11.7f, FontStyle.Bold, GraphicsUnit.Pixel);
        readonly Font label = new Font("Segoe UI", 10.25f, FontStyle.Bold, GraphicsUnit.Pixel);
        readonly Font digit = new Font("Segoe UI", 10.75f, FontStyle.Regular, GraphicsUnit.Pixel);
        readonly StringFormat left =
            new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center,
                               FormatFlags = StringFormatFlags.NoWrap };
        readonly StringFormat right =
            new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center,
                               FormatFlags = StringFormatFlags.NoWrap };
        readonly PointF[] curve = new PointF[19];
        Layer panel;
        Rectangle lastBox;
        double peekUntil = -1, next, refresh, thermal, hover, clearText;
        bool active, dim, redraw;
        int history, historyIndex;
        internal bool Shown
        {
            get {
                return panel != null && panel.Displayed;
            }
        }

        internal void CancelPeek()
        {
            peekUntil = -1;
            Hide();
        }

        internal void Peek(double time)
        {
            peekUntil = time + 15;
            next = refresh = 0;
            redraw = true;
        }

        internal bool Requested(bool pin, double time)
        {
            return pin || time < peekUntil;
        }

        internal void Hide()
        {
            if (panel != null && panel.Displayed)
                panel.Hide();
            active = dim = false;
            lastBox = Rectangle.Empty;
            historyIndex = history = 0;
            thermal = next = refresh = hover = clearText = 0;
            meter.Reset();
        }

        internal static Rectangle Area(PanelMetric m, bool top)
        {
            float z = m.scale;
            int margin = (int)Math.Ceiling(10 * z);
            int w = (int)Math.Ceiling(Width * z), h = (int)Math.Ceiling(Height * z);
            if (z <= 0 || m.work.Width < w + margin * 2 || m.work.Height < h + margin * 2)
                return Rectangle.Empty;
            return new Rectangle(m.work.Right - margin - w,
                                 top ? m.work.Top + margin : m.work.Bottom - margin - h, w, h);
        }

        internal void AvoidText(Rectangle letter, double t)
        {
            if (!active || letter.IsEmpty)
                return;
            var region = lastBox;
            region.Inflate(26, 10);
            if (region.IntersectsWith(letter))
                clearText = t + .96;
        }

        internal void Step(double t, bool pin, bool top, bool hide)
        {
            if (hide || !Requested(pin, t))
            {
                if (active)
                    Hide();
                return;
            }
            if (t >= refresh)
            {
                IntPtr mon = Native.MonitorFromPoint(Point.Empty, 1);
                if (mon == IntPtr.Zero)
                {
                    Hide();
                    refresh = t + .25;
                    return;
                }
                refresh = t + .23;
                var r = Area(PanelMetric.Measure(mon), top);
                if (r.IsEmpty)
                {
                    Hide();
                    refresh = t + .25;
                    return;
                }
                if (r != lastBox)
                {
                    redraw = true;
                    lastBox = r;
                }
                active = true;
            }
            if (!active)
                return;
            if (t >= next)
            {
                bool probe = t >= thermal;
                meter.Sample(probe);
                if (probe)
                    thermal = t + 3;
                Add(meter.cpu);
                redraw = true;
                next = t + 1;
            }
            if (t >= hover || (!dim && t < clearText))
            {
                hover = t + .085;
                Native.Cursor pointer = new Native.Cursor();
                bool over =
                    t < clearText || (Native.TryPointer(ref pointer) && lastBox.Contains(pointer.point));
                if (over != dim)
                {
                    redraw = true;
                    dim = over;
                }
            }
            if (!redraw)
                return;
            if (panel == null)
                panel = new Layer("Wisp Performance HUD");
            Graphics g = panel.Begin(lastBox);
            var saved = g.Save();
            g.TranslateTransform(lastBox.X, lastBox.Y);
            g.ScaleTransform(lastBox.Width / (float)Width, lastBox.Height / (float)Height);
            Draw(g);
            g.Restore(saved);
            panel.Present(lastBox, (byte)(dim ? 33 : 245));
            redraw = false;
        }

        internal void Add(double cpu)
        {
            if (cpu < 0)
                return;
            wave[historyIndex] = cpu;
            historyIndex = (historyIndex + 1) % wave.Length;
            history = Math.Min(wave.Length, history + 1);
        }

        static string Number(double v, string fmt)
        {
            return v < 0 ? "\u2013" : v.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture);
        }

        static GraphicsPath Shape(float x, float y, float w, float h, float d)
        {
            var a = new GraphicsPath();
            a.AddArc(x, y, d, d, 180, 90);
            a.AddArc(x + w - d, y, d, d, 270, 90);
            a.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            a.AddArc(x, y + h - d, d, d, 90, 90);
            a.CloseFigure();
            return a;
        }

        internal void Draw(Graphics g)
        {
            var saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            bool original = Themes.Original;
            Color accent = Themes.Current.Accent;
            using (var path = Shape(2, 2, Width - 4, Height - 4, 27))
            using (var border = Shape(5, 5, Width - 10, Height - 10, 22))
            using (var bg = new LinearGradientBrush(
                new PointF(0, 0), new PointF(Width, Height),
                original ? Color.FromArgb(252, 36, 25, 61) : Color.FromArgb(252, Themes.Current.Ink),
                Color.FromArgb(252, 9, 14, 29)))
            using (var pen = new Pen(Color.FromArgb(223, 184, 141, 86), 1))
            using (var cream = new SolidBrush(Color.FromArgb(255, 240, 218)))
            using (var sky = new SolidBrush(Color.FromArgb(131, 227, 245)))
            using (var gold = new SolidBrush(Color.FromArgb(250, 202, 130)))
            using (var soft = new SolidBrush(Color.FromArgb(190, 178, 214)))
            {
                if (!original)
                {
                    pen.Color = Color.FromArgb(204, accent);
                    sky.Color = gold.Color = accent;
                    soft.Color = Color.FromArgb(206, 207, 214);
                    cream.Color = Themes.Current.Paper;
                }
                g.FillPath(bg, path);
                g.DrawPath(pen, path);
                pen.Width = .55f;
                pen.Color = original ? Color.FromArgb(90, 181, 137, 235) : Color.FromArgb(97, accent);
                g.DrawPath(pen, border);
                if (original)
                {
                    Magic.Glow(g, 20, 19, 13, Color.FromArgb(119, 67, 242), .66);
                    Magic.Twinkle(g, 20, 19, 5, 1, true, true, 3);
                }
                else
                    using (var glyph = new Marks(g)) glyph.PanelMark();
                g.DrawString("SYSTEM", label, gold, 30, 18, left);
                pen.Color = Color.FromArgb(92, 102, 214, 237);
                g.DrawLine(pen, 81, 23, 132, 23);
                for (int i = 0; i < history; i++)
                    curve[i] = new PointF(
                        132 - (history - 1 - i) * 2.8f,
                        (float)(23 -
                                11 * wave[(historyIndex + wave.Length - history + i) % wave.Length] / 100));
                pen.Color = original ? Color.FromArgb(138, 226, 248) : accent;
                pen.Width = 1.07f;
                for (int i = 1; i < history; i++)
                    g.DrawLine(pen, curve[i - 1], curve[i]);
                if (history > 0)
                {
                    var p = curve[history - 1];
                    g.FillEllipse(sky, p.X - 1.45f, p.Y - 1.45f, 2.9f, 2.9f);
                }
                g.DrawString("GPU", label, soft, 147, 18, left);
                g.DrawString(meter.temp < 0 ? "\u2013" : Number(meter.temp / 10.0, "0") + "\u00b0C", value,
                             cream, 218, 18, right);
                g.DrawString("CPU", label, soft, 15, 36, left);
                g.DrawString(meter.cpu < 0 ? "\u2013" : Number(meter.cpu, "0") + "%", value, cream, 92, 36,
                             right);
                g.DrawString("RAM", label, soft, 104, 36, left);
                g.DrawString(meter.ram < 0
                                 ? "\u2013"
                                 : Number(meter.ram, "0.0") + " / " + Number(meter.totalRam, "0.0") + " GB",
                             digit, cream, 218, 36, right);
                pen.Color = original ? Color.FromArgb(99, 162, 127, 221) : Color.FromArgb(111, accent);
                pen.Width = .64f;
                g.DrawLine(pen, 14, 46, 108, 46);
                g.DrawLine(pen, 124, 46, 218, 46);
                if (original)
                    Magic.Twinkle(g, 116, 46, 2.6f, .92, true, true, 0);
                g.DrawString("WISP", label, sky, 15, 58, left);
                g.DrawString(meter.app < 0 ? "\u2013" : Number(meter.app, "0.0") + "%", value, sky, 92, 58,
                             right);
                g.DrawString("RAM", label, soft, 104, 58, left);
                g.DrawString(meter.mb < 0 ? "\u2013" : Number(meter.mb, "0") + " MB", value, sky, 218, 58,
                             right);
            }
            g.Restore(saved);
        }

        public void Dispose()
        {
            if (panel != null)
                panel.Dispose();
            left.Dispose();
            right.Dispose();
            value.Dispose();
            label.Dispose();
            digit.Dispose();
        }
    }
}

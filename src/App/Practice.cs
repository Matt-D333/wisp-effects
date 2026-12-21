// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WispDesktop
{
    // A short, local rehearsal before desktop input is enabled. It never receives
    // global events. Ten ordinary key presses fill this miniature edge renderer.
    internal sealed class Practice : Control
    {
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Timer timer = new Timer();
        readonly SoundTrack audio = new SoundTrack();
        internal bool Play, Paused;
        internal bool AudioStarted
        {
            get {
                return audio.Started;
            }
        }
        internal int Intensity = 1, Volume = 35, Mask = MagicMix.Default;
        internal bool Failed
        {
            get {
                return audio.Failed;
            }
        }
        double charge, phase, last, time, initial, began = -10, power, flash, spent;
        double start = -1;
        int beats;
        bool held;

        internal Practice()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable,
                     true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleName = "Try typing here. Press Enter to release. No words are kept.";
            AccessibleRole = AccessibleRole.Pane;
            timer.Interval = 18;
            timer.Tick += delegate
            {
                MoveLight(false, false, false);
            };
            BackColor = Color.FromArgb(16, 13, 34);
        }

        internal void Replay()
        {
            Silence();
            start = clock.Elapsed.TotalSeconds;
            MoveLight(false, false, false);
        }

        internal void LeavePractice()
        {
            timer.Stop();
            audio.Stop();
            held = false;
            start = -1;
            flash = power = 0;
            began = -10;
            Invalidate();
        }

        internal void Mute()
        {
            audio.Stop();
        }

        internal void Silence()
        {
            timer.Stop();
            audio.Stop();
            initial = charge = flash = power = 0;
            began = -10;
            start = -1;
            beats = 0;
            held = false;
            Invalidate();
        }

        protected override bool IsInputKey(Keys key)
        {
            return key == Keys.Enter || key == Keys.Back || base.IsInputKey(key);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button == MouseButtons.Left)
                MoveLight(true, false, false);
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Alt || e.Control || e.KeyCode == Keys.Escape || e.KeyCode == Keys.Tab ||
                e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin ||
                e.KeyCode == Keys.Delete || (e.Shift && e.KeyCode == Keys.Enter))
                return;
            e.Handled = true;
            bool enter = e.KeyCode == Keys.Enter;
            if (enter && held)
                return;
            if (enter)
                held = true;
            MoveLight(!enter && e.KeyCode != Keys.Back, e.KeyCode == Keys.Back, enter);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            e.Handled = true;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
                held = false;
            base.OnKeyUp(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            held = false;
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        internal double Level
        {
            get {
                return charge;
            }
        }

        internal void MoveLight(bool tap, bool back, bool enter)
        {
            if (Paused)
            {
                Silence();
                return;
            }
            double now = clock.Elapsed.TotalSeconds;
            if (tap || back || enter)
                start = -1;
            if (start >= 0)
            {
                int n = Math.Min(12, 1 + (int)((now - start) / .225));
                if (n > beats)
                {
                    beats = n;
                    back = n == 3;
                    enter = n == 12;
                    tap = !back && !enter;
                    if (enter)
                        start = -1;
                }
            }
            double dt = Math.Min(.12, now - time);
            time = now;
            charge = Charge.Remaining(initial, now - last);
            flash *= Math.Exp(-dt / .22);
            if (tap)
            {
                flash = 1;
                last = now;
                charge = initial = Math.Min(1, charge + .112);
            }
            double strike = 0;
            if (enter && charge > 0)
            {
                strike = power = charge;
                spent = phase;
                began = now;
                charge = initial = 0;
            }
            phase += dt * (.58 + charge * 1.06);
            if (Play)
                audio.Publish(now, tap, back, charge, strike, Gain(Intensity, Volume), Mask);
            else
                audio.Stop();
            Invalidate();
            timer.Interval = Intensity == 0 ? 35 : 17;
            timer.Enabled = start >= 0 || charge > .001 || now - began < Starlight.Span(power) + .2;
        }

        internal static double Gain(int mode, int volume)
        {
            return volume * .01 * (mode == 0 ? .56 : mode == 2 ? 1.12 : 1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 60 || Height < 40)
                return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle box = ClientRectangle;
            float scale = g.DpiX / 96f;
            using (var gradient = new LinearGradientBrush(box, Color.FromArgb(16, 14, 36),
                                                          Color.FromArgb(44, 32, 75), 16f))
                g.FillRectangle(gradient, box);
            using (var gold = new SolidBrush(Color.FromArgb(250, 209, 136))) using (
                var star = new SolidBrush(Color.FromArgb(141, 158, 220)))
            {
                for (int i = 0; i < 72; i++)
                {
                    float x = ((i * 571 + 27) % 977) * Width / 977f;
                    float y = ((i * i * 391 + 726) % 937) * Height / 937f;
                    if (Math.Abs(x - Width * .5) < Width * .31 && Math.Abs(y - Height * .5) < Height * .28)
                        continue;
                    float d = scale * (i % 6 == 0 ? 1.7f : .88f);
                    g.FillEllipse(i % 6 == 0 ? gold : star, x, y, d, d);
                }
            }
            double u = (time - began) / Starlight.Span(power);
            bool casting = u >= 0 && u < 1 && power > 0;
            bool quiet = Intensity == 0;
            float at = scale * (Intensity == 2 ? .62f : .50f);
            if (charge >= .012 || casting)
                for (int i = 0; i < 4; i++)
                {
                    if (casting)
                        Starlight.ReleaseEdge(g, Aurora.ReleaseBand(box, i, at, power, quiet), i, at, u,
                                              power, quiet, spent, .85);
                    else
                        Starlight.Paint(g, Aurora.Band(box, i, at), i, at, phase, charge, flash, quiet);
                }
            string message = Paused         ? "Wisp is paused"
                             : casting      ? "Starfall"
                             : charge > .04 ? "Press Enter to release"
                             : Focused      ? "Type a few words"
                                            : "Click here and type";
            var style = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            var caption = box;
            caption.Y -= (int)(9 * scale);
            TextRenderer.DrawText(g, message, Font, caption, Color.FromArgb(252, 233, 205), style);
            float size = 5 * scale;
            for (int i = 0; i < 10; i++)
            {
                float x = Width * .5f + (i - 4.5f) * size * 2.32f;
                float y = Height * .5f + 14 * scale;
                using (var mark = new SolidBrush(i < Math.Round(charge * 10) ? Color.FromArgb(254, 218, 147)
                                                                             : Color.FromArgb(114, 103, 153)))
                    g.FillPolygon(mark, new[] { new PointF(x, y - size / 2), new PointF(x + size / 2, y),
                                                new PointF(x, y + size / 2), new PointF(x - size / 2, y) });
            }
            using (var outline =
                       new Pen(Focused ? Color.FromArgb(219, 183, 128) : Color.FromArgb(94, 83, 126), 1))
                g.DrawRectangle(outline, 0, 0, Width - 1, Height - 1);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                audio.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

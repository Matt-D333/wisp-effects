// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Pulse = WispDesktop.Rehearsal.Pulse;

namespace WispDesktop
{
    // Only ordinary WinForms events delivered to this focused, local control.
    internal sealed class Practice : Control
    {
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Timer timer = new Timer();
        readonly Font invitation = new Font("Georgia", 18);
        readonly Font detail = new Font("Segoe UI", 10);
        readonly SoundTrack audio = new SoundTrack();
        readonly LetterEffects letters = new LetterEffects();
        const int Slots = Rehearsal.Slots;
        Bitmap keyRow;
        ThemeId rowTheme;
        bool rowLight;

        internal readonly Rehearsal Run = new Rehearsal();
        internal bool Play, Paused, Light;
        internal int Intensity = 1, Volume = 35, Mask = SoundMixer.Default;
        internal double Level
        {
            get {
                return Run.Level;
            }
        }
        internal bool AudioStarted
        {
            get {
                return audio.Started;
            }
        }
        internal bool Failed
        {
            get {
                return audio.Failed;
            }
        }
        double previous, started;
        bool held;

        internal Practice()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable,
                     true);
            TabStop = true;
            Cursor = Cursors.IBeam;
            AccessibleName = "Type here. Build charge with at least nine taps, then press Enter. Your words aren’t kept.";
            AccessibleRole = AccessibleRole.Pane;
            timer.Interval = 17;
            timer.Tick += delegate
            {
                Input(Pulse.Rest);
            };
            BackColor = Color.FromArgb(16, 13, 34);
            previous = clock.Elapsed.TotalSeconds;
        }

        internal void Replay()
        {
            Silence();
            if (Paused)
                return;
            Run.BeginReplay();
            started = clock.Elapsed.TotalSeconds;
            Input(Pulse.Rest);
        }

        internal void Jump()
        {
            Silence();
            if (Paused)
                return;
            Run.Full();
            Input(Pulse.Rest);
        }

        internal void LeavePractice()
        {
            Silence();
        }

        internal void Mute()
        {
            audio.Stop();
        }

        internal void Silence()
        {
            timer.Stop();
            audio.Stop();
            letters.Clear();
            Run.Reset();
            held = false;
            previous = clock.Elapsed.TotalSeconds;
            Invalidate();
        }

        protected override bool IsInputKey(Keys key)
        {
            var code = key & Keys.KeyCode;
            return code == Keys.Enter || code == Keys.Back || code == Keys.Delete || code == Keys.Escape ||
                   base.IsInputKey(key);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Alt || e.Control)
                return;
            if (e.KeyCode == Keys.Escape)
            {
                Silence();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                if (!held)
                {
                    Input(e.Shift ? Pulse.Line : Pulse.Enter);
                    held = true;
                }
            }
            else if (e.KeyCode == Keys.Back || e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                Input(Pulse.Erase);
            }
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            // Count printable pulses only. Navigation and function keys contribute nothing.
            if (!char.IsControl(e.KeyChar) && (ModifierKeys & (Keys.Control | Keys.Alt)) == 0)
                Input(Pulse.Type);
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

        internal void MoveLight(bool tap, bool back, bool enter)
        {
            Input(enter ? Pulse.Enter : back ? Pulse.Erase : tap ? Pulse.Type : Pulse.Rest);
        }

        Rectangle Cell(int slot)
        {
            int width = Math.Max(4, Math.Min(Width / 40, Height / 20));
            int x = (Width - Slots * width) / 2 + slot * width;
            return new Rectangle(x, Height / 2 - width, width, width * 2);
        }

        void Input(Pulse pulse)
        {
            if (Paused)
            {
                Silence();
                return;
            }
            double now = clock.Elapsed.TotalSeconds;
            if (Run.ReplayActive && pulse == Pulse.Rest)
                Run.ReplayTo(1 + (int)((now - started) * 60));
            else
            {
                if (Run.ReplayActive)
                    Silence();
                Run.Advance(now - previous, pulse);
            }
            previous = now;
            if (Run.Typing || Run.Back)
            {
                int slot = Run.Back ? Run.Position : (Run.Position + Slots - 1) % Slots;
                letters.Break(Cell(slot), now, !Run.Back);
            }
            if (Play)
                audio.Publish(now, Run.Typing, Run.Back, Level, Run.Strike, Gain(Intensity, Volume), Mask);
            else
                audio.Stop();
            Invalidate();
            timer.Interval = Intensity == 0 ? 33 : 16;
            timer.Enabled = Run.Live || !letters.Area(now).IsEmpty;
        }

        internal static double Gain(int mode, int volume)
        {
            return volume * .01 * (mode == 0 ? .56 : mode == 2 ? 1.12 : 1);
        }

        internal static void Frame(Graphics g, Rectangle box, float at, Rehearsal run, bool quiet)
        {
            double u = run.Progress;
            bool casting = run.Casting;
            double r = casting ? Math.Max(0, Math.Min(1, (u - .15) / .22)) : 1;
            double next = run.Level * r * r * (3 - 2 * r);
            if (next >= .012 || casting)
                for (int i = 0; i < 4; i++)
                {
                    if (casting)
                        EdgeRenderer.ReleaseEdge(g, ChargeDisplay.ReleaseBand(box, i, at, run.Strength, quiet), i, at,
                                              u, run.Strength, quiet, run.Phase, run.Beat);
                    if (next >= .012)
                        EdgeRenderer.Paint(g, ChargeDisplay.Band(box, i, at), i, at, run.Meter.phase, next,
                                        run.Meter.beat, quiet);
                }
        }

        // Only the length changes as you type. Keep the artwork for one row, at the current scale.
        void PaintRow(Graphics g, Rectangle first)
        {
            int width = Slots * first.Width;
            if (keyRow == null || keyRow.Width != width || rowTheme != Themes.Current.Id || rowLight != Light)
            {
                if (keyRow != null)
                    keyRow.Dispose();
                rowLight = Light;
                rowTheme = Themes.Current.Id;
                keyRow = new Bitmap(width, first.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (var strip = Graphics.FromImage(keyRow))
                using (var art = new Marks(strip))
                    for (int i = 0; i < Slots; i++)
                        art.PracticeMark(i, first.Width, Light);
            }
            var span = new Rectangle(first.X, first.Y, Run.Position * first.Width, first.Height);
            g.DrawImage(keyRow, span, 0, 0, span.Width, span.Height, GraphicsUnit.Pixel);
        }

        void Keystrokes(Graphics g, Color mark, Color muted, float unit)
        {
            var first = Cell(0);
            bool plain = SystemInformation.HighContrast || first.Width < 8;
            if (!plain && Run.Position > 0)
                PaintRow(g, first);
            float w = first.Width, y = Height * .5f;
            using (var dim = new SolidBrush(Color.FromArgb(104, muted)))
            using (var bright = new SolidBrush(mark))
            {
                for (int i = plain ? 0 : Run.Position; i < Slots; i++)
                {
                    var cell = Cell(i);
                    float x = cell.X + .5f * w;
                    if (i < Run.Position)
                        g.FillEllipse(bright, x - .25f * w, y - .25f * w, .5f * w, .5f * w);
                    else if (!Focused || i != Run.Position)
                        g.FillEllipse(dim, x - .08f * w, y - .08f * w, .16f * w, .16f * w);
                }
                if (Focused)
                {
                    var caret = Cell(Run.Position);
                    g.FillRectangle(bright, caret.X, caret.Y + 2, Math.Max(1, unit), caret.Height - 4);
                }
            }
            letters.Paint(g, clock.Elapsed.TotalSeconds, Intensity == 0);
        }

        string Status(bool compact)
        {
            if (Paused)
                return "Resume to try the effects";
            if (!Run.Live)
                return compact ? "Only timing is used" : "Each letter adds a spark. Watch for the Enter prompt.";
            return Math.Round(Level * 100) + "%   ·   " +
                   (Run.ReplayActive ? "Fast replay"
                    : Run.Armed ? "Ready"
                    : Run.Casting ? "Released" : "Building charge");
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 60 || Height < 40)
                return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var style = Themes.Current;
            float dpi = g.DpiX / 96f;
            bool compact = Height < 124 * dpi;
            bool wide = Width >= 580 * dpi && Height >= 234 * dpi;
            bool high = SystemInformation.HighContrast;
            Color bg = high ? SystemColors.Window
                       : Light ? Color.FromArgb(250, 249, 245) : Color.FromArgb(13, 16, 25);
            Color fg = high ? SystemColors.WindowText
                       : Light ? Color.FromArgb(36, 39, 53) : Color.FromArgb(235, 237, 247);
            Color soft = high ? fg : Light ? Color.FromArgb(90, 91, 107) : Color.FromArgb(171, 179, 201);
            Color mark = high ? fg : Light ? style.Ink : style.Accent;
            g.Clear(Parent == null ? bg : Parent.BackColor);
            using (var shape = StudioArt.Frame(ClientSize, 11 * dpi, .65f * dpi))
            using (var fill = new SolidBrush(bg))
            using (var edge = new Pen(Color.FromArgb(Focused || high ? 165 : 65, mark), dpi))
            {
                g.FillPath(fill, shape);
                var state = g.Save();
                g.SetClip(shape, CombineMode.Intersect);
                float at = Math.Min(Height / 245f, Math.Min(Width / 760f, dpi));
                Frame(g, ClientRectangle, Math.Max(.45f, at) * (Intensity == 2 ? 1.25f : 1), Run,
                      Intensity == 0);
                Run.Capture();
                g.Restore(state);
                g.DrawPath(edge, shape);
            }

            string message = Paused             ? "Wisp is paused"
                             : Run.ReplayActive ? Run.Cue
                             : Run.Casting      ? style.Release
                             : Run.Armed        ? "Press Enter to release"
                             : Level > .001     ? "Keep typing"
                             : Focused          ? "Type a few words"
                                                : "Click here and type";
            var format = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                         TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            int line = Font.Height + 4;
            int mid = Height / 2;
            int offset = compact ? (int)(line * .65) : Math.Min(Height / 4, (int)(line * 2.2));
            Font heading = wide ? invitation : Font;
            int top = mid - offset;
            if (wide && !Run.Live && !Paused)
                StudioArt.Compass(g, Width * .5f, top - 38 * dpi, 28 * dpi, mark, bg);
            TextRenderer.DrawText(g, message, heading,
                                  new Rectangle(12, top - heading.Height, Width - 24, 2 * heading.Height),
                                  fg, format);
            if (!compact)
                Keystrokes(g, mark, soft, dpi);
            TextRenderer.DrawText(g, Status(compact || Width < 370 * dpi), detail,
                                  new Rectangle(10, mid + offset - line / 2, Width - 20, line), soft, format);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (keyRow != null)
                    keyRow.Dispose();
                invitation.Dispose();
                detail.Dispose();
                timer.Dispose();
                audio.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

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
        readonly NavigationMotion motion = new NavigationMotion();
        readonly float scale;
        internal bool Moving { get; private set; }
        const int Slots = Rehearsal.Slots;
        Bitmap keyRow;
        ThemeId rowTheme;
        bool rowLight;

        internal readonly Rehearsal Run = new Rehearsal();
        internal readonly PracticeEditor Editor;
        internal bool Play;
        bool paused, light;

        internal bool Paused
        {
            get { return paused; }
            set {
                if (paused == value)
                    return;
                paused = value;
                ResetPage();
            }
        }

        internal bool Light
        {
            get { return light; }
            set {
                light = value;
                UpdatePalette();
            }
        }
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

        internal Practice()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable,
                     true);
            TabStop = false;
            Cursor = Cursors.IBeam;
            AccessibleName = "Typing practice";
            AccessibleRole = AccessibleRole.Grouping;
            scale = detail.GetHeight() / detail.GetHeight(96);
            Editor = new PracticeEditor(this);
            Controls.Add(Editor);
            Editor.Enter += delegate { Invalidate(); };
            Editor.Leave += delegate { StopTravel(); Invalidate(); };
            UpdatePalette();
            timer.Interval = 17;
            timer.Tick += delegate
            {
                Input(Pulse.Rest);
            };
            BackColor = Color.FromArgb(16, 13, 34);
            previous = clock.Elapsed.TotalSeconds;
        }

        internal event Action<bool> ReplayChanged;

        void ShowReplay(bool on)
        {
            Editor.Visible = !on && !Paused;
            if (ReplayChanged != null)
                ReplayChanged(on);
        }

        internal void ToggleReplay()
        {
            if (Run.ReplayActive)
            {
                Silence();
                FocusEditor();
                return;
            }
            Silence();
            if (Paused)
                return;
            Run.BeginReplay();
            Focus();
            ShowReplay(true);
            started = clock.Elapsed.TotalSeconds;
            Input(Pulse.Rest);
        }

        internal void Jump()
        {
            Silence();
            if (Paused)
                return;
            FocusEditor();
            Run.Full();
            Input(Pulse.Rest);
        }

        internal void ResetPage()
        {
            Editor.ResetPage();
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
            StopTravel();
            Run.Reset();
            ShowReplay(false);
            Editor.Invalidate();
            previous = clock.Elapsed.TotalSeconds;
            Invalidate();
        }

        internal void FocusEditor()
        {
            if (!Paused && !Run.ReplayActive)
                Editor.Focus();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (Run.ReplayActive)
                Silence();
            FocusEditor();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys data)
        {
            if (Run.ReplayActive && data == Keys.Escape)
            {
                Silence();
                FocusEditor();
                return true;
            }
            return base.ProcessCmdKey(ref msg, data);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Editor == null)
                return;
            int unit = detail.Height;
            int side = Math.Min(Width / 10, 3 * unit);
            int top = Math.Min(Height / 5, 3 * unit);
            int bottom = Math.Min(Height / 3, 5 * unit);
            StopTravel();
            Editor.SetBounds(side, top, Math.Max(1, Width - 2 * side), Math.Max(1, Height - top - bottom));
            letters.Clear();
        }

        void UpdatePalette()
        {
            Editor.BackColor = SystemInformation.HighContrast ? SystemColors.Window
                               : Light ? Color.FromArgb(250, 249, 245) : Color.FromArgb(13, 16, 25);
            Editor.ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText
                               : Light ? Color.FromArgb(36, 39, 53) : Color.FromArgb(235, 237, 247);
            Editor.Invalidate();
            Invalidate();
        }

        protected override void OnSystemColorsChanged(EventArgs e)
        {
            base.OnSystemColorsChanged(e);
            if (Editor != null)
                UpdatePalette();
        }

        internal void Travel(NavigationStep step, Rectangle from, Rectangle to)
        {
            if (Paused || !Editor.Visible || !Editor.ClientRectangle.IntersectsWith(to))
            {
                StopTravel();
                return;
            }
            double now = clock.Elapsed.TotalSeconds;
            if (step.Page)
                motion.Flip(Editor.ClientRectangle, step.Reverse, now, scale);
            else
                motion.Travel(NavigationMotion.Tip(from), NavigationMotion.Tip(to), step, now, scale);
            Moving = motion.Active(now);
            if (Moving)
            {
                Editor.Invalidate();
                timer.Start();
            }
        }

        internal void StopTravel()
        {
            if (!Moving)
                return;
            motion.Clear();
            Moving = false;
            Editor.Invalidate();
        }

        internal void PaintEdits(Graphics g)
        {
            double now = clock.Elapsed.TotalSeconds;
            letters.Paint(g, now, Intensity == 0);
            if (Moving)
                motion.Paint(g, now, scale, Intensity);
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
            Edit(pulse, Rectangle.Empty);
        }

        internal void Edit(Pulse pulse, Rectangle cell)
        {
            if (Paused)
            {
                Silence();
                return;
            }
            double now = clock.Elapsed.TotalSeconds;
            if (pulse != Pulse.Rest)
                StopTravel();
            if (Run.ReplayActive && pulse == Pulse.Rest)
            {
                Run.ReplayTo(1 + (int)((now - started) * 60));
                if (!Run.ReplayActive)
                {
                    letters.Clear();
                    ShowReplay(false);
                    if (Focused)
                        FocusEditor();
                }
            }
            else
            {
                if (Run.ReplayActive)
                    Silence();
                Run.Advance(now - previous, pulse);
            }
            previous = now;
            if (Run.Typing || Run.Back)
            {
                if (Run.ReplayActive)
                    cell = Cell(Run.Back ? Run.Position : (Run.Position + Slots - 1) % Slots);
                letters.Break(cell, now, !Run.Back);
            }
            if (Play)
                audio.Publish(now, Run.Typing, Run.Back, Level, Run.Strike, Gain(Intensity, Volume), Mask);
            else
                audio.Stop();
            Invalidate();
            timer.Interval = Intensity == 0 ? 33 : 16;
            if ((Moving || letters.Active) && Editor.Visible)
                Editor.Invalidate();
            Moving = motion.Active(now);
            var area = letters.Area(now);
            timer.Enabled = Run.Live || Moving || !area.IsEmpty;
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

        // Fast replay uses a synthetic row of marks. Keep the artwork for one row, at the current scale.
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

        string Status(bool shortLine)
        {
            if (Paused)
                return "Resume to try the effects";
            if (Run.ReplayActive)
                return Math.Round(Level * 100) + "%   ·   Fast replay";
            if (Editor.TextLength >= PracticeEditor.Limit && !Run.Armed && !Run.Casting)
                return shortLine ? "Full   ·   Esc clears" : "Page full   ·   Press Esc to clear";
            if (Run.Casting)
                return "Released";
            if (Run.Armed)
                return Math.Round(Level * 100) + "%   ·   Enter to release";
            if (Level > .001)
                return "Keep typing   ·   " + Math.Round(Level * 100) + "%";
            if (Editor.TextLength != 0 && !shortLine)
                return "Try the arrows or keep typing";
            return shortLine ? "Type, then press Enter" : "Type a few words, then press Enter";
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
            Color bg = Editor.BackColor, fg = Editor.ForeColor;
            Color soft = high ? fg : Light ? Color.FromArgb(90, 91, 107) : Color.FromArgb(171, 179, 201);
            Color mark = high ? fg : Light ? style.Ink : style.Accent;
            g.Clear(Parent == null ? bg : Parent.BackColor);
            using (var shape = StudioArt.Frame(ClientSize, 11 * dpi, .65f * dpi))
            using (var fill = new SolidBrush(bg))
            using (var edge = new Pen(Color.FromArgb(ContainsFocus || high ? 185 : 80, mark), dpi))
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

            bool shortLine = Width < 370 * dpi;
            var format = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                         TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            if (!Paused && !Run.ReplayActive)
            {
                // Extend sparks past the edit control without overlaying a
                // second window. The child paints the part over the letters.
                var state = g.Save();
                g.SetClip(Editor.Bounds, CombineMode.Exclude);
                g.TranslateTransform(Editor.Left, Editor.Top);
                PaintEdits(g);
                g.Restore(state);
                int footer = Height - Editor.Bottom;
                var status = new Rectangle(8, Editor.Bottom, Width - 16, Math.Min(footer, detail.Height * 3 / 2));
                TextRenderer.DrawText(g, Status(shortLine), detail, status, Run.Armed ? mark : soft, format);
                return;
            }
            string message = Paused ? "Wisp is paused" : Run.Cue;
            int line = Font.Height + 4;
            int mid = Height / 2;
            int offset = compact ? (int)(line * .65) : Math.Min(Height / 4, (int)(line * 2.2));
            Font heading = wide ? invitation : Font;
            int top = mid - offset;
            TextRenderer.DrawText(g, message, heading,
                                  new Rectangle(12, top - heading.Height, Width - 24, 2 * heading.Height),
                                  fg, format);
            if (!compact && !Paused)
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

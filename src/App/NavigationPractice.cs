// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace WispDesktop
{
    // An isolated piece of typeset sample copy. There is no editable control,
    // pass-through text, clipboard access, charge meter or audio player here.
    internal sealed class NavigationPractice : Control
    {
        static readonly string[][] Pages = {
            new[] { "At the last station, put the map away.", "Look for the narrow lane beside the water.",
                    "Follow its curve until the lamps disappear.", "The first light is yours." },
            new[] { "Under the bridge, a single note returns.", "There is no timetable for the crossing.",
                    "Wait for the quiet between the waves.", "Then take the oars." },
            new[] { "Over the hill, the lights begin again.", "Someone has left the west gate open.",
                    "A small brass key turns in your hand.", "You have found your way home." }
        };
        readonly NavigationMotion motion = new NavigationMotion();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Timer timer = new Timer { Interval = 16 };
        readonly Font mono = new Font("Consolas", 13);
        readonly Font title = new Font("Segoe UI Semibold", 10);
        readonly float scale;
        readonly int cell;
        int Pitch
        {
            get {
                int room = (Height - (int)Math.Ceiling(86 * scale)) / 4;
                return Math.Max(mono.Height + 1, Math.Min((int)Math.Round(34 * scale), room));
            }
        }
        int page = 1, anchor, caret;
        double changed;
        bool drag;
        internal int Intensity = 1;
        internal int Selected
        {
            get {
                return Math.Abs(anchor - caret);
            }
        }
        internal int Position
        {
            get {
                return caret;
            }
        }
        internal int Sheet
        {
            get {
                return page;
            }
        }
        int LeftMargin
        {
            get {
                return (Width - cell * 44) / 2;
            }
        }
        int TopMargin
        {
            get {
                return (Height - Pitch * 4) / 2;
            }
        }
        string[] Lines
        {
            get {
                return Pages[page];
            }
        }
        int Last
        {
            get {
                return Index(3, Lines[3].Length);
            }
        }

        internal NavigationPractice()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.ResizeRedraw | ControlStyles.Selectable |
                         ControlStyles.OptimizedDoubleBuffer,
                     true);
            AccessibleName =
                "Silent navigation exercise. Try arrows, Ctrl, Shift, Home, End, Page Up and Page Down.";
            AccessibleRole = AccessibleRole.Pane;
            TabStop = true;
            Cursor = Cursors.IBeam;
            scale = mono.GetHeight() / mono.GetHeight(96);
            // Measure a run so the renderer's fixed margin cannot stretch each cell.
            cell = (int)Math.Round(TextRenderer
                                       .MeasureText(new string('M', 64), mono, new Size(10000, 100),
                                                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine)
                                       .Width /
                                   64.0);
            timer.Tick += delegate
            {
                if (!Animating(clock.Elapsed.TotalSeconds))
                    timer.Stop();
                Invalidate();
            };
            ResetView();
        }

        internal void ResetView()
        {
            page = 1;
            caret = Index(1, 12);
            Stop();
        }

        internal void Stop()
        {
            drag = false;
            if (Capture)
                Capture = false;
            timer.Stop();
            anchor = caret;
            motion.Clear();
            Invalidate();
        }

        internal bool Animating(double now)
        {
            return motion.Active(now) || (Selected > 0 && now - changed < NavigationMotion.Settle);
        }

        int Index(int row, int col)
        {
            int pos = Math.Max(0, Math.Min(col, Lines[row].Length));
            for (int i = 0; i < row; i++)
                pos += Lines[i].Length + 1;
            return pos;
        }

        int Row(int pos)
        {
            for (int y = 3; y > 0; y--)
                if (pos >= Index(y, 0))
                    return y;
            return 0;
        }

        internal Rectangle Cell(int pos)
        {
            int y = Row(pos);
            return new Rectangle(LeftMargin + (pos - Index(y, 0)) * cell,
                                 TopMargin + y * Pitch + (Pitch - mono.Height) / 2, cell, mono.Height);
        }

        int Word(int index, bool left)
        {
            int row = Row(index), start = Index(row, 0), col = index - start;
            string line = Lines[row];
            if (left)
            {
                if (col == 0)
                    return Math.Max(0, index - 1);
                while (col > 0 && line[col - 1] == ' ')
                    col--;
                while (col > 0 && line[col - 1] != ' ')
                    col--;
            }
            else
            {
                if (col == line.Length)
                    return Math.Min(index + 1, Last);
                while (col < line.Length && line[col] != ' ')
                    col++;
                while (col < line.Length && line[col] == ' ')
                    col++;
            }
            return start + col;
        }

        internal void Navigate(NavigationStep step, double now)
        {
            if (!step.Valid)
                return;
            int old = caret, row = Row(caret), col = caret - Index(row, 0);
            int d = step.Reverse ? -1 : 1;
            if (step.Page)
            {
                page = Math.Min(Pages.Length - 1, Math.Max(0, page + d));
                anchor = caret = Index(row, col);
                motion.Flip(ClientRectangle, step.Reverse, now, scale);
            }
            else
            {
                if (step.Key == 36 || step.Key == 35)
                    caret = step.Control ? (step.Reverse ? 0 : Last)
                                         : Index(row, step.Reverse ? 0 : Lines[row].Length);
                else if (step.Key == 38 || step.Key == 40)
                    caret = Index(Math.Max(0, Math.Min(3, row + d)), step.Control ? 0 : col);
                else if (!step.Extend && Selected > 0)
                    caret = step.Reverse ? Math.Min(anchor, caret) : Math.Max(anchor, caret);
                else
                    caret = step.Control ? Word(caret, step.Reverse) : Math.Max(0, Math.Min(Last, caret + d));
                if (!step.Extend)
                    anchor = caret;
                if (caret != old)
                {
                    changed = now;
                    motion.Travel(NavigationMotion.Tip(Cell(old)), NavigationMotion.Tip(Cell(caret)), step,
                                  now, scale);
                }
            }
            Invalidate();
        }

        internal void SelectPoint(Point location, bool dragging, double now)
        {
            int y = Math.Max(0, Math.Min(3, (location.Y - TopMargin) / Pitch));
            int at = Index(y, (location.X - LeftMargin + cell / 2) / cell);
            if (!dragging)
                anchor = at;
            if (at != caret)
                changed = now;
            caret = at;
            motion.Clear();
            Invalidate();
        }

        internal Rectangle[] Rows()
        {
            var result = new List<Rectangle>(4);
            if (anchor != caret)
                for (int i = 0; i < 4; i++)
                {
                    int first = Math.Max(Index(i, 0), Math.Min(anchor, caret));
                    int end = Math.Min(Index(i, Lines[i].Length), Math.Max(anchor, caret));
                    if (first >= end)
                        continue;
                    Rectangle r = Cell(first);
                    r.Width = cell * (end - first);
                    result.Add(r);
                }
            if (anchor < caret)
                result.Reverse();
            return result.ToArray();
        }

        protected override bool IsInputKey(Keys data)
        {
            int k = (int)(data & Keys.KeyCode);
            return (k >= 33 && k <= 40) || k == 27 || base.IsInputKey(data);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Alt)
                return;
            if (e.KeyCode == Keys.Escape)
            {
                Stop();
                return;
            }
            var step = new NavigationStep(e.KeyValue, e.Control, e.Shift);
            if (!step.Valid)
                return;
            Navigate(step, clock.Elapsed.TotalSeconds);
            timer.Start();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left)
                return;
            drag = true;
            SelectPoint(e.Location, false, clock.Elapsed.TotalSeconds);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!drag || e.Button != MouseButtons.Left)
                return;
            SelectPoint(e.Location, true, clock.Elapsed.TotalSeconds);
            timer.Start();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && drag)
            {
                SelectPoint(e.Location, true, clock.Elapsed.TotalSeconds);
                timer.Start();
                drag = false;
            }
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Stop();
            base.OnLostFocus(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Stop();
            base.OnMouseWheel(e);
        }

        protected override void OnResize(EventArgs e)
        {
            Stop();
            base.OnResize(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintAt(e.Graphics, clock.Elapsed.TotalSeconds);
        }

        internal void PaintAt(Graphics g, double now)
        {
            Theme theme = Themes.Current;
            bool hc = SystemInformation.HighContrast;
            Color bright = hc ? SystemColors.WindowText : theme.Accent;
            var text = hc ? SystemColors.WindowText : Color.FromArgb(232, 233, 245);
            var dim = hc ? text : Color.FromArgb(167, 176, 202);
            g.Clear(hc ? SystemColors.Window : Color.FromArgb(24, 27, 40));
            const TextFormatFlags plain =
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            var mid = plain | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
            int bar = Math.Max(1, TopMargin / 2);
            TextRenderer.DrawText(g, "FIELD NOTES    /    0" + (page + 1) + "    OF    03", title,
                                  new Rectangle(0, 4, Width, bar), bright, mid);
            TextRenderer.DrawText(g,
                                  "Move with arrows   ·   Ctrl jumps   ·   Shift or drag selects   ·   " +
                                      "Page Up / Down turns the page",
                                  Font, new Rectangle(0, bar, Width, bar), dim, mid);
            var rows = Rows();
            using (var ink = new SolidBrush(hc ? SystemColors.Highlight
                                               : Color.FromArgb(49, 65, 100))) foreach (var r in rows)
                g.FillRectangle(ink, r);
            for (int y = 0; y < 4; y++)
            {
                int begin = Index(y, 0);
                var f = Cell(begin);
                TextRenderer.DrawText(g, (y + 1).ToString("00"), Font,
                                      new Rectangle(f.Left - cell * 6, f.Top, cell * 4, f.Height), dim, mid);
                for (int x = 0; x < Lines[y].Length; x++)
                {
                    int n = begin + x;
                    bool selected = n >= Math.Min(anchor, caret) && n < Math.Max(anchor, caret);
                    var b = Cell(n);
                    TextRenderer.DrawText(g, Lines[y][x].ToString(), mono, b.Location,
                                          selected && hc ? SystemColors.HighlightText : text, plain);
                }
            }
            double age = Math.Max(0, now - changed);
            SelectionLight.Draw(g, rows, Math.Min(age, NavigationMotion.Settle),
                                NavigationMotion.Glow(age) * (Intensity == 0 ? .62 : 1), scale,
                                caret < anchor);
            var cursor = Cell(caret);
            using (var pen = new Pen(bright, Math.Max(1, 1.65f * scale)))
                g.DrawLine(pen, cursor.Left, cursor.Top, cursor.Left, cursor.Bottom);
            motion.Paint(g, now, scale, Intensity);
            TextRenderer.DrawText(
                g, "Home and End work too.    Press Esc to clear.    No typing charge or sound.", Font,
                new Rectangle(0, Height - TopMargin, Width, TopMargin), dim, mid);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                mono.Dispose();
                title.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;

namespace WispDesktop
{
    // Background, geometry-only fallback for controls such as Windows Terminal.
    // A single outstanding query bounds work even if another app stops responding.
    // No keystrokes, text, selection content, control names or pixels are requested.
    internal sealed class CaretLocator
    {
        [DllImport("user32.dll")]
        static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);

        internal sealed class Reading
        {
            internal IntPtr owner;
            internal Rectangle cell;
            internal bool blocked, ink, highlight, backwards;
            internal Rectangle[] rows;
            internal Point tip;
            internal Rectangle panel;
            internal int ticket;
            internal double when;
        }

        int ticket, busy;
        Reading ready;

        internal void Cancel()
        {
            unchecked
            {
                ticket++;
            }
            Interlocked.Exchange(ref ready, null);
        }

        internal bool Pending
        {
            get {
                return Interlocked.CompareExchange(ref busy, 0, 0) != 0;
            }
        }

        internal bool Request(IntPtr front, double now, bool ink = false)
        {
            return Begin(new Reading { owner = front, ink = ink, ticket = ticket, when = now });
        }

        internal bool Highlight(IntPtr front, double now, Point tip, Rectangle panel, bool backwards)
        {
            return Begin(new Reading { owner = front, when = now, ticket = ticket, highlight = true,
                                       panel = panel, tip = tip, backwards = backwards });
        }

        bool Begin(Reading work)
        {
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0)
                return false;
            if (ThreadPool.QueueUserWorkItem(Probe, work))
                return true;
            Interlocked.Exchange(ref busy, 0);
            return false;
        }

        void Probe(object state)
        {
            Reading work = (Reading)state;
            IntPtr before = SetThreadDpiAwarenessContext(new IntPtr(-4));
            try
            {
                Locate(work);
            }
            catch (Exception)
            {
                work.blocked = true;
                work.cell = Rectangle.Empty;
                work.rows = null;
            }
            finally
            {
                SetThreadDpiAwarenessContext(before);
                Interlocked.Exchange(ref ready, work);
                Interlocked.Exchange(ref busy, 0);
            }
        }

        internal Reading Take(IntPtr front, double now)
        {
            var r = Interlocked.Exchange(ref ready, null);
            return r == null || r.owner != front || r.ticket != ticket || now < r.when || now - r.when > .155
                       ? null
                       : r;
        }

        static Rectangle Single(System.Windows.Automation.Text.TextPatternRange r, bool trailing)
        {
            var all = r.GetBoundingRectangles();
            if (all == null || all.Length != 1)
                return Rectangle.Empty;
            var b = all[0];
            if (b.IsEmpty || !(b.Height >= 4 && b.Height <= 155 && b.Width >= 0 && b.Width <= 160) ||
                Math.Abs(b.Left) > 250000 || Math.Abs(b.Top) > 250000)
                return Rectangle.Empty;
            int x = (int)Math.Round(trailing ? b.Right : b.Left), y = (int)Math.Round(b.Top);
            return new Rectangle(x, y, Math.Max(1, (int)Math.Round(b.Width)), (int)Math.Round(b.Height));
        }

        internal static bool AllowsGeometry(AutomationElement first, AutomationElement current)
        {
            return current != null && System.Windows.Automation.Automation.Compare(first, current) &&
                   FieldGuard.Classify(current) == FieldGuard.Verdict.Safe;
        }

        internal static void Locate(Reading dst)
        {
            var front = dst.owner;
            if (front == IntPtr.Zero || Native.GetForegroundWindow() != front)
                return;
            uint pid;
            if (GetWindowThreadProcessId(front, out pid) == 0)
                return;
            var focus = AutomationElement.FocusedElement;
            if (FieldGuard.Classify(focus) != FieldGuard.Verdict.Safe)
            {
                dst.blocked = true;
                return;
            }
            if (focus.Current.ProcessId != (int)pid)
                return;
            object pattern;
            if (!focus.TryGetCurrentPattern(System.Windows.Automation.TextPattern.Pattern, out pattern))
                return;
            var tp = (System.Windows.Automation.TextPattern)pattern;
            var selection = tp.GetSelection();
            if (selection == null || selection.Length != 1)
                return;
            var r = selection[0];
            var begin = System.Windows.Automation.Text.TextPatternRangeEndpoint.Start;
            var end = System.Windows.Automation.Text.TextPatternRangeEndpoint.End;
            var unit = System.Windows.Automation.Text.TextUnit.Character;
            if (dst.highlight)
            {
                if (r.CompareEndpoints(begin, r, end) == 0)
                    return;
                var bounds = r.GetBoundingRectangles();
                Native.Rect outer;
                if (bounds == null || bounds.Length == 0 || Native.GetForegroundWindow() != front ||
                    !Native.GetWindowRect(front, out outer))
                    return;
                var same = AutomationElement.FocusedElement;
                if (!AllowsGeometry(focus, same))
                {
                    dst.blocked = true;
                    return;
                }
                var clip = Rectangle.Intersect(
                    dst.panel, Rectangle.FromLTRB(outer.left, outer.top, outer.right, outer.bottom));
                dst.rows = SelectionGlow.Near(bounds, dst.tip, clip);
                return;
            }
            // Manipulate only a local range, never the editor's selection.
            if (r.CompareEndpoints(begin, r, end) != 0)
                return;
            Rectangle b = Rectangle.Empty;
            if (dst.ink)
            {
                var glyph = r.Clone();
                if (glyph.MoveEndpointByUnit(begin, unit, -1) == -1)
                    b = Single(glyph, true);
                if (b.Width < 2 || b.Width > b.Height * 2)
                    b = Rectangle.Empty;
            }
            if (b.IsEmpty)
                b = Single(r, false);
            if (b.IsEmpty || b.Width > Math.Max(3, b.Height))
            {
                // A collapsed terminal range has no bounding box. The next cell starts
                // at that exact insertion point. At the end of the line use the previous edge.
                var after = r.Clone();
                b = after.MoveEndpointByUnit(end, unit, 1) == 1 ? Single(after, false) : Rectangle.Empty;
                if (b.IsEmpty || b.Width > b.Height * 2)
                {
                    var previous = r.Clone();
                    b = previous.MoveEndpointByUnit(begin, unit, -1) == -1 ? Single(previous, true)
                                                                           : Rectangle.Empty;
                }
            }
            if (b.IsEmpty || b.Width > b.Height * 2 || Native.GetForegroundWindow() != front)
                return;
            // Some terminal providers set the keyboard-focus flag inconsistently.
            // Re-resolve the same focused object instead of trusting a stale range.
            var live = AutomationElement.FocusedElement;
            if (!AllowsGeometry(focus, live))
            {
                dst.blocked = true;
                return;
            }
            var frame = focus.Current.BoundingRectangle;
            Native.Rect window;
            if (!Native.GetWindowRect(front, out window))
                return;
            var mid = new Point(b.X, b.Y + b.Height / 2);
            if (mid.X < window.left || mid.X > window.right || mid.Y < window.top || mid.Y >= window.bottom)
                return;
            if (!frame.IsEmpty && (mid.X < frame.Left - 1 || mid.X > frame.Right + 1 || mid.Y < frame.Top ||
                                   mid.Y >= frame.Bottom))
                return;
            IntPtr panel = Native.MonitorFromPoint(mid, 0);
            if (panel == IntPtr.Zero)
                return;
            dst.cell = LetterDust.Cell(mid, b.Height, b.Width, Native.Scale(panel));
        }
    }
}

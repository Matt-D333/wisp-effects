// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

namespace WispDesktop
{
    internal sealed partial class TaskInlay : IDisposable
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")]
        static extern IntPtr GetAncestor(IntPtr h, uint mode);
        [DllImport("user32.dll")]
        static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("user32.dll")]
        static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr h, uint which);

        sealed class Target
        {
            internal IntPtr handle;
            internal Rectangle area;
            internal float scale;
            internal Rectangle[] gaps = new Rectangle[0];
        }

        sealed class View : IDisposable
        {
            internal Layer layer;
            internal bool used;
            internal Target drawn;
            internal bool dim;
            internal double nextSignal;

            internal View(int index)
            {
                layer = new Layer("Wisp Inlay " + index);
            }

            public void Dispose()
            {
                layer.Dispose();
            }
        }

        static bool Locate(IntPtr h, out Rectangle area, out float scale)
        {
            area = Rectangle.Empty;
            scale = 1;
            Native.Rect r;
            if (h == IntPtr.Zero || !IsWindowVisible(h) || !Native.GetWindowRect(h, out r))
                return false;
            uint dpi = GetDpiForWindow(h);
            scale = Math.Max(1, Math.Min(3, dpi / 96f));
            area = Rectangle.FromLTRB(r.left, r.top, r.right, r.bottom);
            Native.Monitor m = new Native.Monitor();
            m.size = Marshal.SizeOf(m);
            if (!Native.GetMonitorInfo(Native.MonitorFromWindow(h, 0), ref m))
                return false;
            return area.Width >= 320 * scale && area.Height >= 42 * scale && area.Height <= 85 * scale &&
                   Math.Abs(area.Bottom - m.bounds.bottom) <= 1;
        }

        static List<Target> LocateBars()
        {
            List<Target> result = new List<Target>();
            foreach (string name in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
            {
                IntPtr h = IntPtr.Zero;
                for (int i = 0; i < 10; i++)
                {
                    h = FindWindowEx(IntPtr.Zero, h, name, null);
                    if (h == IntPtr.Zero)
                        break;
                    Target t = new Target { handle = h };
                    if (Locate(h, out t.area, out t.scale))
                        result.Add(t);
                }
            }
            return result;
        }

        internal static Rectangle[] Spaces(int width, int height, float s, List<Rectangle> taken)
        {
            var empty = new List<Rectangle>();
            // Fail closed if shell layout information is missing or implausible.
            if (taken.Count < 3)
                return empty.ToArray();
            taken.Sort(delegate(Rectangle a, Rectangle b) { return a.Left.CompareTo(b.Left); });
            int padding = (int)Math.Ceiling(7 * s);
            int left = 0;
            foreach (var slot in taken)
            {
                if (left > 0 && slot.Left - left >= (int)(58 * s))
                {
                    var gap = Rectangle.FromLTRB(left + padding, 0, slot.Left - padding, height);
                    if (gap.Width > 0 && gap.Right <= width)
                        empty.Add(gap);
                }
                left = Math.Max(left, slot.Right);
            }
            return empty.ToArray();
        }

        // Request control rectangles only. Do not ask the shell for labels or values.
        static void Measure(Target t)
        {
            var root = System.Windows.Automation.AutomationElement.FromHandle(t.handle);
            var cache = new System.Windows.Automation.CacheRequest();
            cache.AutomationElementMode = System.Windows.Automation.AutomationElementMode.None;
            cache.Add(System.Windows.Automation.AutomationElement.BoundingRectangleProperty);
            cache.Add(System.Windows.Automation.AutomationElement.ControlTypeProperty);
            var slots = new List<Rectangle>();
            var a = t.area;
            using (cache.Activate())
            {
                var list = root.FindAll(System.Windows.Automation.TreeScope.Descendants,
                                        System.Windows.Automation.Condition.TrueCondition);
                foreach (System.Windows.Automation.AutomationElement e in list)
                {
                    var r = e.Cached.BoundingRectangle;
                    if (r.IsEmpty || r.Width <= 0 || r.Height <= 0 || r.Right <= a.Left ||
                        r.Left >= a.Right || r.Top >= a.Bottom || r.Bottom <= a.Top)
                        continue;
                    if (e.Cached.ControlType == System.Windows.Automation.ControlType.Pane)
                        continue;
                    slots.Add(Rectangle.FromLTRB(Math.Max(0, (int)Math.Floor(r.Left) - a.Left), 0,
                                                 Math.Min(a.Width, (int)Math.Ceiling(r.Right) - a.Left),
                                                 a.Height));
                }
            }
            t.gaps = Spaces(a.Width, a.Height, t.scale, slots);
        }

        sealed class Survey
        {
            internal double expires;
            internal volatile List<Target> result;
        }

        readonly List<View> views = new List<View>();
        Survey pending;
        List<Target> bars;
        double due, checkedAt, expires, holdUntil;
        IntPtr last;
        bool active;

        static void Scan(object state)
        {
            var survey = (Survey)state;
            IntPtr prev = SetThreadDpiAwarenessContext(new IntPtr(-4));
            try
            {
                var found = LocateBars();
                foreach (var t in found)
                {
                    try
                    {
                        Measure(t);
                    }
                    catch (Exception)
                    {
                        t.gaps = new Rectangle[0];
                    }
                }
                survey.result = found;
            }
            catch (Exception)
            {
                survey.result = new List<Target>();
            }
            finally
            {
                SetThreadDpiAwarenessContext(prev);
            }
        }

        void TakeSurvey(double now)
        {
            if (pending == null || pending.result == null)
                return;
            if (now < pending.expires)
            {
                bars = pending.result;
                expires = pending.expires;
            }
            pending = null;
        }

        static bool Same(Target a, Target b)
        {
            if (a == null || a.handle != b.handle || a.area != b.area || a.scale != b.scale ||
                a.gaps.Length != b.gaps.Length)
                return false;
            for (int i = 0; i < a.gaps.Length; i++)
                if (a.gaps[i] != b.gaps[i])
                    return false;
            return true;
        }

        static bool BelowTray(IntPtr layer, IntPtr tray)
        {
            for (int n = 0; n < 64; n++)
            {
                layer = GetWindow(layer, 3);
                if (layer == IntPtr.Zero)
                    return false;
                if (layer == tray)
                    return true;
            }
            return false;
        }

        static bool Exposed(Target t)
        {
            for (int k = 1; k <= 3; k++)
            {
                Point pt = new Point(t.area.Left + k * t.area.Width / 4, t.area.Top + t.area.Height / 2);
                if (GetAncestor(Native.WindowFromPoint(pt), 2) == t.handle)
                    return true;
            }
            return false;
        }

        // Keep only the existing artwork across a short foreground gap. Repeated
        // gaps cannot renew the deadline, draw new frames or start a shell survey.
        internal void Hold(double now)
        {
            if (!active)
                return;
            if (holdUntil == 0)
                holdUntil = now + .35;
            if (now >= holdUntil || now >= expires)
            {
                Step(now, false, false);
                return;
            }
            foreach (var view in views)
            {
                var t = view.drawn;
                if (view.layer.Displayed && (t == null || !Visible(t, Native.GetForegroundWindow())))
                    view.layer.Hide();
            }
        }

        static bool Visible(Target t, IntPtr front)
        {
            return !Native.Fullscreen(front, Native.MonitorFromWindow(t.handle, 0)) && Exposed(t);
        }

        internal void Step(double now, bool enabled, bool subtle)
        {
            if (holdUntil != 0)
                holdUntil = checkedAt = 0;
            if (!enabled)
            {
                if (active)
                {
                    foreach (View v in views)
                        v.layer.Hide();
                    active = false;
                    checkedAt = due = 0;
                    bars = null;
                }
                // A shell query can outlive pause. Let it finish without reusing its gaps.
                if (pending != null)
                    pending.expires = 0;
                return;
            }
            if (now < checkedAt)
                return;
            checkedAt = now + .24;
            active = true;
            var front = Native.GetForegroundWindow();
            if (front != last)
            {
                last = front;
                due = Math.Min(due, now + .18);
            }
            TakeSurvey(now);
            if (pending == null && now >= due)
            {
                due = now + 1.75;
                pending = new Survey { expires = now + 5 };
                if (!ThreadPool.QueueUserWorkItem(Scan, pending))
                    pending = null;
            }
            foreach (var view in views)
                view.used = false;
            if (bars != null && now < expires)
            {
                for (int j = 0; j < bars.Count; j++)
                {
                    var t = bars[j];
                    Rectangle fresh;
                    float s;
                    if (!Locate(t.handle, out fresh, out s) || fresh != t.area || s != t.scale)
                    {
                        due = 0;
                        continue;
                    }
                    if (!Visible(t, front))
                        continue;
                    while (views.Count <= j)
                        views.Add(new View(views.Count));
                    var v = views[j];
                    v.used = true;
                    if (!v.layer.Displayed || !Same(v.drawn, t) || v.dim != subtle ||
                        (Themes.Current.Design.InlayInterval > 0 && !subtle && now >= v.nextSignal))
                    {
                        Inlay.Draw(v.layer.Begin(t.area), t.area, t.scale, t.gaps, subtle, subtle ? 0 : now);
                        v.nextSignal = now + Themes.Current.Design.InlayInterval;
                        v.layer.Present(t.area);
                        v.drawn = t;
                        v.dim = subtle;
                    }
                    // Explorer can raise a tray after the user clicks it.
                    if (v.layer.Displayed && BelowTray(v.layer.Handle, t.handle))
                        Native.SetWindowPos(v.layer.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
                }
            }
            foreach (var view in views)
                if (!view.used)
                    view.layer.Hide();
        }

        public void Dispose()
        {
            foreach (var v in views)
                v.Dispose();
            views.Clear();
        }
    }
}

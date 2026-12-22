// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // Revalidate a small set of rectangles after a real drag. Never infer
    // text positions from a pointer path if the provider has no geometry.
    internal sealed class SelectionGlow : IDisposable
    {
        const int MaxLines = 10;
        internal const double Hold = 2.65, Fade = .86;
        readonly CaretLocator locator = new CaretLocator();
        Layer light;
        IntPtr owner;
        Rectangle[] rows;
        Point origin, lastTip;
        double began, queryAt, lastRead, released = -1, lastFrame, lastChange;
        bool backwards, pulled, retry, anchored, settled;
        internal bool Keyboard { get; private set; }
        internal bool Allowed;
        IntPtr child;
        int[] identity;
        double pendingUntil;

        internal void AwaitExtension(double now)
        {
            if (!Keyboard)
                return;
            locator.Cancel();
            if (light != null)
                light.Hide();
            rows = null;
            anchored = settled = false;
            pendingUntil = now + .155;
        }

        Rectangle endpoint;
        bool Persistent
        {
            get {
                return child != IntPtr.Zero;
            }
        }
        int misses;
        internal bool Anchored
        {
            get {
                return anchored && rows != null;
            }
        }
        internal bool Active
        {
            get {
                return owner != IntPtr.Zero;
            }
        }

        internal static double Afterglow(double time)
        {
            double v = Math.Max(0, Math.Min(1, (time - Hold) / Fade));
            return 1 - v * v * (3 - 2 * v);
        }

        internal static bool Same(Rectangle[] a, Rectangle[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i])
                    return false;
            return true;
        }

        internal static Rectangle[] Near(System.Windows.Rect[] bounds, Point tip, Rectangle clip)
        {
            if (bounds == null || bounds.Length == 0 || bounds.Length > 1024 || !clip.Contains(tip))
                return null;
            int picked = 0;
            var order = new int[MaxLines];
            var hits = new Rectangle[MaxLines];
            foreach (var b in bounds)
            {
                if (b.IsEmpty || !(b.Width >= 1 && b.Width <= 50000 && b.Height >= 4 && b.Height <= 130) ||
                    !(b.Top >= -250000 && b.Left >= -250000 && b.Right <= 250000 && b.Bottom <= 250000))
                    continue;
                var box = Rectangle.Intersect(
                    clip, Rectangle.FromLTRB((int)Math.Floor(b.Left), (int)Math.Floor(b.Top),
                                             (int)Math.Ceiling(b.Right), (int)Math.Ceiling(b.Bottom)));
                if (box.Width < 1 || box.Height < 4)
                    continue;
                int dy = Math.Max(0, Math.Max(tip.Y - box.Bottom, box.Top - tip.Y));
                int dx = Math.Max(0, Math.Max(tip.X - box.Right, box.Left - tip.X));
                if (dy > Math.Min(270, MaxLines * box.Height + 5) || dx > 260)
                    continue;
                // Keep this an accent even if a whole paragraph or a very long
                // unwrapped line is selected. Do not allocate a full-screen DIB.
                var near = new Rectangle(tip.X - 1220, tip.Y - 275, 2440, 550);
                box = Rectangle.Intersect(near, box);
                if (box.Width < 1 || box.Height < 4)
                    continue;
                int rank = 4 * dy + dx;
                int put = picked;
                while (put > 0 && order[put - 1] > rank)
                {
                    if (put < MaxLines)
                    {
                        hits[put] = hits[put - 1];
                        order[put] = order[put - 1];
                    }
                    put--;
                }
                if (put < MaxLines)
                {
                    order[put] = rank;
                    hits[put] = box;
                    picked = Math.Min(MaxLines, picked + 1);
                }
            }
            // Never decorate a selection left over from a previous interaction.
            if (picked == 0 || order[0] > Math.Max(18, hits[0].Height * 2))
                return null;
            Array.Resize(ref hits, picked);
            return hits;
        }

        internal bool Blocked { get; private set; }

        internal void Clear()
        {
            if (owner != IntPtr.Zero)
                locator.Cancel();
            owner = IntPtr.Zero;
            anchored = pulled = retry = settled = Keyboard = false;
            child = IntPtr.Zero;
            identity = null;
            pendingUntil = 0;
            endpoint = Rectangle.Empty;
            misses = 0;
            rows = null;
            released = -1;
            queryAt = lastRead = lastFrame = lastChange = 0;
            if (light != null)
                light.Hide();
        }

        internal void CancelKeyboard()
        {
            if (Keyboard)
                Clear();
        }

        internal void Extend(IntPtr front, IntPtr control, Rectangle cell, bool reverse, double now)
        {
            if (!Allowed || control == IntPtr.Zero || front == IntPtr.Zero || cell.IsEmpty)
            {
                Clear();
                return;
            }
            if (!Keyboard || front != owner || control != child)
                Clear();
            else
                locator.Cancel();
            owner = front;
            pendingUntil = 0;
            child = control;
            endpoint = cell;
            Keyboard = pulled = retry = true;
            anchored = settled = false;
            rows = null;
            if (light != null)
                light.Hide();
            misses = 0;
            lastTip = new Point(cell.X, cell.Y + cell.Height / 2);
            backwards = reverse;
            began = lastChange = released = queryAt = now;
        }

        internal void ValidateKeyboard(IntPtr front, IntPtr control, Rectangle cell, Rectangle screen,
                                       float dpi, bool subtle, double now)
        {
            Blocked = false;
            if (!Keyboard)
                return;
            if (pendingUntil > 0 && Allowed && owner == front && control == child && now <= pendingUntil)
                return;
            if (pendingUntil > 0 || !Allowed || owner != front || control != child || cell != endpoint)
            {
                Clear();
                return;
            }
            Step(front, lastTip, screen, dpi, false, false, true, subtle, now, control);
        }

        internal bool Awaiting
        {
            get {
                return pendingUntil > 0;
            }
        }

        internal static bool Matches(int[] original, int[] sample)
        {
            if (sample == null || sample.Length == 0 || sample.Length > 128)
                return false;
            if (original == null)
                return true;
            if (original.Length != sample.Length)
                return false;
            for (int i = 0; i < sample.Length; i++)
                if (original[i] != sample[i])
                    return false;
            return true;
        }

        internal bool Accept(CaretLocator.Reading r, bool down, double now)
        {
            Blocked = r.blocked;
            if (Blocked ||
                (Persistent && r.rows != null && (r.child != child || !Matches(identity, r.identity))) ||
                (anchored && !Same(rows, r.rows)))
            {
                Clear();
                return false;
            }
            if (r.rows != null)
            {
                if (Persistent)
                    identity = r.identity;
                if (rows == null)
                    lastFrame = 0;
                rows = r.rows;
                anchored = released >= 0;
                backwards = r.backwards;
                lastRead = now;
                misses = 0;
            }
            else if (++misses > 1 || !down || Persistent)
                rows = null;
            return true;
        }

        internal void Step(IntPtr front, Point p, Rectangle screen, float dpi, bool down, bool fresh,
                           bool dragging, bool subtle, double now, IntPtr control = default(IntPtr))
        {
            Blocked = false;
            if ((front != owner || (Persistent && control != child)) && owner != IntPtr.Zero)
                Clear();
            if (fresh && down && front != IntPtr.Zero)
            {
                Clear();
                owner = front;
                child = Allowed ? control : IntPtr.Zero;
                origin = lastTip = p;
                began = lastChange = now;
            }
            if (owner == IntPtr.Zero)
                return;
            if (!down && released < 0)
            {
                if (!pulled)
                {
                    Clear();
                    return;
                }
                released = now;
                // Get one fresh, settled reading at the release endpoint.
                locator.Cancel();
                lastTip = p;
                queryAt = now;
                retry = true;
            }
            if (released >= 0 && ((!Persistent && now - released >= Hold + Fade) || down))
            {
                Clear();
                return;
            }
            pulled |= dragging;
            if (Persistent && anchored && (now < lastRead || now - lastRead > .36))
            {
                Clear();
                return;
            }
            if (!pulled || (!Keyboard && now - began < .042))
                return;
            bool moved = p != lastTip;
            if (moved && down)
            {
                lastTip = p;
                lastChange = now;
                retry = true;
            }
            var r = locator.Take(front, now);
            if (r != null && !Accept(r, down, now))
                return;
            bool settling = down && now - lastChange < .22;
            if (!locator.Pending && now >= queryAt &&
                (retry || settling || rows != null || (!down && misses < 2 && now - released < .24)))
            {
                bool back = Keyboard                                   ? backwards
                            : Math.Abs(origin.Y - lastTip.Y) < 9 * dpi ? lastTip.X < origin.X
                                                                       : lastTip.Y < origin.Y;
                if (locator.Highlight(front, now, lastTip, screen, back, child, identity))
                {
                    queryAt = now + (settling ? .055 : .17);
                    retry = false;
                }
            }
            if (rows == null || now - lastRead > (settling ? .23 : .36))
            {
                if (light != null)
                    light.Hide();
                if (!down && now - released > .37)
                    Clear();
                return;
            }
            if (settled || now - lastFrame < (subtle ? .052 : .032))
                return;
            if (light == null)
                light = new Layer("Wisp selection");
            Rectangle area = rows[0];
            for (int i = 1; i < rows.Length; i++)
                area = Rectangle.Union(area, rows[i]);
            area.Inflate((int)Math.Ceiling(16 * dpi), (int)Math.Ceiling(10 * dpi));
            area = Rectangle.Intersect(area, screen);
            if (area.IsEmpty || area.Width <= 0 || area.Height <= 0)
            {
                Clear();
                return;
            }
            double alpha = (subtle ? .57 : .97) * Math.Min(1, (now - began) / .10);
            double phase = now - began;
            if (released >= 0 && Persistent)
            {
                phase = Math.Min(now - released, NavigationMotion.Settle);
                settled = phase >= NavigationMotion.Settle;
                alpha *= NavigationMotion.Glow(phase);
            }
            else if (released >= 0)
                alpha *= Afterglow(now - released);
            SelectionLight.Draw(light.Begin(area), rows, phase, alpha, dpi, backwards);
            if (Persistent)
            {
                IntPtr current;
                if (Native.GetForegroundWindow() != owner || InteractionEffects.ProtectedInput(owner, out current) ||
                    child != current)
                {
                    Blocked = true;
                    Clear();
                    return;
                }
            }
            light.Present(area);
            lastFrame = now;
        }

        public void Dispose()
        {
            Clear();
            if (light != null)
                light.Dispose();
        }
    }

    // Only short strokes just outside the highlighted text. Nothing is
    // sampled from the desktop. The guide and live layer use the same painter.
    internal static class SelectionLight
    {
        internal static float AccentScale(int height, float scale)
        {
            // Allow five units for the tallest corner plus antialiasing inside the outer third of a line.
            return Math.Min(scale, Math.Max(.15f, (height / 3 - .85f) / 5));
        }

        internal static void Draw(Graphics g, Rectangle[] boxes, double age, double amount, float scale,
                                  bool reverse)
        {
            if (boxes == null || amount <= .004)
                return;
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // A line can wrap flush against the next one. Mask all glyph
            // interiors before drawing a single halo, including adjacent runs.
            foreach (var area in boxes)
            {
                int inset = Math.Min(2, Math.Max(1, area.Height / 8));
                if (area.Width > 2 && area.Height > 2 * inset)
                    g.ExcludeClip(
                        new Rectangle(area.X + 1, area.Y + inset, area.Width - 2, area.Height - 2 * inset));
            }
            Themes.Current.Design.DrawSelection(g, boxes, age, amount, scale, reverse);
            g.Restore(state);
        }
    }
}

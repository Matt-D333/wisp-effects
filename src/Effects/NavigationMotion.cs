// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    // A position and direction, never a character. Virtual keys 33..40
    // are the page, end, home and arrow keys on Windows.
    internal struct NavigationStep
    {
        internal readonly int Key;
        internal readonly bool Extend, Control;
        internal bool Valid
        {
            get {
                return Key != 0;
            }
        }
        internal bool Page
        {
            get {
                return Key == 33 || Key == 34;
            }
        }
        internal bool Jump
        {
            get {
                return Control || Key == 35 || Key == 36;
            }
        }
        internal bool Reverse
        {
            get {
                return Key == 33 || Key == 36 || Key == 37 || Key == 38;
            }
        }

        internal bool Same(NavigationStep other)
        {
            return Key == other.Key && Control == other.Control && Extend == other.Extend;
        }

        internal NavigationStep(int key, bool control, bool shift)
        {
            Key = key >= 33 && key <= 40 && !(key <= 34 && (control || shift)) ? key : 0;
            Control = control;
            Extend = shift;
        }
    }

    // One head per view. A held key retargets the current stroke rather than
    // spawning a trail per repeat. Page turns stay inside one narrow margin.
    internal sealed class NavigationMotion
    {
        internal const double Arrow = .230, Sweep = .320, Turn = .255, Settle = .85;
        PointF from, to;
        double began, span;
        int direction;
        const double TravelFraction = .41;
        bool page, jump;

        internal bool Active(double now)
        {
            return span > 0 && now >= began && now - began < span;
        }

        internal void Clear()
        {
            span = 0;
        }

        internal static double Glow(double age)
        {
            return .43 + .57 * (1 - Marks.Smooth((age - .18) / (Settle - .18)));
        }

        internal static Point Tip(Rectangle box)
        {
            return new Point(box.Left, box.Bottom - 2);
        }

        internal PointF Head(double now)
        {
            double t = Marks.Smooth((now - began) / (span * TravelFraction));
            return new PointF((float)(from.X + (to.X - from.X) * t), (float)(from.Y + (to.Y - from.Y) * t));
        }

        internal void Travel(Point start, Point end, NavigationStep step, double now, float scale)
        {
            if (!step.Valid || step.Page || start == end)
                return;
            from = !page && Active(now) ? Head(now) : start;
            to = end;
            double dx = from.X - to.X, dy = from.Y - to.Y;
            double f = Math.Min(1, scale * (step.Jump ? 72 : 27) / Math.Max(1, Math.Sqrt(dx * dx + dy * dy)));
            from = new PointF(to.X + (float)(dx * f), to.Y + (float)(dy * f));
            jump = step.Jump;
            span = jump ? Sweep : Arrow;
            page = false;
            began = now;
        }

        internal void Flip(Rectangle view, bool reverse, double now, float scale)
        {
            int sign = reverse ? -1 : 1;
            if (page && Active(now) && direction == sign && now - began < Turn * .79)
                return;
            page = true;
            direction = sign;
            began = now;
            span = Turn;
            float half = Math.Min(view.Height * .38f, 240 * scale);
            float y = view.Top + view.Height * .5f;
            from = new PointF(view.Right - 9 * scale, y - sign * half);
            to = new PointF(from.X, y + sign * half);
        }

        internal Rectangle Clip(float scale, Rectangle view)
        {
            int pad = (int)Math.Ceiling((page ? 12 : 14) * scale);
            return Rectangle.Intersect(view,
                                       Rectangle.FromLTRB((int)Math.Floor(Math.Min(from.X, to.X)) - pad,
                                                          (int)Math.Floor(Math.Min(from.Y, to.Y)) - pad,
                                                          (int)Math.Ceiling(Math.Max(from.X, to.X)) + pad,
                                                          (int)Math.Ceiling(Math.Max(from.Y, to.Y)) + pad));
        }

        internal void Paint(Graphics g, double now, float scale, int intensity)
        {
            if (!Active(now))
                return;
            double u = (now - began) / span;
            double t = Marks.Smooth(u / (page ? 1 : TravelFraction));
            double alpha = intensity == 0 ? .40 : intensity == 2 ? 1 : page ? .84 : .93;
            alpha *= (1 - Marks.Smooth((u - (page ? .68 : .39)) / (page ? .32 : .61)));
            if (page)
                alpha *= Marks.Smooth(u / .22);
            using (var marks = new Marks(g))
            {
                double settle = page || intensity == 0 ? 0 : Marks.Smooth((u - .40) / .49);
                marks.Follow(from, to, t, alpha, scale, page, intensity == 0, settle);
                if (!page && intensity > 0)
                    marks.Landing(from, to, u, scale, jump, intensity == 2);
            }
        }
    }
}

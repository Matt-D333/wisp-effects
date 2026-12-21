// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // A short ribbon anchored to where the pointer actually travelled. The points
    // age in place. There is no floating badge or effect on a stationary hold.
    internal sealed class DragSilk
    {
        const double Tail = .46, Life = .32;
        const int Capacity = 48;
        readonly Point[] pos = new Point[Capacity];
        readonly double[] times = new double[Capacity], distance = new double[Capacity];
        int count, head;
        Point origin, tip;
        double start, lit, lastMove, up, lastTick, travel;
        float unit;
        bool held, flying, quiet;
        internal bool Active
        {
            get {
                return flying || up >= 0;
            }
        }
        internal bool Pulling
        {
            get {
                return flying;
            }
        }

        internal DragSilk()
        {
            Reset();
        }

        internal void Reset()
        {
            count = head = 0;
            up = -1;
            held = flying = false;
            travel = 0;
        }

        static double Ramp(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        static double Dist(Point a, Point b)
        {
            double dx = a.X - b.X, dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        static PointF Offset(PointF p, double x, double y)
        {
            return new PointF((float)(p.X + x), (float)(p.Y + y));
        }

        static Color C(int rgb, double a)
        {
            return Color.FromArgb((int)(Math.Max(0, Math.Min(1, a)) * 255), Color.FromArgb(rgb));
        }

        void Push(Point p, double now)
        {
            if (count > 0)
            {
                if (pos[head] == p)
                    return;
                if (now - times[head] > .13)
                {
                    // Preserve the point where the drag resumed without reviving old sparks.
                    count = 1;
                    times[head] = now - .014;
                }
                travel += Dist(p, pos[head]) / unit;
            }
            head = (head + 1) % Capacity;
            pos[head] = p;
            times[head] = now;
            distance[head] = travel;
            count = Math.Min(count + 1, Capacity);
        }

        internal void Step(Point p, float dpi, double now, bool down, bool fresh, bool subtle)
        {
            if (up >= 0 && (now - up >= Life || now < up || Dist(tip, p) > 360 * unit))
                Reset();
            if (held && (now - lastTick > .19 || now < lastTick || unit != dpi || Dist(tip, p) > 340 * dpi))
                Reset();
            if (down && (fresh || !held))
            {
                Reset();
                held = true;
                unit = dpi;
                quiet = subtle;
                start = lastMove = lastTick = now;
                origin = tip = p;
                Push(p, now);
                return;
            }
            if (!held)
                return;
            lastTick = now;
            if (tip != p)
            {
                tip = p;
                lastMove = now;
                Push(p, now);
            }
            if (!down)
            {
                held = false;
                if (flying && now - lastMove < Tail)
                {
                    up = now;
                    flying = false;
                }
                else
                    Reset();
                return;
            }
            if (!flying && Dist(p, origin) >= 7 * dpi && (now - start >= .045 || Dist(p, origin) >= 20 * dpi))
            {
                flying = true;
                lit = now;
            }
        }

        int Along(double now)
        {
            int n = 0;
            while (n < count)
            {
                int i = (head + Capacity - n) % Capacity;
                if (now - times[i] >= Tail || travel - distance[i] > 406)
                    break;
                n++;
            }
            return n;
        }

        internal Rectangle Bounds(double now)
        {
            if (!Active || now - lastMove >= Tail || (up >= 0 && now - up >= Life))
                return Rectangle.Empty;
            int n = Along(now), l = tip.X, t = tip.Y, r = l, b = t;
            if (n < 2)
                return Rectangle.Empty;
            for (int k = 1; k < n; k++)
            {
                Point p = pos[(head + Capacity - k) % Capacity];
                l = Math.Min(l, p.X);
                t = Math.Min(t, p.Y);
                r = Math.Max(r, p.X);
                b = Math.Max(b, p.Y);
            }
            int pad = (int)Math.Ceiling(24 * unit);
            return Rectangle.FromLTRB(l - pad, t - pad, r + pad + 1, b + pad + 1);
        }

        static void Stroke(Graphics g, Pen pen, PointF a, PointF b, float width, int color, double alpha)
        {
            pen.Color = C(color, alpha);
            pen.Width = width;
            g.DrawLine(pen, a, b);
        }

        internal void Paint(Graphics g, double now)
        {
            if (!Active)
                return;
            int n = Along(now);
            if (n < 2)
                return;
            double strength = Ramp((now - lit + .038) / .094) * (quiet ? .53 : 1);
            if (up >= 0)
                strength *= 1 - Ramp((now - up) / Life);
            if (strength < .002)
                return;
            float s = unit * (quiet ? .84f : 1);
            var mode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var marks = Themes.Original ? null : new Marks(g)) using (
                var pen = new Pen(Color.White)) using (var bead = new SolidBrush(Color.White))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                // Stable phase is based on distance travelled so bends stay put when the
                // pointer moves. Interpolate sparse samples for a fast sweep.
                PointF prev = tip, blue = tip, gold = tip;
                for (int k = 1; k < n; k++)
                {
                    int i = (head + Capacity - k) % Capacity, j = (i + 1) % Capacity;
                    double dx = pos[i].X - pos[j].X, dy = pos[i].Y - pos[j].Y;
                    double seg = Math.Max(1, Dist(pos[i], pos[j])), nx = -dy / seg, ny = dx / seg;
                    int steps = Math.Min(14, (int)Math.Ceiling(seg / (12 * unit)));
                    for (int m = 1; m <= steps; m++)
                    {
                        double f = (double)m / steps, d = distance[j] + (distance[i] - distance[j]) * f;
                        double age = (now - times[j] + (times[j] - times[i]) * f) / Tail;
                        double length = travel - d;
                        double heat =
                            strength * (1 - Ramp((age - .07) / .93)) * (1 - Ramp((length - 205) / 201));
                        double spread = (1.65 + 5.45 * Math.Sin(d * .055 + age * 2.4)) * Ramp(length / 32);
                        double curl = .52 * spread + 1.2 * Math.Cos(d * .032 + age * 5);
                        var at = Offset(pos[j], dx * f, dy * f);
                        var a = Offset(at, nx * s * spread, ny * s * spread);
                        var b = Offset(at, -nx * s * curl, -ny * s * curl);
                        if (marks != null)
                        {
                            if (heat > .004)
                                marks.Ribbon(prev, at, s, d, age, heat,
                                             m == steps && length > 9 && i % 3 == 1, up >= 0);
                            prev = at;
                            continue;
                        }
                        if (heat > .004)
                        {
                            float taper = s * (float)(.42 + .58 * heat);
                            Stroke(g, pen, prev, at, taper * 9.1f, 0x6c31ed, .13 * heat);
                            Stroke(g, pen, prev, at, taper * 4.5f, 0x893cfd, .36 * heat);
                            Stroke(g, pen, prev, at, taper * 1.94f, 0xc798ff, .88 * heat);
                            Stroke(g, pen, prev, at, taper * .82f, 0xfff1ff, .94 * heat);
                            Stroke(g, pen, blue, a, taper * 1.09f, 0x63e4ff, .91 * heat);
                            Stroke(g, pen, gold, b, taper * .89f, 0xffc472, .98 * heat);
                            // Distance-locked highlights and falling sparks, no ring around the tip.
                            if (length > 9 && m == steps && ((i % 4 == 1) || seg > 19 * unit) && heat > .11)
                            {
                                double phase = distance[i] * .67;
                                float px = (float)(a.X + s * (3 + 8 * age) * Math.Sin(phase)),
                                      py = (float)(a.Y + s * (5 * Math.Cos(phase) + 8 * age * age));
                                if (i % 8 == 1)
                                    Magic.Twinkle(g, px, py, taper * 2.7f, heat, true, true,
                                                  (int)(26 + age * 52));
                                else
                                {
                                    bead.Color = C(i % 2 == 1 ? 0xffd88a : 0x8af1ff, heat);
                                    g.FillEllipse(bead, px - taper, py - taper, taper * 1.98f, taper * 1.98f);
                                }
                            }
                        }
                        prev = at;
                        blue = a;
                        gold = b;
                    }
                }
            }
            g.SmoothingMode = mode;
        }
    }

}

// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    internal sealed class Field : IDisposable
    {
        struct Sparkle
        {
            public bool reverse, quiet;
            public double recall;
            public float x, y, ax, ay, vx, vy, s;
            public double born, life;
            public int kind;
        }

        struct Ripple
        {
            public float x, y, s;
            public double born, replacedAt;
            public bool subtle, replaced;
            public int choice;

            internal float Opacity(double now)
            {
                if (!replaced)
                    return 1;
                float f = (float)Math.Max(0, Math.Min(1, (now - replacedAt) / .073));
                return 1 - f * f * (3 - 2 * f);
            }
        }

        readonly EffectBrush fx = new EffectBrush();
        readonly Sparkle[] motes = new Sparkle[65];
        readonly Ripple[] circles = new Ripple[4];
        readonly Random rand = new Random(831);
        int next, ci, sequence;
        double left = 0;
        internal readonly DragTrail dragTrail = new DragTrail();
        internal bool Active
        {
            get {
                return next > 0 || ci > 0 || dragTrail.Active;
            }
        }

        internal void Reset()
        {
            dragTrail.Reset();
            Array.Clear(motes, 0, motes.Length);
            Array.Clear(circles, 0, circles.Length);
            next = ci = 0;
            left = 0;
        }

        internal int UndoTrail(Point pt, float scale, double now)
        {
            int count = 0;
            for (int j = 0; j < motes.Length; j++)
            {
                var p = motes[j];
                double age = now - p.born;
                if (p.life <= 0 || p.reverse || age <= 0 || age >= p.life)
                    continue;
                double x = p.x - pt.X, y = p.y - pt.Y;
                if (x * x + y * y > scale * scale * 200 * 200)
                    continue;
                p.reverse = true;
                p.recall = age;
                p.born = now;
                p.life = Math.Max(.12, age + .12);
                motes[j] = p;
                count++;
            }
            return count;
        }

        internal void ClearTrail()
        {
            Array.Clear(motes, 0, motes.Length);
            next = 0;
            left = 0;
        }

        internal void ClearRings()
        {
            Array.Clear(circles, 0, circles.Length);
            ci = 0;
        }

        // Shuffle once per set, with no repeat across the seam.
        readonly Random draw = new Random();
        readonly int[] bag = new int[EffectBrush.SpellCount];
        int remaining, previous = -1;

        internal int NextClickVariant()
        {
            if (remaining == 0)
            {
                for (int k = 0; k < bag.Length; k++)
                {
                    int swap = draw.Next(k + 1);
                    bag[k] = bag[swap];
                    bag[swap] = k;
                }
                remaining = bag.Length;
                if (bag[remaining - 1] == previous)
                {
                    int swap = draw.Next(remaining - 1);
                    bag[remaining - 1] = bag[swap];
                    bag[swap] = previous;
                }
            }
            return previous = bag[--remaining];
        }

        internal void Click(Point p, float s, double t, bool subtle, bool shuffle = true)
        {
            int choice = shuffle ? NextClickVariant() : 0;
            if (!shuffle)
            {
                remaining = 0;
                previous = 0;
            }
            // Rapid clicks at the same spot shed the old stroke sooner. A double
            // click stays legible without stacking up a blazing knot at the tip.
            for (int j = 0; j < circles.Length; j++)
            {
                var old = circles[j];
                if (old.s > 0 && !old.replaced && t - old.born < EffectBrush.ClickLife &&
                    Math.Abs(old.x - p.X) < 8 * s && Math.Abs(old.y - p.Y) < 8 * s)
                {
                    circles[j].replaced = true;
                    circles[j].replacedAt = t;
                }
            }
            circles[ci++ % circles.Length] =
                new Ripple { x = p.X, y = p.Y, s = s, born = t, subtle = subtle, choice = choice };
        }

        double Rnd()
        {
            return rand.NextDouble();
        }

        internal void Stroke(Point from, Point to, float s, double t, double dt, bool subtle)
        {
            double dx = to.X - from.X, dy = to.Y - from.Y, len = Math.Sqrt(dx * dx + dy * dy);
            if (len == 0)
                return;
            if (len > 360 * s || dt > .165)
            {
                ClearTrail();
                return;
            }
            double step = (subtle ? 14.5 : 9.8) * s;
            int cap = 0;
            double along = step - Math.Min(left, step);
            for (; along <= len && cap < 20; along += step, cap++)
            {
                double f = along / len;
                int kind = sequence++ % 9;
                int type = kind == 0 ? 2 : kind == 4 ? 3 : kind == 7 ? 4 : kind % 3 == 0 ? 1 : 0;
                double spread = (Rnd() - .5) * 9 * s;
                motes[next++ % motes.Length] =
                    new Sparkle { ax = (float)(from.X + f * dx),
                                  ay = (float)(from.Y + f * dy),
                                  quiet = subtle,
                                  x = (float)(from.X + f * dx + spread * dy / len),
                                  y = (float)(from.Y + f * dy - spread * dx / len),
                                  vx = (float)((Rnd() - .5) * 22 * s),
                                  vy = (float)((-9 - 21 * Rnd()) * s),
                                  s = subtle ? s * .85f : s,
                                  kind = type,
                                  born = t - (1 - f) * Math.Min(dt, .035),
                                  life = ((type > 1 ? .355 : .215) + .15 * Rnd()) * (subtle ? .76 : 1) };
            }
            left = (left + len) % step;
        }

        internal Rectangle Area(double now, Point mouse, float s)
        {
            float loX = float.MaxValue, loY = float.MaxValue, hiX = float.MinValue, hiY = float.MinValue;
            bool any = false, rings = false;
            for (int n = 0; n < motes.Length; n++)
            {
                var p = motes[n];
                double dt = now - p.born;
                if (p.life <= 0 || dt >= p.life || Math.Abs(mouse.X - p.x) > 465 * s ||
                    Math.Abs(mouse.Y - p.y) > 360 * s)
                    continue;
                float r = 34 * p.s;
                loX = Math.Min(loX, p.x - r);
                loY = Math.Min(loY, p.y - r);
                hiX = Math.Max(hiX, p.x + r);
                hiY = Math.Max(hiY, p.y + r);
                any = true;
            }
            for (int n = 0; n < circles.Length; n++)
            {
                var c = circles[n];
                if (c.s <= 0 || c.Opacity(now) <= 0 || now - c.born >= EffectBrush.ClickLife ||
                    Math.Abs(mouse.X - c.x) > 465 * s || Math.Abs(mouse.Y - c.y) > 360 * s)
                    continue;
                float r = 41 * c.s;
                loX = Math.Min(loX, c.x - r);
                loY = Math.Min(loY, c.y - r);
                hiX = Math.Max(hiX, c.x + r);
                hiY = Math.Max(hiY, c.y + r);
                rings = true;
            }
            if (!any)
                ClearTrail();
            if (!rings)
                ClearRings();
            Rectangle drag = dragTrail.Bounds(now);
            if (!any && !rings)
                return drag;
            var area = Rectangle.FromLTRB((int)Math.Floor(loX), (int)Math.Floor(loY),
                                          (int)Math.Ceiling(hiX) + 1, (int)Math.Ceiling(hiY) + 1);
            return drag.IsEmpty ? area : Rectangle.Union(area, drag);
        }

        // The tapered wake follows recent sample positions in the same bounded
        // ring as the orbiting sparks. Long jumps and rewinds never join.
        readonly PointF[] spine = new PointF[22];
        readonly PointF[] veil = new PointF[22];
        readonly PointF[] lace = new PointF[22];

        void Wake(Graphics g, double now, ThemeDesign design)
        {
            int n = 0;
            float unit = 1;
            double strength = 0;
            for (int k = 0; k < Math.Min(next, spine.Length); k++)
            {
                var p = motes[(next - 1 - k) % motes.Length];
                double age = now - p.born;
                if (p.reverse || p.quiet || p.life <= 0 || age < 0 || age > .19)
                    break;
                if (k == 0)
                {
                    unit = p.s;
                    strength = Math.Pow(1 - age / .19, 1.65);
                }
                if (n > 0)
                {
                    double dx = spine[n - 1].X - p.ax, dy = spine[n - 1].Y - p.ay;
                    if (dx * dx + dy * dy > unit * unit * 21 * 21)
                        break;
                }
                spine[n++] = new PointF(p.ax, p.ay);
            }
            if (n < 3 || strength < .022)
                return;
            var original = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < n; i++)
            {
                int prev = Math.Max(0, i - 1), after = Math.Min(n - 1, i + 1);
                double x = spine[after].X - spine[prev].X, y = spine[after].Y - spine[prev].Y;
                double v = i / (n - 1.0), f = Math.Sin(Math.PI * v);
                double w = f * (3.65 * Math.Sin(v * 8 + now * 13) + 1.6 * Math.Cos(14 * v - now * 9)) * unit /
                           Math.Max(1, Math.Sqrt(x * x + y * y));
                veil[i] = new PointF((float)(spine[i].X + y * w), (float)(spine[i].Y - x * w));
                lace[i] = new PointF((float)(spine[i].X - y * w * .88), (float)(spine[i].Y + x * w * .88));
            }
            using (var p = new Pen(Color.White))
            {
                p.LineJoin = LineJoin.Round;
                p.StartCap = p.EndCap = LineCap.Round;
                for (int i = n - 1; i > 0; i--)
                {
                    double heat = strength * (1 - (i - .5) / n);
                    p.Width = unit * (float)(3 + 4 * heat);
                    p.Color = design.PaintColour(Color.FromArgb((int)(42 * heat), 116, 48, 255));
                    g.DrawLine(p, spine[i], spine[i - 1]);
                    p.Width = unit * (float)(.57 + .85 * heat);
                    p.Color = design.PaintColour(Color.FromArgb((int)(176 * heat), 201, 160, 255));
                    g.DrawLine(p, veil[i], veil[i - 1]);
                    p.Width = unit * .68f;
                    p.Color = design.PaintColour(Color.FromArgb((int)(151 * heat), 120, 229, 255));
                    g.DrawLine(p, lace[i], lace[i - 1]);
                }
            }
            g.SmoothingMode = original;
        }

        internal void Paint(Graphics g, double now, ThemeDesign design = null)
        {
            design = design ?? Themes.Current.Design;
            if (design.Vectors == null)
                Wake(g, now, design);
            for (int j = 0; j < circles.Length; j++)
            {
                var c = circles[j];
                if (c.s <= 0)
                    continue;
                EffectBrush.DrawClick(g, c.x, c.y, c.s, (float)((now - c.born) / EffectBrush.ClickLife), c.subtle, c.choice,
                           c.Opacity(now), design);
            }
            using (var marks = design.Vectors == null ? null : new Marks(g, design)) for (int j = 0; j < motes.Length; j++)
            {
                var p = motes[j];
                if (p.life <= 0)
                    continue;
                double age = now - p.born;
                if (age < 0 || age >= p.life)
                    continue;
                double progress = age / p.life;
                if (p.reverse)
                    age = p.recall * (1 - age / p.life);
                int x = (int)Math.Round(p.x + p.vx * age),
                    y = (int)Math.Round(p.y + p.vy * age + 10 * p.s * age * age);
                if (marks != null)
                {
                    marks.Wake(x, y, p.ax, p.ay, p.s, p.kind, p.reverse ? 1 - progress : progress, p.quiet);
                    continue;
                }
                var im = fx.Spark(p.kind, p.s, (float)progress, design.Tint);
                g.DrawImageUnscaled(im, x - im.Width / 2, y - im.Height / 2);
            }
            dragTrail.Paint(g, now, design);
        }

        public void Dispose()
        {
            fx.Dispose();
        }
    }

}

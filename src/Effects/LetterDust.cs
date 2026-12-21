// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    // Only glyph-sized geometry goes into the particle system. Seeded fragments
    // stay at the previous cells as the caret moves. There is no desktop capture.
    internal sealed class LetterDust
    {
        internal const double Life = .365, Glint = .216;
        const int Capacity = 8;

        struct Puff
        {
            internal PointF at;
            internal float w, h;
            internal double born;
            internal int salt;
            internal bool ink;
        }

        readonly Puff[] puffs = new Puff[Capacity];
        int next;
        internal bool Active
        {
            get {
                return next != 0;
            }
        }

        internal void Clear()
        {
            next = 0;
            Array.Clear(puffs, 0, puffs.Length);
        }

        internal static Rectangle Cell(Point caret, int h, int w, float scale)
        {
            int height = Math.Max(7, Math.Min((int)Math.Ceiling(55 * scale), h));
            int width = w > 2 ? w : (int)Math.Round(height * .48);
            width = Math.Max(3, Math.Min(height, width));
            return new Rectangle(caret.X, caret.Y - height / 2, width, height);
        }

        internal void Break(Rectangle cell, double now, bool ink = false)
        {
            if (cell.Width < 1 || cell.Height < 1)
                return;
            PointF at = new PointF(cell.Left + cell.Width * .48f, cell.Top + cell.Height * .54f);
            if (next > 0)
            {
                Puff last = puffs[(next - 1) % Capacity];
                // Don't let a selection, pane jump or line wrap allocate a huge layer.
                if (Math.Abs(at.X - last.at.X) > 181 || Math.Abs(at.Y - last.at.Y) > 96)
                    Clear();
            }
            puffs[next % Capacity] = new Puff { at = at,    w = cell.Width,        h = cell.Height,
                                                born = now, salt = next * 29 + 43, ink = ink };
            next++;
        }

        internal Rectangle Area(double now)
        {
            Rectangle box = Rectangle.Empty;
            for (int i = 0; i < puffs.Length; i++)
            {
                Puff p = puffs[i];
                if (p.h <= 0 || now - p.born >= (p.ink ? Glint : Life) || now < p.born)
                    continue;
                var rect =
                    p.ink
                        ? Rectangle.Ceiling(new RectangleF(p.at.X - p.h * 1.47f - 3, p.at.Y - p.h * 1.45f - 3,
                                                           p.h * 2.94f + 6, p.h * 2.76f + 6))
                        : Rectangle.Ceiling(new RectangleF(p.at.X - 2.25f * p.h - 3, p.at.Y - 3.32f * p.h - 3,
                                                           5.1f * p.h + 6, 4.99f * p.h + 6));
                box = box.IsEmpty ? rect : Rectangle.Union(box, rect);
            }
            if (box.IsEmpty)
                Clear();
            return box;
        }

        static double Seed(int j)
        {
            unchecked
            {
                uint v = (uint)j * 0x9e3779b9u;
                v = (v ^ (v >> 16)) * 0x21f0aaadu;
                v = (v ^ (v >> 15)) * 0x735a2d97u;
                return ((v ^ (v >> 15)) >> 8) * (1.0 / 16777216);
            }
        }

        static double Ramp(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        static Color Ink(int rgb, double k)
        {
            return Color.FromArgb((int)(255 * Math.Max(0, Math.Min(1, k))), Color.FromArgb(rgb));
        }

        static void Inscribe(Graphics g, Pen nib, SolidBrush speck, Puff p, double t, double power,
                             bool quiet)
        {
            // A short glint races under the new character. Leave its centre clear.
            float h = p.h, w = p.w, s = Math.Max(.62f, h / 22);
            double k = power * (1 - Ramp((t - .16) / .84));
            float x = p.at.X, y = p.at.Y + h * .32f;
            float end = x + w * (float)(-.44 + .89 * Ramp((t + .095) / .39));
            float left = x - w * .44f + w * .8f * (float)Ramp((t - .24) / .76);
            if (end > left)
            {
                nib.Color = Ink(0x5828aa, .55 * k);
                nib.Width = 3.2f * s;
                g.DrawLine(nib, left, y, end, y);
                nib.Color = Ink(0xffbf51, .96 * k);
                nib.Width = 1.62f * s;
                g.DrawLine(nib, left, y, end, y);
                nib.Color = Ink(0xfff7dc, k);
                nib.Width = .67f * s;
                g.DrawLine(nib, left, y, end, y);
            }
            Magic.Glow(g, end, y, .49f * h, Color.FromArgb(137, 92, 252), .44 * k);
            Magic.Twinkle(g, end, y, s * (float)(2.15 + 1.5 * Math.Sin(3.14 * t)), k, true, true,
                          (int)(6 + 54 * t));
            int count = quiet ? 4 : 10;
            for (int j = 0; j < count; j++)
            {
                int seed = p.salt + j * 37;
                double a = Seed(seed), b = Seed(seed + 1), c = Seed(seed + 2);
                double f = Ramp(t * .92 + .08 * c);
                float px = (float)(x + w * (a - .5) * .85 +
                                   h * (.46 + .19 * b) * Math.Cos(6 * c + f * 2.4) * (1 - f));
                float py = (float)(y - h * ((.26 + .82 * b) * (1 - f) + .085 * Math.Sin(7 * c + 4 * f)));
                if (j == 1)
                {
                    Magic.Twinkle(g, px, py, s * 1.98f, k * .89, false, true, 12 + (int)(63 * t));
                    continue;
                }
                float d = (float)((.97 + .88 * a) * s * (1 - .37 * f));
                speck.Color = Ink(0x391076, .41 * k);
                g.FillEllipse(speck, px - .86f * d, py - .86f * d, d * 1.72f, d * 1.72f);
                speck.Color = Ink(j % 3 == 0 ? 0xffcb76 : j % 2 == 0 ? 0x92faff : 0xd6abff, k);
                g.FillEllipse(speck, px - .56f * d, py - .56f * d, d * 1.12f, d * 1.12f);
            }
        }

        internal void Paint(Graphics g, double now, bool quiet)
        {
            if (!Active)
                return;
            var saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var marks = Themes.Original ? null : new Marks(g)) using (
                var nib = new Pen(Color.White, 1)) using (var speck = new SolidBrush(Color.White))
            {
                nib.StartCap = nib.EndCap = LineCap.Round;
                for (int ageIndex = Capacity - 1; ageIndex >= 0; ageIndex--)
                {
                    Puff p = puffs[(next + Capacity - 1 - ageIndex) % Capacity];
                    double t = (now - p.born) / (p.ink ? Glint : Life);
                    if (p.h <= 0 || t >= 1 || t < 0)
                        continue;
                    float h = p.h, w = p.w;
                    float s = Math.Max(.56f, h / 22);
                    double brightness = (quiet ? .54 : 1) * (ageIndex == 0 ? 1 : .79);
                    if (marks != null)
                    {
                        marks.Letter(p.at, p.w, p.h, p.salt, p.ink, t, brightness, quiet);
                        continue;
                    }
                    if (p.ink)
                    {
                        Inscribe(g, nib, speck, p, t, brightness, quiet);
                        continue;
                    }
                    double flash = brightness * Ramp((t + .045) / .105) * (1 - Ramp((t - .04) / .30));
                    if (flash > .012)
                    {
                        Magic.Glow(g, p.at.X, p.at.Y, h * .68f, Color.FromArgb(122, 55, 236), .46 * flash);
                        Magic.Glow(g, p.at.X, p.at.Y, h * .29f, Color.FromArgb(255, 198, 104), .57 * flash);
                    }
                    int count = quiet ? 20 : 44;
                    for (int j = 0; j < count; j++)
                    {
                        int k = (j * 43 + p.salt) * 13;
                        double x = Seed(k), y = Seed(k + 1), a = Seed(k + 2), b = Seed(k + 3),
                               c = Seed(k + 4);
                        double progress = (t - .1 * y - .035 * c) / (.6 + .24 * b);
                        if (progress < 0 || progress >= 1)
                            continue;
                        double wind = 1 - Math.Exp(-3.22 * progress), smoke = progress * progress;
                        double op =
                            brightness * Ramp((progress + .036) / .115) * (1 - Ramp((progress - .08) / .92));
                        double turn = a * Math.PI * 2 + (x - .5) * .4;
                        double vx = Math.Cos(turn) * (.12 + .71 * b), vy = Math.Sin(turn) * (.12 + .58 * b);
                        double spin = Math.Sin(6 * progress + 6 * c) * .16;
                        double dx =
                            (x - .5) * w * .88 + h * (wind * (vx + spin + .20) + smoke * (.12 + .60 * c));
                        double dy =
                            (y - .5) * h * .64 +
                            h * (wind * vy - (.52 + 1.71 * c) * Math.Pow(progress, 1.21) + .13 * smoke);
                        float px = (float)(p.at.X + dx), py = (float)(p.at.Y + dy);
                        int color = j % 9 == 0   ? 0xfdf6ca
                                    : j % 5 == 0 ? 0x75efff
                                    : j % 4 == 0 ? 0xffc875
                                    : j % 3 == 0 ? 0xd39eff
                                                 : 0x9971ff;
                        float r = (float)(s * (.45 + 1.08 * x) * (.96 - .55 * progress));
                        if (j % 13 == 0)
                        {
                            Magic.Twinkle(g, px, py, s * (float)(1.05 + 2.1 * x - .4 * progress), op,
                                          j % 2 == 0, true, (int)(76 * c + progress * 38));
                        }
                        else
                        {
                            float tx = (float)(r * (1.05 + 2.2 * c) * (vx + .36)),
                                  ty = (float)(r * (vy - .75) * (1.65 + 1.55 * b));
                            nib.Color = Ink(j % 4 == 0 ? 0x8e4b22 : 0x44168d, op * .49);
                            nib.Width = r * 2.08f;
                            g.DrawLine(nib, px, py, px - tx, py - ty);
                            nib.Color = Ink(color, op);
                            nib.Width = r;
                            g.DrawLine(nib, px, py, px - tx, py - ty);
                            if (j % 2 == 0)
                            {
                                speck.Color = Ink(0xfff5e7, op * .91);
                                g.FillEllipse(speck, px - r * .45f, py - r * .45f, .94f * r, .94f * r);
                            }
                        }
                    }
                }
            }
            g.Restore(saved);
        }
    }

}

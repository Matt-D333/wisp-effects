// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    internal sealed partial class MagicDesign
    {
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

        Color Ink(int rgb, double k)
        {
            return Color.FromArgb((int)(255 * Math.Max(0, Math.Min(1, k))), Color.FromArgb(Hue(rgb)));
        }

        void Inscribe(Graphics g, Pen nib, SolidBrush speck, PointF at, float w, float h,
                             int salt, double t, double power,
                             bool quiet)
        {
            // A short glint races under the new character. Leave its centre clear.
            float s = Math.Max(.62f, h / 22);
            double k = power * (1 - Ramp((t - .16) / .84));
            float x = at.X, y = at.Y + h * .32f;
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
            EffectBrush.Glow(g, end, y, .49f * h, PaintColour(Color.FromArgb(137, 92, 252)), .44 * k);
            EffectBrush.Twinkle(g, end, y, s * (float)(2.15 + 1.5 * Math.Sin(3.14 * t)), k, true, true,
                          (int)(6 + 54 * t));
            int count = quiet ? 4 : 10;
            for (int j = 0; j < count; j++)
            {
                int seed = salt + j * 37;
                double a = Seed(seed), b = Seed(seed + 1), c = Seed(seed + 2);
                double f = Ramp(t * .92 + .08 * c);
                float px = (float)(x + w * (a - .5) * .85 +
                                   h * (.46 + .19 * b) * Math.Cos(6 * c + f * 2.4) * (1 - f));
                float py = (float)(y - h * ((.26 + .82 * b) * (1 - f) + .085 * Math.Sin(7 * c + 4 * f)));
                if (j == 1)
                {
                    EffectBrush.Twinkle(g, px, py, s * 1.98f, k * .89, false, true, 12 + (int)(63 * t));
                    continue;
                }
                float d = (float)((.97 + .88 * a) * s * (1 - .37 * f));
                speck.Color = Ink(0x391076, .41 * k);
                g.FillEllipse(speck, px - .86f * d, py - .86f * d, d * 1.72f, d * 1.72f);
                speck.Color = Ink(j % 3 == 0 ? 0xffcb76 : j % 2 == 0 ? 0x92faff : 0xd6abff, k);
                g.FillEllipse(speck, px - .56f * d, py - .56f * d, d * 1.12f, d * 1.12f);
            }
        }

        internal override void DrawLetters(Marks m, PointF at, float w, float h, int salt, bool writing,
                                      double t, double brightness, bool quiet)
        {
            var g = m.Target;
            var nib = m.Pen;
            var speck = m.Brush;
            float s = Math.Max(.56f, h / 22);
            if (writing)
            {
                Inscribe(g, nib, speck, at, w, h, salt, t, brightness, quiet);
                return;
            }
            double flash = brightness * Ramp((t + .045) / .105) * (1 - Ramp((t - .04) / .30));
            if (flash > .012)
            {
                EffectBrush.Glow(g, at.X, at.Y, h * .68f, PaintColour(Color.FromArgb(122, 55, 236)), .46 * flash);
                EffectBrush.Glow(g, at.X, at.Y, h * .29f, PaintColour(Color.FromArgb(255, 198, 104)), .57 * flash);
            }
            int count = quiet ? 20 : 44;
            for (int j = 0; j < count; j++)
            {
                int k = (j * 43 + salt) * 13;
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
                float px = (float)(at.X + dx), py = (float)(at.Y + dy);
                int color = j % 9 == 0   ? 0xfdf6ca
                            : j % 5 == 0 ? 0x75efff
                            : j % 4 == 0 ? 0xffc875
                            : j % 3 == 0 ? 0xd39eff
                                         : 0x9971ff;
                float r = (float)(s * (.45 + 1.08 * x) * (.96 - .55 * progress));
                if (j % 13 == 0)
                {
                    EffectBrush.Twinkle(g, px, py, s * (float)(1.05 + 2.1 * x - .4 * progress), op,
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
}

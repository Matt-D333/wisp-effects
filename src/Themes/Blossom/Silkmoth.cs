// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        static readonly int[] Silk = Wash(0x511741, 0xB12B65, 0xFF8C9B, 0xFFEDCB);
        const int Plum = 0x5D2655, Amber = 0xFFA552;

        // A folded pair of forewings, a scalloped hindwing and a warm
        // eyespot on each side. Work in the insect's local frame so the
        // same visitor can rest on a twig, bank in flight and land on click.
        static void Silkmoth(EdgeCanvas c, double x, double y, double angle, double size,
                             double flap, double bank, double a)
        {
            if (a < .008 || size < .4)
                return;
            double dx = Math.Cos(angle), dy = Math.Sin(angle);
            double spread = .22 + .78 * flap;
            double extent = size * 1.51, inv = 1 / size;
            int left = Math.Max(c.First, (int)((x - extent) * c.Scale));
            int right = Math.Min(c.Last, (int)((x + extent) * c.Scale));
            int top = Math.Max(0, (int)((y - extent) * c.Scale));
            int bottom = Math.Min(c.Height - 1, (int)((y + extent) * c.Scale));
            double step = 1 / c.Scale;
            double rough = 2.33 * size * c.Scale;
            c.Dot(x, y, size * 1.43, Rose, .32 * a);
            for (int j = top; j <= bottom; j++)
            {
                int target = c.Origin + left * c.Along + j * c.Inward;
                double ry = ((j + .5) * step - y) * inv;
                for (int i = left; i <= right; i++, target += c.Along)
                {
                    double rx = ((i + .5) * step - x) * inv;
                    double across = dx * ry - dy * rx;
                    double wing = spread * (1 + (across < 0 ? -bank : bank));
                    double t = Math.Abs(across) / wing;
                    if (t >= 1)
                        continue;
                    double up = dx * rx + dy * ry + t * (1 - flap) * .26;
                    bool fore = up > -.077 + t * .14;
                    double p = fore ? t : t / .72;
                    if (p >= 1)
                        continue;
                    double arc = Math.Sqrt(p * (1 - p));
                    double scallop = .023 * Math.Cos(34 * p - .5);
                    double half = fore ? arc * (.49 + .77 * p) : arc * (.43 + .67 * p);
                    double center = fore ? .13 + p * p * .59 : -.076 - .42 * p;
                    double v = (up - center) / Math.Max(.01, half);
                    double edge = (half - Math.Abs(up - center)) + scallop * p;
                    double aa = EdgeCanvas.Unit(edge * size * c.Scale + .56) *
                                EdgeCanvas.Unit((1 - p) * rough * wing);
                    if (aa < .004)
                        continue;
                    double path = Math.Abs(v + .18) * .58 + p * (.73 + .06 * v);
                    double vein = Math.Cos(10.9 * v + 2 * p + .86 * Math.Sin(6.6 * p));
                    double k = .35 + p * .54 + v * .15 + vein * .092 - .14 * (1 - flap);
                    if (fore)
                        k += .16 * Math.Cos(p * 3.8 - .44);
                    double band = EdgeCanvas.Unit(1 - 8 * Math.Abs(path - .59));
                    double ink = k + .31 * band;
                    int colour = Silk[(int)(255 * EdgeCanvas.Unit(ink))];
                    if (edge < .064 || p > .93)
                        colour = edge < .021 ? Pollen : Plum;
                    else if (path > .74 && vein > .61)
                        colour = Pearl;
                    c.Blend(target, colour, (int)(a * aa * 251));
                }
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double w = spread * (1 + bank * sign) * sign;
                double px = x + size * (.34 * dx - .68 * w * dy);
                double py = y + size * (.34 * dy + .68 * w * dx);
                c.Dot(px, py, .212 * size, Plum, a);
                c.Dot(px, py, .138 * size, Pollen, a);
                c.Dot(px + .024 * size, py, .078 * size, Pearl, a);
                double midX = x + size * (.46 * dx - .093 * sign * dy);
                double midY = y + size * (.46 * dy + .093 * sign * dx);
                double tipX = x + size * (.59 * dx - .24 * sign * dy);
                double tipY = y + size * (.59 * dy + .24 * sign * dx);
                c.Line(x, y, midX, midY, .62, Plum, a);
                c.Line(midX, midY, tipX, tipY, .52, Pollen, a);
                c.Dot(tipX, tipY, .71, Pearl, a);
                double tailX = x - size * (.55 * dx + .51 * w * dy);
                double tailY = y - size * (.55 * dy - .51 * w * dx);
                double tip = .31 + .17 * flap;
                double xx = tailX - (tip * dx - .14 * w * dy) * size;
                double yy = tailY - (tip * dy + .14 * w * dx) * size;
                c.Line(tailX, tailY, xx, yy, size * .08, Berry, a);
                c.Line(tailX, tailY, xx, yy, .43, Petal, a);
                c.Dot(xx, yy, .085 * size, Pollen, a);
            }
            double noseX = x + .22 * size * dx, noseY = y + .22 * size * dy;
            c.Line(x - .43 * size * dx, y - .43 * size * dy, noseX, noseY, .14 * size, Plum, a);
            c.Line(x - .33 * size * dx, y - .33 * size * dy, noseX, noseY, .61, Pollen, a);
            c.Dot(noseX, noseY, .15 * size, Amber, a);
            c.Dot(noseX, noseY, .081 * size, Pearl, a);
        }

        internal static void MothClick(Marks m, double u, double a, float scale)
        {
            var c = Marks.Plate(33, 39, Math.Min(4, Math.Max(2, (int)Math.Ceiling(scale))));
            double rise = Ease(u / .91);
            double x = 33 + Math.Sin(u * 6.7) * 5.39, y = 39 - 17 * rise;
            double wing = .5 + .5 * Math.Cos(19 * (u - .34));
            double size = 7 + 6.9 * Ease(u / .39);
            for (int j = 0; j < 14; j++)
            {
                double v = Seed(53 * j + 19), f = (j + v) / 14;
                double xx = x + (17 - 8 * rise) * Math.Sin(14 * v + 6 * rise) * Math.Sqrt(f);
                double yy = y + f * (12 + 26 * rise) - 7.8 * v;
                double weight = a * (.91 - .67 * f) * Ease(u * 8);
                if (j % 3 == 1)
                    Flutter(c, xx, yy, 3.8 + 2.41 * v, 7 * rise + j, 6 * rise + j, Pigment(j), weight);
                else
                    Mote(c, xx, yy, .83 + .4 * v, weight);
            }
            Silkmoth(c, x, y, -1.52 + .41 * Math.Cos(7.3 * u), size, wing,
                     .16 * Math.Sin(5 * u), a);
            m.Project(c, scale);
        }
    }
}

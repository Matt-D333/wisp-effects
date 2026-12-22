// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    internal sealed partial class Marks
    {
        // Unfurled, folded or almost edge-on. The two lobes are deliberately
        // unequal. The crease follows their shared midrib as the surface turns.
        internal void Petal(double x, double y, double length, double width, double angle, double a,
                            bool leaf = false, double curl = .15, double gleam = .45, int tone = 0)
        {
            if (a < .008 || length < .24 || width < .08)
                return;
            float l = (float)length, w = (float)width;
            var state = g.Save();
            g.TranslateTransform((float)x, (float)y);
            g.RotateTransform((float)(angle * 180 / Math.PI));
            float bend = (float)(w * curl), lip = bend * .72f;
            float high = w * (float)(1.15 + .21 * gleam), low = w * (float)(.91 + .18 * curl);
            using (var shape = new GraphicsPath())
            {
                if (leaf)
                {
                    shape.AddBezier(0, 0, .19f * l, bend - high, .57f * l, bend - 1.11f * high, l, lip);
                    shape.AddBezier(l, lip, .66f * l, bend + .72f * low, .32f * l, bend + low, 0, 0);
                }
                else
                {
                    // Two rolled shoulders with a shallow, rounded cleft.
                    shape.AddBezier(0, 0, .25f * l, -w * .31f, .59f * l, bend - 1.19f * high, .89f * l,
                                    lip - .78f * high);
                    shape.AddBezier(.89f * l, lip - .78f * high, 1.12f * l, lip - .51f * high, .98f * l,
                                    lip - .20f * w, .874f * l, lip - .07f * w);
                    shape.AddBezier(.874f * l, lip - .07f * w, .97f * l, lip + .025f * w, 1.09f * l,
                                    lip + .39f * w, .92f * l, lip + .76f * low);
                    shape.AddBezier(.92f * l, lip + .76f * low, .68f * l, bend + 1.52f * low, .24f * l,
                                    bend + .12f * low, 0, 0);
                }
                shape.CloseFigure();
                int baseColor = leaf ? 0x284B44 : tone == 1 ? 0xB83A46 : tone == 2 ? 0x9C305B : 0x8E2145;
                int midColor = leaf ? 0x76A16C : tone == 1 ? 0xFF8778 : tone == 2 ? 0xFA9DC4 : 0xF56890;
                int rimColor = leaf ? 0xDFF1AC : tone == 1 ? 0xFFEBCF : tone == 2 ? 0xFFEEF5 : 0xFFCDDB;
                if (length > 5.4)
                {
                    float offset = Math.Min(.7f, w * .29f);
                    g.TranslateTransform(.08f, offset);
                    ink.Color = Dye(leaf ? 0x1A3931 : 0x721637, .41 * a);
                    g.FillPath(ink, shape);
                    g.TranslateTransform(-.08f, -offset);
                }
                using (var wash = new LinearGradientBrush(new PointF(-.05f, -.1f * w),
                                                          new PointF(l * 1.12f, w * .13f + lip),
                                                          Dye(baseColor, a), Dye(rimColor, a)))
                {
                    if (l > 4)
                        wash.InterpolationColors =
                            new ColorBlend(3) { Positions = new float[] { 0, (float)(.395 - .12 * gleam), 1 },
                                                Colors = new[] { Dye(baseColor, a), Dye(midColor, .98 * a),
                                                                 Dye(rimColor, a) } };
                    g.FillPath(wash, shape);
                }
                if (l > 2.7 && w > .62)
                {
                    int edge = leaf ? 0xD5F0B1 : 0xFFF8E7;
                    double trace = Math.Max(.30, .084 * w);
                    Bend(0, 0, .27 * l, .12 * bend, .51 * l, bend, .84 * l, lip - .052 * w, trace, edge,
                         .62 * a);
                    if (l > 5.4)
                    {
                        Bend(.11 * l, 0, .37 * l, bend - .28 * w, .78 * l, lip - .91 * w, .91 * l,
                             lip - .43 * w, .27 * w, edge, (.13 + .22 * gleam) * a);
                        Bend(.08 * l, 0, .4 * l, bend + .32 * w, .65 * l, lip + .52 * w, .86 * l,
                             lip + .48 * w, trace, baseColor, .41 * a);
                        if (!leaf)
                        {
                            Bend(.39 * l, bend - .46 * w, .66 * l, lip - high, .86 * l, lip - high, .98 * l,
                                 lip - .45 * w, trace, edge, (.39 + .46 * gleam) * a);
                            Bend(.12 * l, 0, .46 * l, bend + .19 * w, .58 * l, lip + .69 * w, .80 * l,
                                 lip + .71 * w, trace, edge, .55 * a);
                        }
                    }
                }
            }
            g.Restore(state);
        }

        // The foreshortened fan goes from a tight side-facing bud to a
        // shallow cup. The near petals overlap the back ones in draw order.
        internal void Bloom(double x, double y, double radius, double open, double turn, double a,
                            int salt = 11)
        {
            if (a < .01 || radius < .24)
                return;
            double tilt = Rand(salt + 51);
            double face = .48 + .45 * tilt;
            double view = turn + tilt * .28;
            double ax = Math.Cos(view), ay = Math.Sin(view);
            double shine = Smooth(open / .7);
            double r = radius * (.84 + .16 * shine);
            Light(x + ax * .23 * r, y + ay * .23 * r, r * 1.53, 0xF2648D, .29 * a);
            for (int j = 0; j < 5; j++)
            {
                int k = j == 0 ? 0 : j == 1 ? 4 : j == 2 ? 1 : j == 3 ? 3 : 2;
                int id = salt + k * 27;
                double d = Rand(id + 3), v = Rand(id + 4);
                double radial = (k - 2) * Tau * .2 + .26 * (d - .5);
                double t = radial * open;
                double across = Math.Cos(t) * (.82 + .18 * open), along = Math.Sin(t) * face;
                double angle = view + Math.Atan2(along, across);
                double length =
                    r * (.79 + .28 * d) * (.34 + .66 * Math.Sqrt(across * across + along * along));
                double width = r * (.32 + .136 * v) * (.64 + .36 * open);
                double curl = (v - .36) * .95;
                double dx = ax * radius * .14 * (1 - open), dy = ay * radius * .14 * (1 - open);
                Petal(x + dx, y + dy, length, width, angle, a, false, curl, .18 + .81 * d,
                      j == 1       ? 1
                      : tilt > .43 ? 2
                                   : 0);
                if (radius > 7.8 && j >= 2 && open > .42)
                    Petal(x, y, .63 * length, width * .56, angle - .49, .85 * a * Smooth((open - .42) / .46),
                          false, -curl, v, tilt > .38 ? 0 : 1);
            }
            double cx = x + ax * r * (1 - open) * .21, cy = y + ay * r * (1 - open) * .21;
            if (open < .16)
                return;
            double bright = a * Smooth((open - .16) / .41);
            Point(cx, cy, .217 * r, 0xAE284E, .86 * bright);
            Point(cx - .044 * r, cy - .04 * r, .124 * r, 0xF98745, bright);
            for (int i = 0; i < (r > 6 ? 8 : 4); i++)
            {
                double d = Rand(salt + i * 38);
                double theta = turn + 2.4 * i + .04 * d;
                double dx = Math.Cos(theta) * r * (.17 + .21 * d) * open;
                double dy = Math.Sin(theta) * r * (.16 + .19 * d) * open;
                Bend(cx, cy, cx + dx * .32 - .1 * r, cy + dy * .38, cx + dx * .81, cy + dy * .66, cx + dx,
                     cy + dy, .26 + .016 * r, 0xFFF7E6, .91 * bright);
                double size = .23 + .032 * r + .17 * d;
                Point(cx + dx, cy + dy + .16, size * 1.21, 0xA34934, .88 * bright);
                Point(cx + dx, cy + dy, size, i % 3 == 0 ? 0xFFF3C2 : 0xFFCA52, bright);
            }
        }
    }
}

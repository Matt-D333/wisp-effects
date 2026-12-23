// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;

namespace WispDesktop
{
    // Garland woven needle by needle. Thousands of strokes are laid down once
    // for each display scale, back to front. Beside its colour every point
    // remembers how far along a twig it grew and how much lamplight reaches it.
    internal static partial class Yule
    {
        internal sealed class Garland
        {
            internal const int Period = 1088, Reach = 23, LampCount = 38;
            internal readonly double Scale;
            internal readonly int Width, Rows, Middle;
            // Stored a column at a time, in the order the edges are painted.
            // Needles and what light they catch are only kept while the branches are woven.
            internal readonly int[] Frosting;
            int[] needle;
            byte[] shine;
            // The runner is the slim young plant, and stays the heart of the garland. Leaf is
            // what grows over it. Bare is both together, and Lit has the snow on.
            // Above the pixel in each word: how the lamp on either side reaches it, a byte
            // for each, and then what full lamplight would add. Lamps never move along the
            // cloth, so only their power changes.
            internal readonly ulong[] Runner, Leaf, Bare, Lit;
            internal readonly sbyte[] LampOf;
            internal readonly byte[] Born, Shoot;
            // For each column, the growth at which it starts to thicken, its last needle is out,
            // its first flake shows and its last flake has settled.
            internal readonly short[] Thickens, Ripe, Falls, Settled;
            // The painted part of each column, and of the runner in it.
            internal readonly byte[] First, Final, Low, High;
            // The runner is fully out at this growth.
            internal const int Slim = 66;
            // Fairy lights are wired in with the needles.
            internal readonly double[] LampAt = new double[LampCount], LampOff = new double[LampCount],
                                       LampSpan = new double[LampCount];
            // The few lamps that come on along the runner. The rest wait for the needles.
            internal readonly bool[] Early = new bool[LampCount];

            // Sky is the way snow falls on it: -1 above, 1 below, 0 along the stem.
            internal Garland(double scale, int sky)
            {
                Scale = scale;
                Width = (int)Math.Round(Period * scale);
                Middle = (int)Math.Ceiling(Reach * scale);
                Rows = 2 * Middle + 1;
                needle = new int[Width * Rows];
                Frosting = new int[Width * Rows];
                Born = new byte[Width * Rows];
                shine = new byte[Width * Rows];
                for (int i = 0; i < LampCount; i++)
                {
                    LampAt[i] = (i + .5 + .56 * (Seed(i * 13 + 5) - .5)) * Period / LampCount;
                    LampOff[i] = (i % 2 == 0 ? -1 : 1) * (2.2 + 6.2 * Seed(i * 7 + 91));
                    LampSpan[i] = .80 + .42 * Seed(i * 19 + 3);
                }
                LampOf = new sbyte[Width];
                for (int i = 0; i < Width; i++)
                    LampOf[i] = (sbyte)Math.Floor((i + .5) / scale / Period * LampCount - .5);
                double last = -Period;
                for (int i = 0; i < LampCount; i++)
                    if (Math.Abs(LampOff[i]) < 6.4 && LampAt[i] - last > 40 + 34 * Seed(i * 3 + 1) && LampAt[0] + Period - LampAt[i] > (i == 0 ? 0 : 40))
                    {
                        Early[i] = true;
                        last = LampAt[i];
                    }
                Sprout(sky);
                var heart = needle;
                var gleam = shine;
                Runner = Wired();
                Shoot = Born;
                Low = new byte[Width];
                High = new byte[Width];
                Fit(needle, Low, High);
                needle = new int[Width * Rows];
                shine = new byte[Width * Rows];
                Born = new byte[Width * Rows];
                Weave(sky);
                Leaf = Wired();
                for (int p = 0; p < needle.Length; p++)
                    if (heart[p] != 0)
                    {
                        int leaf = (int)((uint)needle[p] >> 24), under = (int)((uint)heart[p] >> 24) * (255 - leaf) / 255;
                        shine[p] = (byte)((shine[p] * leaf + gleam[p] * under) / Math.Max(1, leaf + under));
                        Over(heart, p, (uint)needle[p], 256);
                        needle[p] = heart[p];
                    }
                Bare = Wired();
                Thickens = new short[Width];
                Ripe = new short[Width];
                Falls = new short[Width];
                Settled = new short[Width];
                for (int i = 0; i < Width; i++)
                {
                    int thickens = 255, ripe = Slim, falls = 255, settled = 0;
                    for (int p = i * Rows; p < (i + 1) * Rows; p++)
                    {
                        if (Born[p] != 0)
                        {
                            thickens = Math.Min(thickens, Born[p]);
                            ripe = Math.Max(ripe, Born[p] + Sprouting);
                        }
                        if (Frosting[p] == 0)
                            continue;
                        falls = Math.Min(falls, Rise[p]);
                        settled = Math.Max(settled, Rise[p] + Settling);
                        Over(needle, p, (uint)Frosting[p], 256);
                        shine[p] = (byte)(shine[p] * (255 - (int)((uint)Frosting[p] >> 24)) / 255);
                    }
                    Thickens[i] = (short)thickens;
                    Ripe[i] = (short)ripe;
                    Falls[i] = (short)falls;
                    Settled[i] = (short)settled;
                }
                Lit = Wired();
                First = new byte[Width];
                Final = new byte[Width];
                Fit(needle, First, Final);
                needle = null;
                shine = null;
            }

            // The rows of each column with anything in them, and one below for the blend.
            void Fit(int[] pixels, byte[] first, byte[] final)
            {
                for (int i = 0; i < Width; i++)
                {
                    int top = 0, end = Rows - 1;
                    while (top < end && pixels[i * Rows + top] == 0)
                        top++;
                    while (end > top && pixels[i * Rows + end] == 0)
                        end--;
                    first[i] = (byte)top;
                    final[i] = (byte)Math.Min(Rows - 1, end + 1);
                }
            }

            // How long a needle takes to come out and a flake to settle, in steps of growth.
            internal const int Sprouting = 20, Settling = 32;

            // Works out how the lamps reach every needle as it is now.
            ulong[] Wired()
            {
                var made = new ulong[Width * Rows];
                for (int i = 0; i < Width; i++)
                {
                    double x = (i + .5) / Scale;
                    int k = LampOf[i], a = (k + LampCount) % LampCount, b = (k + 1) % LampCount;
                    double near = Near(x - LampAt[a] + (k < 0 ? Period : 0)), far = Near(x - LampAt[b] - (k + 1 == LampCount ? Period : 0));
                    for (int j = 0; j < Rows; j++)
                    {
                        double y = (j - Middle) / Scale;
                        int q = i * Rows + j, see = shine[q];
                        int reach = see <= 3 ? 0 : (int)(see * near * Fall(y - LampOff[a])) | (int)(see * far * Fall(y - LampOff[b])) << 8;
                        made[q] = Word((uint)needle[q], reach, Dye.Natural);
                    }
                }
                return made;
            }

            // The cloth that shows a column at this much growth and snow. Null while either is
            // under way there.
            internal ulong[] State(int column, int growth, int snow)
            {
                if (growth <= Thickens[column])
                    return growth < Slim ? null : Runner;
                return growth < Ripe[column] ? null : snow <= Falls[column] ? Bare : snow >= Settled[column] ? Lit : null;
            }

            // The same branches in another dye. Snow and shape are shared.
            internal Garland(Garland natural, Dye dye)
            {
                Scale = natural.Scale;
                Width = natural.Width;
                Rows = natural.Rows;
                Middle = natural.Middle;
                Runner = dye.Paint(natural.Runner);
                Leaf = dye.Paint(natural.Leaf);
                Bare = dye.Paint(natural.Bare);
                Frosting = natural.Frosting;
                Lit = dye.Paint(natural.Lit);
                LampOf = natural.LampOf;
                Born = natural.Born;
                Shoot = natural.Shoot;
                Low = natural.Low;
                High = natural.High;
                Early = natural.Early;
                Thickens = natural.Thickens;
                Ripe = natural.Ripe;
                Falls = natural.Falls;
                Settled = natural.Settled;
                First = natural.First;
                Final = natural.Final;
                rise = natural.Rise;
                LampAt = natural.LampAt;
                LampOff = natural.LampOff;
                LampSpan = natural.LampSpan;
                if (dye.Striped)
                    foreach (var cloth in new[] { Runner, Leaf, Bare, Lit })
                        Cord(cloth, dye, cloth == Lit);
            }

            // A twisted red and white cord wound round the branches, for candy canes. It is
            // laid on the needles that are there, so it grows with them and costs nothing.
            void Cord(ulong[] cloth, Dye dye, bool snowed)
            {
                int red = dye.Of(0xD21F38), deep = dye.Of(0x6E0C1E), white = 0xFFFAF4, grey = 0xA9A4AC;
                for (int i = 0, p = 0; i < Width; i++)
                {
                    double x = (i + .5) / Scale, turn = x / Period * 26 + .16 * Math.Sin(x / Period * Tau * 3 + 1) + .09 * Math.Sin(x / Period * Tau * 7);
                    double f = turn - Math.Floor(turn);
                    for (int j = 0; j < Rows; j++, p++)
                    {
                        uint pixel = (uint)cloth[p];
                        int a = (int)(pixel >> 24);
                        // Only the half that passes in front can be seen.
                        if (a == 0 || f > .56)
                            continue;
                        double y = (j - Middle) / Scale, line = -13 + 26 * f / .56, off = (y - line) * .84 / 2.5, cover = Unit((1 - Math.Abs(off)) * 2.5 * Scale);
                        cover *= Smooth(f * 16) * Smooth((.56 - f) * 16);
                        if (snowed)
                            cover *= 1 - (Frosting[p] >> 24 & 255) / 255.0;
                        if (cover < .02)
                            continue;
                        double light = Unit(.78 - .62 * off * Math.Abs(off) - .28 * off), stripe = Dye.Band(f * 5.2 + off * .22);
                        int rgb = Mix(Mix(deep, red, light), Mix(grey, white, light), stripe);
                        int r = (rgb >> 16 & 255) * a / 255, g = (rgb >> 8 & 255) * a / 255, b = (rgb & 255) * a / 255, k = (int)(256 * cover);
                        int or = (int)(pixel >> 16 & 255), og = (int)(pixel >> 8 & 255), ob = (int)(pixel & 255);
                        uint made = (uint)a << 24 | (uint)(or + ((r - or) * k >> 8)) << 16 | (uint)(og + ((g - og) * k >> 8)) << 8 | (uint)(ob + ((b - ob) * k >> 8));
                        cloth[p] = Word(made, (int)(cloth[p] >> 32 & 0xffff), dye);
                    }
                }
            }

            // Five bits of red, six of green and five of blue are plenty for a glow. Never
            // more than the pixel has room for.
            internal static ulong Word(uint pixel, int reach, Dye dye)
            {
                int a = (int)(pixel >> 24), red = a - (int)(pixel >> 16 & 255), green = a - (int)(pixel >> 8 & 255), blue = a - (int)(pixel & 255);
                int r = Math.Min((red * dye.Red >> 8) + 4, red) >> 3, g = Math.Min((green * dye.Green >> 8) + 2, green) >> 2;
                int b = Math.Min((blue * dye.Blue >> 8) + 4, blue) >> 3;
                return (ulong)(r << 11 | g << 5 | b) << 48 | (ulong)(uint)reach << 32 | pixel;
            }

            static double Fall(double d)
            {
                d = Math.Max(0, 1 - d * d / 330);
                return d * d;
            }

            // The young plant: two brown shoots wound round each other, short sprigs lying
            // close to them and a fine wire with a few lamps.
            void Sprout(int sky)
            {
                for (int k = 0; k < Period; k++)
                {
                    double w = k * Tau * 9 / Period;
                    Stroke(k, 1.5 * Math.Sin(w), k + 1.2, 1.5 * Math.Sin(w + Tau * 10.8 / Period), 1.7, 1.7, 0x2B1D14, 0x4B3422, 1, 1, 70);
                    Stroke(k, -1.4 * Math.Sin(w), k + 1.2, -1.4 * Math.Sin(w + Tau * 10.8 / Period), 1.3, 1.3, 0x3A281A, 0x6A4B30, 1, 1, 90);
                }
                Layer(3, 126, 8.6, sky);
                Wire(true);
                Layer(4, 100, 8.0, sky);
            }

            void Weave(int sky)
            {
                Layer(0, 118, 15.5, sky);
                Wire(false);
                Layer(1, 104, 14.6, sky);
                Layer(2, 74, 12.6, sky);
                Drifts(sky);
            }

            // Three cloths meet at the corners, with the same needles and different snow. So
            // no snow lies across the places where they change over. This is how far away the
            // nearest one is.
            double Seam(double x)
            {
                double near = Period;
                for (int corner = 0; corner < 4; corner++)
                {
                    double d = x - (2 * Period + corner * 271 - (Kit.Turn(Scale) / Scale - Scene.Rest) * Math.PI / 2);
                    near = Math.Min(near, Math.Abs(d - Period * Math.Round(d / Period)));
                }
                return near;
            }

            void Wire(bool early)
            {
                for (int i = 0; i < LampCount; i++)
                {
                    int n = i + 1;
                    if (early && !Early[i])
                        continue;
                    while (early && !Early[n % LampCount])
                        n++;
                    double x = LampAt[i], y = LampOff[i], xx = LampAt[n % LampCount] + (n >= LampCount ? Period : 0), yy = LampOff[n % LampCount];
                    double px = x, py = y;
                    for (int k = 1; k <= 14; k++)
                    {
                        double f = k / 14.0, s = f * f * (3 - 2 * f);
                        double nx = x + (xx - x) * f, ny = y + (yy - y) * s;
                        Stroke(px, py, nx, ny, .8, .8, 0x57401C, 0x8E6B33, early ? 6 : 86, early ? 6 : 80, 120);
                        px = nx;
                        py = ny;
                    }
                }
            }

            void Layer(int depth, int count, double length, int sky)
            {
                for (int i = 0; i < count; i++)
                {
                    int id = i * 3 + depth * 977;
                    double at = (i + Seed(id)) * Period / count;
                    double side = (i & 1) == 0 ? -1 : 1;
                    double lean = (.30 + .92 * Seed(id + 311)) * side, size = length * (.72 + .46 * Seed(id + 733));
                    if (depth > 2)
                        lean = (.14 + .58 * Seed(id + 311)) * side;
                    else if (Seed(id + 77) > .87)
                        lean = Math.PI - lean;
                    // Longer sprigs lie closer to the stem, so the outline stays loose
                    // without any one twig reaching across the page.
                    size = Math.Min(size, (Reach - 5.5) / Math.Max(.28, Math.Abs(Math.Sin(lean))));
                    Sprig(at, side * 1.6 * Seed(id + 97), lean, size, id, depth, sky);
                }
            }

            void Sprig(double x, double y, double turn, double length, int id, int depth, int sky)
            {
                double curl = (Seed(id + 21) - .5) * .7, warm = Seed(id + 45);
                bool young = depth > 2;
                if (young)
                    depth -= 2;
                int pairs = (int)(length * 1.12);
                double step = length / pairs, a = turn, join = 1 - Smooth((Seam(x) - 14) / 30);
                for (int k = 0; k <= pairs; k++)
                {
                    double f = k / (double)pairs, nx = x + Math.Cos(a) * step, ny = y + Math.Sin(a) * step;
                    int bark = depth == 0 ? 0x1D2118 : 0x4A3B22;
                    int born = young ? (int)Math.Min(36, 3 + 2.4 * Math.Abs(y) + 12 * f) : (int)(72 + 84 * Math.Abs(y) / Reach + 26 * f);
                    Stroke(x, y, nx, ny, .9 - .4 * f, .8 - .4 * f, bark, bark, born, born + 6, 60);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double jitter = Seed(id * 17 + k * 5 + side);
                        double spread = (.98 - .52 * f * f) * (.80 + .42 * jitter);
                        double needle = (6.9 - 2.5 * f * f) * (.78 + .36 * Seed(id * 29 + k * 3 + side)) * (young ? .84 : 1);
                        double b = a + side * spread;
                        double tx = x + Math.Cos(b) * needle, ty = y + Math.Sin(b) * needle;
                        // Soft light from above and slightly to one side.
                        double level = sky == 0 ? 1 : join, lx = .36 + .44 * level, ly = .88 * sky - (.42 + .88 * sky) * level;
                        double across = Math.Abs(Math.Cos(b) * ly - Math.Sin(b) * lx);
                        double lit = (.26 + .74 * across) * (.74 + .48 * jitter);
                        int root, tip;
                        if (depth == 0)
                        {
                            root = 0x061A17;
                            tip = Mix(0x0B2B25, 0x1B5442, lit);
                        }
                        else if (depth == 1)
                        {
                            root = 0x0A2D22;
                            tip = Mix(0x155038, Mix(0x3B8E5C, 0x4C9A73, warm), lit);
                        }
                        else
                        {
                            root = 0x124631;
                            tip = Mix(0x246C48, Mix(0x8FCB86, 0x86C9A6, warm), lit);
                        }
                        Stroke(x, y, tx, ty, (depth == 2 ? 1.02 : .96) * (young ? .86 : 1), .42, root, tip, born, born + (young ? 10 : 36),
                               (int)((depth == 0 ? 62 : depth == 1 ? 142 : 226) * (.62 + .38 * jitter)));
                        // Rime catches on needles that face the sky.
                        double open = sky == 0 ? .32 * jitter : Smooth((ty * sky + 1.5) / 11) * (.4 + .6 * across);
                        if (!young && depth > 0 && Seed(id * 41 + k * 11 + side) < open * .62 * Smooth((Seam(x) - 6) / 12))
                            Rime(x + (tx - x) * .34, y + (ty - y) * .34, tx, ty, depth == 2 ? .95 : .78,
                                 (int)(70 + 150 * Seed(id + k * 7)));
                    }
                    x = nx;
                    y = ny;
                    a += curl / pairs;
                }
                // The bud at the end of a twig.
                if (depth == 2 && warm > (young ? .80 : .52))
                    Stroke(x, y, x + Math.Cos(a) * 1.7, y + Math.Sin(a) * 1.7, 1.7, .9, 0x6B4727, 0xC08A4E, young ? 40 : 150, young ? 44 : 160, 210);
            }

            // Snow settles in small ledges: domed above, ragged below, and blue
            // where it turns away from the light.
            void Drifts(int sky)
            {
                int count = sky == 0 ? 58 : 80;
                for (int i = 0; i < count; i++)
                {
                    double x = (i + Seed(i * 5 + 61)) * Period / count, w = sky == 0 ? 2.4 + 3.6 * Seed(i * 11 + 17) : 3.4 + 6.4 * Seed(i * 11 + 17);
                    double y = sky == 0 ? (Seed(i * 3 + 7) - .5) * 24 : sky * (2.5 + 11 * Seed(i * 3 + 7));
                    if (Seam(x) > (sky == 0 ? 2.5 + w * .5 : w + .5))
                        Ledge(x, y, w, 1.7 + w * .26, sky, (int)(80 + 140 * Seed(i * 23 + 9)), i * 57);
                }
            }

            void Ledge(double x, double y, double w, double h, int sky, int born, int salt)
            {
                double cx = x * Scale, cy = Middle + y * Scale, r = (w + 2) * Scale;
                for (int j = Math.Max(0, (int)(cy - r)); j <= Math.Min(Rows - 1, (int)(cy + r)); j++)
                    for (int i = (int)Math.Floor(cx - r); i <= (int)(cx + r); i++)
                    {
                        double dx = (i + .5 - cx) / Scale, dy = (j + .5 - cy) / Scale;
                        // On a hanging length, up runs along the stem.
                        double a = (sky == 0 ? dy : dx) / w, b = sky == 0 ? dx : dy * sky;
                        if (a <= -1 || a >= 1)
                            continue;
                        double round = Math.Pow(1 - a * a, .55);
                        double crest = h * round * (.70 + .55 * Noise(a * 1.7 + 5, salt)), under = -(.5 + 1.5 * Noise(a * 3.1 + 9, salt + 1)) * round;
                        double cover = Math.Min(Unit((crest - b) * Scale + .5), Unit((b - under) * Scale + .5));
                        if (cover <= 0)
                            continue;
                        double f = Unit((b - under) / Math.Max(.4, crest - under));
                        double light = Smooth(f * 1.55 - .12) - .16 * a;
                        Dust(((i % Width + Width) % Width) * Rows + j, Mix(0x86A9CB, 0xFDFEFF, light), cover * .98, born + (int)(30 * Math.Abs(a)));
                    }
            }

            void Rime(double x, double y, double xx, double yy, double width, int born)
            {
                Trace(x, y, xx, yy, width, width * .55, (p, f, a) =>
                    Dust(p, Mix(0xC9DCEC, 0xFFFFFF, f), a * (.45 + .55 * f), born));
            }

            // Colour and coverage share one word. Its threshold lives in the low
            // byte of blue, which snow can spare.
            void Dust(int p, int rgb, double a, int born)
            {
                int alpha = (int)(255 * Unit(a));
                if (alpha < 3)
                    return;
                Over(Frosting, p, (uint)EdgeCanvas.Tint(rgb, alpha), 256);
                if (Rise[p] == 0 || Rise[p] > born)
                    Rise[p] = (byte)Math.Max(1, Math.Min(255, born));
            }

            internal byte[] Rise { get { return rise ?? (rise = new byte[Width * Rows]); } }
            byte[] rise;

            void Stroke(double x, double y, double xx, double yy, double w0, double w1, int root, int tip,
                        int born0, int born1, int light)
            {
                Trace(x, y, xx, yy, w0, w1, (p, f, a) => {
                    int alpha = (int)(255 * a);
                    Over(needle, p, (uint)EdgeCanvas.Tint(Mix(root, tip, f), alpha), 256);
                    if (alpha > 96 || Born[p] == 0)
                    {
                        Born[p] = (byte)Math.Max(1, Math.Min(255, born0 + (int)((born1 - born0) * f)));
                        shine[p] = (byte)Math.Min(255, light * (.35 + .65 * f));
                    }
                });
            }

            void Trace(double x, double y, double xx, double yy, double w0, double w1, Action<int, double, double> put)
            {
                double ax = x * Scale, ay = Middle + y * Scale, vx = (xx - x) * Scale, vy = (yy - y) * Scale;
                double inv = 1 / Math.Max(.0001, vx * vx + vy * vy), r = Math.Max(w0, w1) * Scale * .5 + .6;
                int top = Math.Max(0, (int)(Math.Min(ay, ay + vy) - r)), end = Math.Min(Rows - 1, (int)(Math.Max(ay, ay + vy) + r));
                int from = (int)Math.Floor(Math.Min(ax, ax + vx) - r), to = (int)(Math.Max(ax, ax + vx) + r);
                for (int i = from; i <= to; i++)
                    for (int j = top; j <= end; j++)
                    {
                        double dx = i + .5 - ax, dy = j + .5 - ay, f = Unit((dx * vx + dy * vy) * inv);
                        double d = Math.Sqrt((dx - f * vx) * (dx - f * vx) + (dy - f * vy) * (dy - f * vy));
                        double half = (w0 + (w1 - w0) * f) * Scale * .5, a = Unit(half + .5 - d) * Math.Min(1, half * 2);
                        if (a > .02)
                            put(((i % Width + Width) % Width) * Rows + j, f, a);
                    }
            }
        }

        // One set of woven materials for each display scale. The last few stay.
        internal sealed class Kit
        {
            internal readonly double Scale;
            internal readonly Garland[] Swag;
            internal readonly Fern Frost;
            // Where each pixel of a corner falls on the cloth: distance round the
            // bend and depth across it. The same for every screen at this scale.
            internal readonly int Bend;
            internal readonly float[] Round;
            internal readonly byte[] Across;

            Kit(double scale)
            {
                Scale = scale;
                Bend = Turn(scale);
                Round = new float[Bend * Bend];
                Across = new byte[Bend * Bend];
                for (int i = 0; i < Bend; i++)
                    for (int j = 0; j < Bend; j++)
                        Across[i * Bend + j] = (byte)Curve(Bend / scale, scale, i, j, out Round[i * Bend + j]);
                Swag = new Garland[3];
                Fern frost = null;
                Shared(4, i => {
                    if (i < 3)
                        Swag[i] = new Garland(scale, i == 0 ? -1 : i == 1 ? 0 : 1);
                    else
                        frost = new Fern(scale);
                });
                Frost = frost;
            }

            // How many rows the strips along the top and bottom take up. It is 62 units,
            // rounded up to a whole pixel, and the sides start on the very next row.
            internal static int Turn(double scale) { return (int)Math.Ceiling(62 * (float)scale); }

            // Zero means the garland never reaches this pixel.
            internal static int Curve(double corner, double scale, int i, int j, out float round)
            {
                double px = corner - (i + .5) / scale, py = corner - (j + .5) / scale, middle = corner - Scene.Rest;
                double r = Math.Sqrt(px * px + py * py), reach = Garland.Reach;
                round = 0;
                if (px <= 0 || py < 0 || Math.Abs(r - middle) > reach - .1)
                    return 0;
                round = (float)(-Math.Atan2(px, py) * middle);
                return Math.Max(0, (int)Math.Ceiling(reach * scale) + (int)Math.Floor((middle - r) * scale + .5));
            }

            // The last few scales. A screen that needs one waits only for its own.
            sealed class Loom
            {
                internal double Scale;
                internal Piece<Kit> Kit;
            }

            static readonly object gate = new object();
            static volatile Loom[] looms = new Loom[0];

            // Null when it could not be woven. Leave the garland out of the picture.
            internal static Kit For(double scale) { return At(scale).Kit.Ask(); }

            static Loom At(double scale)
            {
                foreach (var known in looms)
                    if (Math.Abs(known.Scale - scale) < .0005)
                        return known;
                lock (gate)
                {
                    foreach (var known in looms)
                        if (Math.Abs(known.Scale - scale) < .0005)
                            return known;
                    var list = new List<Loom>(looms);
                    if (list.Count > 3)
                        list.RemoveAt(0);
                    var made = new Loom { Scale = scale, Kit = new Piece<Kit>(() => new Kit(scale)) };
                    list.Add(made);
                    looms = list.ToArray();
                    return made;
                }
            }
        }
    }
}

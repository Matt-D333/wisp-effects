// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    // Water in four forms: a crystal, a window fern, a breath of powder and a
    // drift. White ice carries a blue edge so that it also shows on paper.
    internal static partial class Yule
    {
        internal static class Ice
        {
            internal const int Kinds = 12, PuffKinds = 4;
            internal static readonly Sprite[] Crystal = Crystals();
            internal static readonly Sprite[] Puff = Puffs();
            // The blue side of each crystal. Laid just under it, it draws white ice on a
            // white page.
            internal static readonly Sprite[] Shadow = Shadows();

            static Sprite[] Crystals()
            {
                var set = new Sprite[Kinds];
                for (int i = 0; i < Kinds; i++)
                    set[i] = Grow(i);
                return set;
            }

            static Sprite[] Shadows()
            {
                var set = new Sprite[Kinds];
                for (int i = 0; i < Kinds; i++)
                {
                    var ice = Crystal[i];
                    set[i] = new Sprite(ice.Size, ice.Extent, () => {
                        var pixels = (int[])ice.Level[0].Clone();
                        for (int p = 0; p < pixels.Length; p++)
                            pixels[p] = EdgeCanvas.Tint(0x2C62A4, (int)((uint)pixels[p] >> 24) * 165 / 255);
                        return pixels;
                    });
                }
                return set;
            }

            // Each arm is folded onto one twelfth of the crystal. Branches leave
            // at sixty degrees because that is the only angle ice allows.
            static Sprite Grow(int kind)
            {
                int salt = kind * 101 + 17, n = 3 + kind % 3;
                double[] at = new double[n], size = new double[n];
                for (int i = 0; i < n; i++)
                {
                    at[i] = .24 + .60 * (i + .35 + .5 * Seed(salt + i)) / n;
                    size[i] = (.17 + .27 * Seed(salt + 9 + i * 3)) * (1.12 - .62 * at[i]);
                }
                double plate = .13 + .15 * Seed(salt + 50) * (kind % 4 == 1 ? 1.5 : 1), tip = kind % 3 == 0 ? .10 : kind % 3 == 1 ? .055 : 0;
                bool broad = kind % 4 == 1, fern = kind % 4 == 2;
                double w = broad ? .042 : .027;
                const double cx = .5, cy = .8660254;
                return Bake(112, 1.06, (x, y) => {
                    double r = Math.Sqrt(x * x + y * y), a = Math.Atan2(y, x) / (Tau / 6);
                    if (r > 1.05)
                        return new Tone();
                    a = (a - Math.Floor(a + .5)) * Tau / 6;
                    double u = r * Math.Cos(a), v = Math.Abs(r * Math.Sin(a)), skew = r * Math.Sin(a);
                    // Distance outside each strut, thinner towards the point.
                    double d = v - w * (1.15 - .55 * u) + Math.Max(0, u - 1) * 3;
                    for (int i = 0; i < n; i++)
                    {
                        double px = u - at[i], f = Math.Max(0, Math.Min(size[i], px * cx + v * cy));
                        double e = Math.Sqrt((px - f * cx) * (px - f * cx) + (v - f * cy) * (v - f * cy));
                        d = Math.Min(d, e - w * (.92 - .42 * f / size[i]));
                        if (fern || size[i] > .27)
                            for (int k = 1; k < 3; k++)
                            {
                                // Side shoots run parallel to the main arm.
                                double s = size[i] * k * .33, sx = u - at[i] - s * cx, sy = v - s * cy;
                                double g = Math.Max(0, Math.Min(size[i] * (.52 - .15 * k), sx));
                                d = Math.Min(d, Math.Sqrt((sx - g) * (sx - g) + sy * sy) - w * .55);
                            }
                    }
                    double hex = u * .8660254 + v * .5;
                    d = Math.Min(d, Math.Abs(hex - plate) - w * .62);
                    d = Math.Min(d, Math.Abs(hex - plate * .52) - w * .38);
                    if (tip > 0)
                    {
                        double t = (Math.Abs(u - .93 + tip) * .62 + v) - tip * .62;
                        d = Math.Min(d, Math.Abs(t) - w * .55);
                    }
                    double cover = Unit(.5 - d * 52), rim = Unit(.5 - (d - .026) * 40);
                    // A pane of clear ice fills the heart and the crooks of the arms.
                    double pane = Unit((plate - hex) * 40) * .34 + (broad ? Unit((.30 - v * 2.2 - Math.Abs(u - .55)) * 12) * .20 : 0);
                    var ice = Tone.Of(0x7FB2E0, pane).Under(Tone.Of(IceEdge, rim * .80));
                    double light = .62 + .38 * (skew < 0 ? 1 : -1) * Math.Sin(a * 6 + 1.1);
                    var core = Tone.Of(0xB9DBF5).To(Tone.Of(0xFFFFFF), light + .34 * Unit(-d * 38));
                    core.A = cover;
                    return ice.Under(core);
                });
            }

            // Loose powder: grains and nothing between them. Each grain is white with a
            // blue edge, so a handful shows on a white page as well as on a dark one.
            internal const int HandKinds = 5;
            internal static readonly Sprite[] Powder = Handfuls();

            static Sprite[] Handfuls()
            {
                var set = new Sprite[HandKinds];
                for (int i = 0; i < HandKinds; i++)
                    set[i] = Handful(i);
                return set;
            }

            static Sprite Handful(int i)
            {
                return Cast(168, 1, (c, mid) => {
                    for (int k = 0; k < 230; k++)
                    {
                        // Three threads of wind, thick in the middle and loose at the ends.
                        int id = i * 4001 + k * 7 + 500;
                        double f = Seed(id) + Seed(id + 1) - 1, stray = Seed(id + 2) + Seed(id + 3) - 1, g = Seed(id + 4);
                        double x = f * .92, y = (k % 3 - 1) * .24 + .16 * Math.Sin(f * 4 + i * 2 + k % 3) + stray * (.16 + .34 * Math.Abs(f));
                        if (x * x + y * y > .84)
                            continue;
                        double r = .0105 + .021 * g * g * g, a = .60 + .40 * Seed(id + 5);
                        // Its own small shadow first, then a crisp edge, then the lit face.
                        c.Dot(mid + x + .4 * r, mid + y + .6 * r, r + .011, 0x4A7DBC, .50 * a);
                        c.Dot(mid + x, mid + y, r + .008, 0x4C8EDA, .72 * a);
                        c.Dot(mid + x - .15 * r, mid + y - .2 * r, r * .98, 0xFFFFFF, a);
                    }
                });
            }

            static Sprite[] Puffs()
            {
                var set = new Sprite[PuffKinds];
                for (int i = 0; i < PuffKinds; i++)
                {
                    int salt = i * 517 + 11;
                    set[i] = Bake(64, 1, (x, y) => {
                        double r = Math.Sqrt(x * x + y * y);
                        if (r >= 1)
                            return new Tone();
                        double n = .55 * Noise(x * 2.6 + 9, y * 2.6 + 9, salt) + .29 * Noise(x * 6 + 20, y * 6 + 20, salt + 1) +
                                   .16 * Noise(x * 13 + 40, y * 13 + 40, salt + 2);
                        double a = Smooth((n + .34 - r * .98) * 1.9) * Smooth((1 - r) * 2.2);
                        var t = Tone.Of(0xA8C6E4).To(Tone.Of(0xFFFFFF), .38 + 1.2 * (n - .4) - .34 * y);
                        t.A = a;
                        return t;
                    });
                }
                return set;
            }
        }

        // Frost creeping out of a corner of the glass. Red would be wrong here,
        // so every channel holds a different fact: coverage, light and birth.
        internal sealed class Fern
        {
            internal const int Long = 176, Deep = 62;
            internal readonly int Width, Rows;
            internal readonly byte[] Cover, Light, Born;
            // The finished frost, and the painted part of each of its columns.
            internal readonly int[] Rimed;
            internal readonly byte[] First, Final;
            readonly double scale;

            internal Fern(double scale)
            {
                this.scale = scale;
                Width = (int)Math.Round(Long * scale);
                Rows = (int)Math.Round(Deep * scale);
                Cover = new byte[Width * Rows];
                Light = new byte[Width * Rows];
                Born = new byte[Width * Rows];
                // Only the half below the diagonal is drawn. The other edge of the
                // screen reads the same table with its axes exchanged.
                // Fronds spread until they meet a neighbour, as frost does on a pane.
                double[] from = { 0, 0, 0, 40, 84, 16 }, turns = { .06, .30, .60, .34, .30, .62 },
                         lengths = { 168, 104, 70, 84, 66, 46 }, curls = { .22, .46, .34, -.50, -.62, -.7 };
                owner = new byte[Width * Rows];
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < from.Length; i++)
                        Frond(from[i], from[i] > 0 ? 1.5 : -1, turns[i], lengths[i], curls[i], i, pass == 1);
                owner = null;
                Rimed = new int[Width * Rows];
                First = new byte[Width];
                Final = new byte[Width];
                for (int i = 0; i < Width; i++)
                    for (int j = Rows - 1; j >= 0; j--)
                    {
                        int q = i >= j ? i * Rows + j : j * Rows + i, cover = Cover[q] * 168 / 255;
                        if (cover == 0)
                            continue;
                        Rimed[i * Rows + j] = EdgeCanvas.Tint(Tinge(Light[q]), cover);
                        First[i] = (byte)j;
                        if (Final[i] == 0)
                            Final[i] = (byte)(j + 1);
                    }
            }

            internal static int Tinge(int light) { return Mix(0x6FA2D2, 0xF6FBFF, light * (1 / 255.0)); }

            byte[] owner;

            void Frond(double x, double y, double turn, double length, double curl, int id, bool barbs)
            {
                int steps = (int)(length / 2.7);
                double step = length / steps, born = x;
                for (int k = 0; k < steps; k++)
                {
                    double f = k / (double)steps, nx = x + Math.Cos(turn) * step, ny = y + Math.Sin(turn) * step;
                    if (!barbs)
                        Mark(x, y, nx, ny, 1.5 - 1.05 * f, born + k * step, .95 - .25 * f, id + 1);
                    else if (k > 0)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            // Barbs sweep forward and each carries its own finer comb.
                            double plume = Math.Sin(Math.PI * Math.Pow(.05 + .90 * f, .62));
                            double size = length * .235 * plume * (.80 + .34 * Seed(id * 91 + k * 3 + side));
                            Barb(x, y, turn + side * .86, size, -side * .40, side, born + k * step, id + 1, k);
                        }
                    turn += curl / steps + .035 * (Seed(id * 57 + k) - .5);
                    x = nx;
                    y = ny;
                }
            }

            void Barb(double x, double y, double turn, double length, double curl, int side, double born, int id, int salt)
            {
                double step = 1.5;
                int steps = (int)(length / step);
                for (int k = 0; k < steps; k++)
                {
                    double f = k / (double)steps, nx = x + Math.Cos(turn) * step, ny = y + Math.Sin(turn) * step;
                    int i = (int)(nx * scale), j = (int)(ny * scale);
                    if (i < 0 || j < 0 || i >= Width || j >= Rows)
                        return;
                    int near = owner[i * Rows + j];
                    if (near != 0 && near != id && k > 1)
                        return;
                    Mark(x, y, nx, ny, .74 - .40 * f, born + k * step, .78 - .40 * f, id);
                    if (salt % 3 == 0 && k % 2 == 1 && f < .8)
                    {
                        double b = turn - side * .9, reach = 2.6 * (1 - f) + .9;
                        Mark(nx, ny, nx + Math.Cos(b) * reach, ny + Math.Sin(b) * reach, .5, born + k * step + 3, .55 - .3 * f, id);
                    }
                    turn += curl / steps;
                    x = nx;
                    y = ny;
                }
            }

            void Mark(double x, double y, double xx, double yy, double width, double born, double strength, int id)
            {
                double ax = x * scale, ay = y * scale, vx = (xx - x) * scale, vy = (yy - y) * scale;
                double inv = 1 / Math.Max(.001, vx * vx + vy * vy), half = width * scale * .5, r = half + .7;
                for (int j = Math.Max(0, (int)(Math.Min(ay, ay + vy) - r)); j <= Math.Min(Rows - 1, (int)(Math.Max(ay, ay + vy) + r)); j++)
                    for (int i = Math.Max(0, (int)(Math.Min(ax, ax + vx) - r)); i <= Math.Min(Width - 1, (int)(Math.Max(ax, ax + vx) + r)); i++)
                    {
                        double dx = i + .5 - ax, dy = j + .5 - ay, f = Unit((dx * vx + dy * vy) * inv);
                        double across = (dx * vy - dy * vx) * Math.Sqrt(inv), d = Math.Sqrt((dx - f * vx) * (dx - f * vx) + (dy - f * vy) * (dy - f * vy));
                        double a = Unit(half + .5 - d) * Math.Min(1, half * 2.2) * strength;
                        int p = i * Rows + j, value = (int)(255 * a);
                        if (value <= Cover[p])
                            continue;
                        Cover[p] = (byte)value;
                        owner[p] = (byte)id;
                        Light[p] = (byte)(255 * Unit(.62 - .5 * across / Math.Max(.6, half)));
                        Born[p] = (byte)Math.Min(255, 1 + born * 1.35);
                    }
            }
        }
    }
}

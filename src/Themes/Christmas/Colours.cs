// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Concurrent;

namespace WispDesktop
{
    // Two hues dress the room. The first is ribbon, berries and glass, the second
    // is the fir. Snow stays snow and a flame stays a flame, so one matrix over
    // every pixel would not do.
    internal sealed partial class ChristmasDesign
    {
        readonly ColourRecipe recipe;
        readonly Yule.Dye dye;

        internal ChristmasDesign() : this(swatches.Original) {}

        ChristmasDesign(ColourRecipe choice)
        {
            recipe = choice;
            dye = Yule.Dye.For(choice, swatches.Original);
        }

        internal override ColourRecipe Colours { get { return recipe; } }
        internal override ThemeDesign WithColours(ColourRecipe next) { return new ChristmasDesign(next); }

        // Every way in calls this first. Two designs may take turns on one thread.
        void Wear() { Yule.Wear(dye); }
    }

    internal static partial class Yule
    {
        [ThreadStatic] static Dye worn;

        internal static void Wear(Dye dye) { worn = dye; }

        // Shared artwork is baked in its own colours, whoever asks for it first.
        static T Bare<T>(Func<T> bake)
        {
            var was = worn;
            worn = null;
            try { return bake(); }
            finally { worn = was; }
        }

        // The one way to ask for a colour. Stamp, Satin, Flame and Pools ask for
        // themselves. Wrap every other colour that is drawn, once.
        internal static int Dyed(int rgb)
        {
            var dye = worn;
            return dye == null || dye.Plain ? rgb : dye.Of(rgb);
        }

        // A burning flame. Lamps and brass may go silver, but a cold flame on white
        // paper is not there at all.
        static int Fire(int rgb) { return Mix(Dyed(rgb), rgb, Worn.Ember); }

        static Dye Worn { get { return worn ?? Dye.Natural; } }

        internal sealed class Dye
        {
            internal static readonly Dye Natural = new Dye(354, 152, 1, true);

            // Dragging a slider makes a new choice at every step. Only the last
            // three keep their dyed artwork, and each dyes only what is drawn.
            const int Kept = 3;
            static readonly object gate = new object();
            static readonly Dye[] recent = new Dye[Kept];
            static int turn;

            internal readonly bool Plain;
            readonly double ribbon, fir, ribbonFade, firFade, alike, flock, champagne, cool, sugar, shade;
            // Both sliders on one hue make candy stripes. White needs something dark to
            // stand on, so the fir keeps a deep green of its own and gold turns to sugar.
            internal readonly bool Striped;
            // How much warmth a flame keeps, and how cold the room is round it.
            internal readonly double Ember, Frost;
            readonly ColourRecipe choice;
            // What lamplight adds to a needle, out of 256 for each colour.
            internal readonly int Red, Green, Blue;

            readonly int[][] table = new int[32][];
            ConcurrentDictionary<Sprite, Sprite> sprites = new ConcurrentDictionary<Sprite, Sprite>();
            ConcurrentDictionary<Garland, Piece<Garland>> cloths = new ConcurrentDictionary<Garland, Piece<Garland>>();
            readonly int[][] pools = new int[2][];

            internal static Dye For(ColourRecipe wanted, ColourRecipe original)
            {
                if (wanted.Matches(original))
                    return Natural;
                lock (gate)
                {
                    foreach (var known in recent)
                        if (known != null && known.choice.Matches(wanted))
                            return known;
                    var made = new Dye(wanted);
                    if (recent[turn] != null)
                        recent[turn].Drop();
                    recent[turn] = made;
                    turn = (turn + 1) % Kept;
                    return made;
                }
            }

            Dye(ColourRecipe r) : this(r.BaseHue, r.TipHue, r.Strength * .01, false) { choice = r; }

            Dye(double first, double second, double strength, bool plain)
            {
                Plain = plain;
                ribbon = first;
                fir = second;
                // With both hues alike, ribbon would be lost in the branches. Then the
                // fir is silvered in a cold room and flocked white in a warm one.
                double apart = Math.Abs(Around(first - second));
                alike = plain ? 0 : 1 - Smooth((apart - 14) / 34);
                flock = alike * (1 - Cold(second));
                champagne = Smooth((second - 26) / 12) * (1 - Smooth((second - 62) / 18));
                Striped = !plain && apart < 2 && strength > .3;
                shade = 1;
                ribbonFade = 1 - strength;
                firFade = Math.Max(1 - strength, .74 * alike);
                if (Striped)
                {
                    fir = 160;
                    firFade = 1 - strength;
                    flock = 0;
                    shade = .82;
                    sugar = .8;
                }
                // Two cold hues ask for cool white lamps and silver instead of brass.
                double cold = Math.Min(Cold(first), Cold(second));
                cool = Math.Max(1 - strength, cold);
                Ember = plain ? 0 : .92 * strength;
                Frost = plain ? 0 : cold * strength;
                int lamp = plain ? 0xFFB04A : Of(0xFFB04A);
                Red = (lamp >> 16) + 1;
                Green = (lamp >> 8 & 255);
                Blue = lamp & 255;
            }

            static double Cold(double hue) { return Smooth((hue - 168) / 22) * (1 - Smooth((hue - 248) / 26)); }

            static double Around(double d)
            {
                d %= 360;
                return d > 180 ? d - 360 : d <= -180 ? d + 360 : d;
            }

            void Drop()
            {
                sprites = new ConcurrentDictionary<Sprite, Sprite>();
                cloths = new ConcurrentDictionary<Garland, Piece<Garland>>();
            }

            // A colour says what it is made of. The borders between the materials are
            // soft, because lamplight on a needle is a little of both.
            internal int Of(int rgb)
            {
                double r = (rgb >> 16 & 255) / 255.0, g = (rgb >> 8 & 255) / 255.0, b = (rgb & 255) / 255.0;
                double v = Math.Max(r, Math.Max(g, b)), low = Math.Min(r, Math.Min(g, b)), c = v - low;
                if (c < .008)
                    return rgb;
                double h = 60 * (v == r ? (g - b) / c : v == g ? 2 + (b - r) / c : 4 + (r - g) / c), s = c / v;
                if (h < 0)
                    h += 360;
                double berry = h > 180 ? Smooth((h - 268) / 34) : 1 - Smooth((h - 15) / 11);
                double leaf = Smooth((h - 60) / 28) * (1 - Smooth((h - 174) / 20)), ice = Smooth((h - 174) / 20) * (1 - Smooth((h - 268) / 34));
                double flame = h > 180 ? 0 : Math.Max(0, 1 - berry - Smooth((h - 60) / 28));
                double or = r * ice, og = g * ice, ob = b * ice;
                if (berry > 0)
                    Add(ribbon + Around(h - 354), s, v, ribbonFade, berry, .34, ref or, ref og, ref ob);
                if (leaf > 0)
                {
                    double x = 0, y = 0, z = 0;
                    Add(fir + Around(h - 152), s, v * shade, firFade, 1, .32, ref x, ref y, ref z);
                    // Sage in the depths, then warm white at the tips, as when a fir is flocked by hand.
                    // Grey in between would look dead on a dark page.
                    if (flock > 0)
                    {
                        double tip = Smooth((v - .15) / .44), deep = Smooth((v - .06) / .24);
                        double gold = champagne * tip, u = .20 + .20 * deep + .54 * tip, k = flock * .97;
                        x += (u * (.62 + .12 * deep + .31 * tip + .03 * gold) - x) * k;
                        y += (u * (1.02 - .05 * deep + .03 * tip - .04 * gold) - y) * k;
                        z += (u * (.84 - .04 * deep + .12 * tip - .20 * gold) - z) * k;
                    }
                    or += leaf * x;
                    og += leaf * y;
                    ob += leaf * z;
                }
                if (flame > 0)
                {
                    double x, y, z;
                    // Dark brass keeps its colour. It is the edge that pale things have on paper.
                    double white = sugar * Smooth((v - .55) / .40);
                    if (white > 0)
                    {
                        Hsv(h, s * (1 - .62 * white), v + (1 - v) * .10 * white, out x, out y, out z);
                        r += flame * (x - r);
                        g += flame * (y - g);
                        b += flame * (z - b);
                    }
                    Hsv(214, s * .34, v + (1 - v) * .12, out x, out y, out z);
                    or += flame * (r + (x - r) * cool);
                    og += flame * (g + (y - g) * cool);
                    ob += flame * (b + (z - b) * cool);
                }
                return Byte(or) << 16 | Byte(og) << 8 | Byte(ob);
            }

            // The other side of the ribbon: white where there is only one hue, and
            // otherwise the hue of the fir.
            internal int Lining(int rgb)
            {
                return Plain ? rgb : Mix(Mix(Of(rgb), Of(0x1F7F55), .85), 0xE4EAF2, .94 * alike);
            }

            internal int Sheen(int dyed) { return Mix(dyed, 0xFFFFFF, .94 * alike); }

            // The same light and shade in another hue, or in silver as the strength goes.
            static void Add(double hue, double s, double v, double fade, double share, double lift, ref double r, ref double g, ref double b)
            {
                double x, y, z, u, w, q;
                hue = ((hue % 360) + 360) % 360;
                // Blue looks darker than red at the same strength. Give some back.
                double deep = Smooth((hue - 205) / 40) * (1 - Smooth((hue - 268) / 30));
                // Yellow and green shout sooner than red does.
                double loud = Smooth((hue - 48) / 16) * (1 - Smooth((hue - 140) / 30)) * Smooth((s - .5) / .3);
                Hsv(hue, s * (1 - .20 * deep - .27 * loud), v + (1 - v) * .20 * deep * v - .22 * loud * v, out x, out y, out z);
                Hsv(214, Math.Min(.15, s * .5), lift + (.985 - lift) * v, out u, out w, out q);
                r += share * (x + (u - x) * fade);
                g += share * (y + (w - y) * fade);
                b += share * (z + (q - z) * fade);
            }

            static void Hsv(double h, double s, double v, out double r, out double g, out double b)
            {
                h /= 60;
                r = v * (1 - s * Unit(2 - Math.Abs(h - 3)));
                g = v * (1 - s * Unit(Math.Abs(h - 2) - 1));
                b = v * (1 - s * Unit(Math.Abs(h - 4) - 1));
            }

            static int Byte(double x) { return x <= 0 ? 0 : x >= 1 ? 255 : (int)(x * 255 + .5); }

            // For artwork by the thousand pixels: every eighth shade is worked out, and
            // what lies between keeps its distance from it.
            uint Pixel(uint p)
            {
                uint a = p >> 24;
                if (a == 0)
                    return 0;
                int r = Math.Min(255, (int)((p >> 16 & 255) * 255 / a)), g = Math.Min(255, (int)((p >> 8 & 255) * 255 / a)), b = Math.Min(255, (int)((p & 255) * 255 / a));
                var slice = table[r >> 3];
                if (slice == null)
                {
                    slice = new int[1024];
                    for (int i = 0; i < 1024; i++)
                        slice[i] = Of((r | 7) - 3 << 16 | (i >> 5) * 8 + 4 << 8 | (i & 31) * 8 + 4);
                    table[r >> 3] = slice;
                }
                int rgb = slice[(g >> 3) << 5 | b >> 3], d = ((r & 7) + (g & 7) + (b & 7)) / 3 - 4;
                r = (rgb >> 16) + d;
                g = (rgb >> 8 & 255) + d;
                b = (rgb & 255) + d;
                r = r < 0 ? 0 : r > 255 ? 255 : r;
                g = g < 0 ? 0 : g > 255 ? 255 : g;
                b = b < 0 ? 0 : b > 255 ? 255 : b;
                return a << 24 | ((uint)r * a + 127) / 255 << 16 | ((uint)g * a + 127) / 255 << 8 | ((uint)b * a + 127) / 255;
            }

            internal int[] Paint(int[] pixels)
            {
                var made = new int[pixels.Length];
                for (int i = 0; i < made.Length; i++)
                    if (pixels[i] != 0)
                        made[i] = (int)Pixel((uint)pixels[i]);
                return made;
            }

            internal ulong[] Paint(ulong[] lit)
            {
                var made = new ulong[lit.Length];
                for (int i = 0; i < made.Length; i++)
                    if (lit[i] != 0)
                        made[i] = Garland.Word(Pixel((uint)lit[i]), (int)(lit[i] >> 32 & 0xffff), this);
                return made;
            }

            internal Sprite Of(Sprite natural)
            {
                Sprite made;
                var known = sprites;
                if (known.TryGetValue(natural, out made))
                    return made;
                return known.GetOrAdd(natural, new Sprite(natural.Size, natural.Extent, () => {
                    var pixels = Paint(natural.Level[0]);
                    if (Striped && natural == Bows.Red)
                        Stripe(pixels, natural.Size);
                    return pixels;
                }));
            }

            // Slanting stripes on a bow. White satin keeps the folds of the red.
            static void Stripe(int[] pixels, int size)
            {
                for (int p = 0; p < pixels.Length; p++)
                {
                    uint a = (uint)pixels[p] >> 24;
                    if (a == 0)
                        continue;
                    double x = p % size - size * .5, y = p / size - size * .5, band = Band((Math.Abs(x) * .86 + y * .5) * 7.4 / size + .34);
                    int red = pixels[p] >> 16 & 255, white = (int)Math.Min(a, a * .30 + red * .78);
                    int rgb = Mix(pixels[p] & 0xffffff, white * 243 / 255 << 16 | white * 249 / 255 << 8 | white, band);
                    pixels[p] = (int)(a << 24) | rgb;
                }
            }

            // Two thirds colour and one third white, with an edge a thread wide.
            internal static double Band(double at)
            {
                at -= Math.Floor(at);
                return Smooth(at * 9) * (1 - Smooth((at - .40) * 9));
            }

            internal Garland Of(Garland natural)
            {
                if (Plain)
                    return natural;
                return cloths.GetOrAdd(natural, cloth => new Piece<Garland>(() => new Garland(cloth, this))).Ask() ?? natural;
            }

            // A table of premultiplied light, such as the glow round a lamp.
            internal int[] Glow(int[] natural, int which) { return Plain ? natural : pools[which] ?? (pools[which] = Paint(natural)); }
        }
    }
}

// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace WispDesktop
{
    // A regression check for overlapping boughs, lamps, snow and candy stripes.
    // Measure a second at 60 Hz. Tile averages can miss smaller details, so
    // check saturated red separately at pixel resolution. These sampled scenes
    // cannot certify a display or an arbitrary background as safe.
    internal static class ReleaseLightChecks
    {
        const int Width = 1600, Height = 896, Tile = 32, Rate = 60;
        static readonly double[] linear = LinearLight();

        static double[] LinearLight()
        {
            var values = new double[256];
            for (int i = 0; i < values.Length; i++)
            {
                double s = i / 255.0;
                values[i] = s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4);
            }
            return values;
        }

        static double Light(int pixel)
        {
            return .2126 * linear[pixel >> 16 & 255] + .7152 * linear[pixel >> 8 & 255] + .0722 * linear[pixel & 255];
        }

        // A rise or fall may take several frames. Count the next transition
        // only after a reversal, starting at the most recent peak or trough.
        struct Region
        {
            double low, high;
            int direction, turns;
            internal int Add(double light, int frame)
            {
                if (frame == 0)
                    low = high = light;
                low = Math.Min(light, low);
                high = Math.Max(light, high);
                if (direction <= 0 && light - low >= .10 && low < .80)
                {
                    direction = 1;
                    high = light;
                    turns++;
                }
                else if (direction >= 0 && high - light >= .10 && light < .80)
                {
                    direction = -1;
                    low = light;
                    turns++;
                }
                return turns;
            }
        }

        // WCAG 2.2 general flash and red flash definitions. Evaluate sRGB in
        // linear light, then compare chromaticity in the CIE 1976 u',v' plane.
        static bool Red(int pixel)
        {
            double r = linear[pixel >> 16 & 255];
            return r > 0 && r >= 4 * (linear[pixel >> 8 & 255] + linear[pixel & 255]);
        }

        static void Chroma(int pixel, out double u, out double v)
        {
            double r = linear[pixel >> 16 & 255], g = linear[pixel >> 8 & 255], b = linear[pixel & 255];
            double x = .4124564 * r + .3575761 * g + .1804375 * b;
            double y = .2126729 * r + .7151522 * g + .0721750 * b;
            double z = .0193339 * r + .1191920 * g + .9503041 * b;
            double d = x + 15 * y + 3 * z;
            u = d == 0 ? 0 : 4 * x / d;
            v = d == 0 ? 0 : 9 * y / d;
        }

        static bool RedStep(int a, int b)
        {
            if (a == b || (!Red(a) && !Red(b)))
                return false;
            double u, v, x, y;
            Chroma(a, out u, out v);
            Chroma(b, out x, out y);
            return (x - u) * (x - u) + (y - v) * (y - v) > .20 * .20;
        }

        static void Scene(Color paper, double clock, double level)
        {
            var box = new Rectangle(0, 0, Width, Height);
            var regions = new Region[Height / Tile, Width / Tile];
            var steps = new byte[Width * Height];
            var last = new int[Width * Height];
            var pixels = new int[last.Length];
            using (var rim = new EdgeRenderer.Perimeter())
            using (var page = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(page))
                for (int frame = 0; frame <= Rate; frame++)
                {
                    double u = frame / (Rate * EdgeRenderer.Span(level));
                    g.Clear(paper);
                    if (u < 1)
                    {
                        rim.Frame(null, box, 1.25f, clock, level, .69606040015601389, false, u, 0, 0, 0);
                        rim.CopyTo(g);
                    }
                    ThemeFrames.Read(page, pixels);
                    for (int y = 0; y < Height; y += Tile)
                        for (int x = 0; x < Width; x += Tile)
                        {
                            double sum = 0;
                            for (int j = y; j < y + Tile; j++)
                                for (int i = j * Width + x; i < j * Width + x + Tile; i++)
                                {
                                    sum += Light(pixels[i]);
                                    if (frame != 0 && RedStep(last[i], pixels[i]) && ++steps[i] > 4)
                                        throw new InvalidOperationException("Repeated red transitions at " + i % Width + ", " + i / Width);
                                }
                            if (regions[y / Tile, x / Tile].Add(sum / (Tile * Tile), frame) > 4)
                                throw new InvalidOperationException("Repeated light changes at " + x + ", " + y);
                        }
                    var saved = last;
                    last = pixels;
                    pixels = saved;
                }
        }

        internal static void Run(Theme theme)
        {
            var control = new Region();
            int turns = 0;
            for (int i = 0; i <= Rate; i++)
                turns = control.Add(.5 + .3 * Math.Sin(i * Math.PI / 10), i);
            if (turns < 6 || !RedStep(0xFF0000, 0xFFFFFF) || !RedStep(0x00FF00, 0xFF0000) ||
                RedStep(0xCC0000, 0xF80000) || RedStep(0x000000, 0xFFFFFF))
                throw new InvalidOperationException("Light counter control failed");
            if (!Yule.Warming.Wait(TimeSpan.FromSeconds(45)))
                throw new TimeoutException("Yuletide did not finish preparing");

            // The first two poses come from long paragraphs with and without
            // immediate follow-up typing. The last puts stripes over white.
            var saved = theme.Design.Colours;
            try
            {
                Scene(Color.FromArgb(24, 25, 32), 36.465641389829422, .99944140782106572);
                Scene(Color.White, 27.556058227047032, .84401110928737555);
                theme.SetColours(new ColourRecipe(354, 354, 100));
                Scene(Color.White, 36.465641389829422, .99944140782106572);
            }
            finally
            {
                theme.SetColours(saved);
            }
        }
    }
}

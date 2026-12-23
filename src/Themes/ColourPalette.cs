// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace WispDesktop
{
    // Two colours describe the artist's starting point. Each preset keeps
    // white light, neutral shadows and the original opacity of every stroke.
    internal sealed class ColourPalette
    {
        internal readonly string First, Second;
        internal readonly string[] Names;
        internal readonly ColourRecipe[] Samples;
        internal ColourRecipe Original { get { return Samples[0]; } }

        internal struct Preset
        {
            internal readonly string Name;
            internal readonly ColourRecipe Choice;
            internal Preset(string name, int first, int second, int strength = 100)
            {
                Name = name;
                Choice = new ColourRecipe(first, second, strength);
            }
        }

        internal ColourPalette(string first, int baseHue, string second, int tipHue, params Preset[] presets)
        {
            if (presets.Length != 5)
                throw new ArgumentException("Choose five presets alongside Original.");
            First = first;
            Second = second;
            Samples = new ColourRecipe[6];
            Names = new string[6];
            Samples[0] = new ColourRecipe(baseHue, tipHue, 100);
            Names[0] = "Original";
            for (int i = 0; i < presets.Length; i++)
            {
                Names[i + 1] = presets[i].Name;
                Samples[i + 1] = presets[i].Choice;
            }
            // Reject coincident or opposite source colours at registration.
            new ColourMap(Original, Original);
        }
    }

    // Express a colour as a mix of the two source hues and neutral light.
    // Replace the hues, keeping neutral light fixed. The same coefficients
    // work on straight RGB, premultiplied edges and SVG replay filters.
    internal sealed class ColourMap
    {
        const int Scale = 16384;
        readonly int rr, rg, gr, gg, br, bg;
        internal readonly ColourRecipe Choice;

        internal ColourMap(ColourRecipe source, ColourRecipe choice)
        {
            Choice = choice;
            int a = ColourRecipe.Hue(source.BaseHue), b = ColourRecipe.Hue(source.TipHue);
            int x = (a >> 16) - (a & 255), y = ((a >> 8) & 255) - (a & 255);
            int u = (b >> 16) - (b & 255), v = ((b >> 8) & 255) - (b & 255);
            double det = x * v - y * u;
            if (Math.Abs(det) < 16384)
                throw new ArgumentException("Choose two distinct, non-opposite source hues.");
            int low = ColourRecipe.Hue(choice.BaseHue), high = ColourRecipe.Hue(choice.TipHue);
            double mix = choice.Strength * .01;
            // Solve in the (red - blue, green - blue) plane. Coefficients
            // sum to one on each row so white stays white, even after rounding.
            int[] table = new int[6];
            for (int i = 0; i < 3; i++)
            {
                int shift = (2 - i) * 8;
                int first = ((low >> shift) & 255) - (a & 255);
                int second = ((high >> shift) & 255) - (b & 255);
                double r = (first * v - second * y) / det;
                double g = (second * x - first * u) / det;
                table[2 * i] = (int)Math.Round(Scale * (mix * r + (1 - mix) * .30));
                table[2 * i + 1] = (int)Math.Round(Scale * (mix * g + (1 - mix) * .59));
            }
            rr = table[0]; rg = table[1];
            gr = table[2]; gg = table[3];
            br = table[4]; bg = table[5];
        }

        internal ColorMatrix Matrix()
        {
            var m = new ColorMatrix();
            m[0, 0] = (float)rr / Scale;
            m[1, 0] = (float)rg / Scale;
            m[0, 1] = (float)gr / Scale;
            m[1, 1] = (float)gg / Scale;
            m[0, 2] = (float)br / Scale;
            m[1, 2] = (float)bg / Scale;
            for (int i = 0; i < 3; i++)
                m[2, i] = 1 - m[0, i] - m[1, i];
            return m;
        }

        static int Clamp(int n, int maximum)
        {
            return n < 0 ? 0 : n > maximum ? maximum : n;
        }

        internal int Rgb(int colour, int maximum = 255)
        {
            int b = colour & 255, x = ((colour >> 16) & 255) - b, y = ((colour >> 8) & 255) - b;
            int bias = b * Scale + (Scale >> 1);
            int r = (bias + x * rr + y * rg) >> 14;
            int g = (bias + x * gr + y * gg) >> 14;
            int blue = (bias + x * br + y * bg) >> 14;
            return (Clamp(r, maximum) << 16) | (Clamp(g, maximum) << 8) | Clamp(blue, maximum);
        }

        // No screen readback. These are Wisp's own transparent brush pixels.
        internal uint Pixel(uint p)
        {
            return (p & 0xff000000) | (uint)Rgb((int)p, (int)(p >> 24));
        }

        internal void Paint(int[] pixels, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int p = pixels[i];
                if (p != 0)
                    pixels[i] = (int)Pixel((uint)p);
            }
        }
    }
}

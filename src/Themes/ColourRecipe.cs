// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Globalization;

namespace WispDesktop
{
    // A two-colour gradient for artists whose source ramp runs red → yellow → white.
    // Precompute colours when editing, never at the display's pixel rate.
    internal sealed class ColourRecipe
    {
        internal static readonly ColourRecipe Original = new ColourRecipe(0, 60, 100);
        internal readonly int BaseHue, TipHue, Strength;
        readonly int low, high;

        internal ColourRecipe(int baseHue, int tipHue, int strength)
        {
            if ((uint)baseHue >= 360 || (uint)tipHue >= 360 || (uint)strength > 100)
                throw new ArgumentOutOfRangeException("Colour value");
            BaseHue = baseHue;
            TipHue = tipHue;
            Strength = strength;
            low = Hue(baseHue);
            high = Hue(tipHue);
        }

        internal bool Matches(ColourRecipe other)
        {
            return other != null && other.BaseHue == BaseHue && other.TipHue == TipHue &&
                   other.Strength == Strength;
        }

        internal static int Hue(int hue)
        {
            int t = ((hue % 60) * 255 + 30) / 60;
            switch (hue / 60)
            {
            case 0: return 0xff0000 | t << 8;
            case 1: return (255 - t) << 16 | 0xff00;
            case 2: return 0xff00 | t;
            case 3: return (255 - t) << 8 | 0xff;
            case 4: return t << 16 | 0xff;
            default: return 0xff0000 | (255 - t);
            }
        }

        // R,G,B = the red excess, the yellow excess and a neutral white floor.
        // Retain that floor and the luminance contrast of cooler ash. The browser
        // replay filter uses the same coefficients in sRGB.
        internal int Map(int rgb)
        {
            int r = (rgb >> 16) & 255, g = (rgb >> 8) & 255, b = rgb & 255;
            int grey = (r * 30 + g * 59 + b * 11);
            int result = 0;
            for (int shift = 0; shift <= 16; shift += 8)
            {
                int colour = b * 255 + (r - g) * ((low >> shift) & 255) + (g - b) * ((high >> shift) & 255);
                double part = colour * Strength / 25500.0 + grey * (100 - Strength) / 10000.0;
                result |= Math.Max(0, Math.Min(255, (int)(part + .5))) << shift;
            }
            return result;
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}-{1}-{2}", BaseHue, TipHue, Strength);
        }

        internal static ColourRecipe Parse(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 11)
                return null;
            var fields = value.Split('-');
            int lo, hi, amount;
            var culture = CultureInfo.InvariantCulture;
            if (fields.Length != 3 || !int.TryParse(fields[0], NumberStyles.None, culture, out lo) ||
                !int.TryParse(fields[1], NumberStyles.None, culture, out hi) ||
                !int.TryParse(fields[2], NumberStyles.None, culture, out amount) ||
                (uint)lo >= 360 || (uint)hi >= 360 || (uint)amount > 100)
                return null;
            return new ColourRecipe(lo, hi, amount);
        }
    }
}

// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
namespace WispDesktop
{
    // All bands share the same immutable paint. No render thread mutates a palette.
    internal sealed partial class WarlordDesign
    {
        readonly ColourRecipe recipe;
        readonly int[] ramp;
        readonly int Ash, Copper, Amber, Core, Iron, Black, Rust, Brass, Lava, Gold, Ivory;
        readonly int Cinder, Haze, Smoke, Steam, Shadow, Flare, Flash, Trace;

        internal WarlordDesign() : this(ColourRecipe.Original) {}

        WarlordDesign(ColourRecipe choice)
        {
            recipe = choice;
            ramp = Temper();
            if (!recipe.Matches(ColourRecipe.Original))
                for (int i = 0; i < ramp.Length; i++)
                    ramp[i] = choice.Map(ramp[i]);
            Ash = choice.Map(0xAC7762);
            Copper = choice.Map(0xD14713);
            Amber = choice.Map(0xFF8A23);
            Core = choice.Map(0xFFF4B6);
            Iron = choice.Map(0x322930);
            Black = choice.Map(0x411B16);
            Rust = choice.Map(0x9F3817);
            Brass = choice.Map(0xB36735);
            Lava = choice.Map(0xFF5B0E);
            Gold = choice.Map(0xFFB235);
            Ivory = choice.Map(0xFFF6D4);
            Cinder = choice.Map(0x231821);
            Haze = choice.Map(0x805453);
            Smoke = choice.Map(0x594042);
            Steam = choice.Map(0xFFEBD5);
            Shadow = choice.Map(0x942B08);
            Flare = choice.Map(0xFF6F18);
            Flash = choice.Map(0xFFF0B9);
            Trace = choice.Map(0xFF650E);
        }

        internal override ColourRecipe Colours { get { return recipe; } }
        internal override ThemeDesign WithColours(ColourRecipe next) { return new WarlordDesign(next); }
    }
}

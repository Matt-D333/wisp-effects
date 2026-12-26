// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class MonsoonDesign : VectorDesign
    {
        const int Deep = 0x0B1930, Lake = 0x124B82, Blue = 0x268BDB, Tide = 0x22CFCA;
        const int Foam = 0x96F5F8, Pearl = 0xEDFFFF, Lamp = 0xFFD9A0;

        static readonly ColourPalette swatches = new ColourPalette(
            "Rain", 227, "Spray", 169,
            new ColourPalette.Preset("Abyss", 242, 211, 95),
            new ColourPalette.Preset("Reef", 181, 119),
            new ColourPalette.Preset("Dusk", 288, 353, 98),
            new ColourPalette.Preset("Honey", 19, 52, 99),
            new ColourPalette.Preset("Mist", 227, 169, 0));
        internal override ColourPalette Palette { get { return swatches; } }

        internal override Rectangle PreviewBounds(int scene)
        {
            switch (scene)
            {
            case 5: return SpellScenes.Frame(564, 300, -24);
            case 8: return SpellScenes.Frame(496, 260, -10);
            case 9: return SpellScenes.Frame(316, 212, 0, -28);
            case 10: return SpellScenes.Frame(288, 276, 0, -16);
            case 11: return SpellScenes.Frame(344, 584);
            case 12: return SpellScenes.Frame(596, 264, -6, -64);
            }
            return Rectangle.Empty;
        }

        internal override Theme Describe()
        {
            return new Theme(this, ThemeId.Monsoon, "Ripple", "Monsoon", "Rain on glass.",
                Foam, 0xF1FCFF, Deep, new[] {
                    new Caption(Effect.Letters, "First drops",
                                "A drop breaks on the baseline. Erasing pulls the spray back into the air."),
                    new Caption(Effect.Selection, "Waterline",
                                "A bright bead skims the edge of your selection."),
                    new Caption(Effect.Charge, "Spring tide",
                                "Rain feeds the edges as you type. Enter lifts the water into a rolling wave."),
                    new Caption(Effect.PointerTrail, "Sea mist",
                                "A wake of mist trails behind the pointer."),
                    new Caption(Effect.Click, "Crown splash",
                                "Drops thrown up by the impact settle into ripples."),
                    new Caption(Effect.Drag, "Rivulet",
                                "A silver thread splits into two currents around each bend."),
                    new Caption(Effect.Scroll, "Cloudburst",
                                "Fine rain runs into two streams on either side of the pointer."),
                    new Caption(Effect.CrossDisplays, "Undertow",
                                "A crest turns over as the pointer crosses the join between displays."),
                    new Caption(Effect.CopyPaste, "Condensation",
                                "Copy gathers a bead of light. Paste lets it fall."),
                    new Caption(Effect.Undo, "Receding tide",
                                "A broken ripple runs back towards its first drop."),
                    new Caption(Effect.Save, "Sea glass",
                                "A lens of water catches the light. Check your app for the save result."),
                    new Caption(Effect.SwitchApps, "Horizon",
                                "A narrow swell travels to both sides of the new window."),
                    new Caption(Effect.Taskbar, "Quiet harbour",
                                "A little harbour reflects the last light of day.")
                },
                new VoiceBalance(.88, .82, .73, .81, .84, .78), 136);
        }

        internal override string FirstLine { get { return "Rain at the window"; } }
        internal override string SecondLine { get { return "the tide settling."; } }

        // The undercut and two pin reflections stay legible on an
        // everyday one-pixel bead without allocating a surface per point.
        static void Drop(Marks m, double x, double y, double r, double a, double lean = 0)
        {
            if (a < .01 || r < .11)
                return;
            m.Point(x, y + .15 * r, r * 1.13, Lake, .89 * a);
            m.Point(x, y, r * .91, Blue, .67 * a);
            if (r > 1.83)
            {
                double tip = x + lean * r;
                m.Bend(x - r, y, x - .98 * r, y - .91 * r, tip, y - r * 1.52, tip, y - r * 1.84,
                       .27 * r, Blue, .81 * a);
                m.Bend(tip, y - r * 1.84, tip, y - r * 1.51, x + r, y - r * .67, x + r, y,
                       .19 * r, Tide, .76 * a);
                m.Point(x - r * .21, y - r * .57, r * .55, Iris, .47 * a);
                m.Bend(x - r, y + .09 * r, x - .94 * r, y + 1.17 * r, x + r, y + 1.12 * r,
                       x + r, y, .28 * r, Foam, .94 * a);
            }
            m.Point(x + .16 * r, y + .35 * r, r * .61, Breaker, .91 * a);
            m.Point(x - .31 * r, y - .38 * r, Math.Max(.39, r * .39), Pearl, a);
            m.Point(x + .37 * r, y + .54 * r, Math.Max(.24, r * .25), Pearl, .96 * a);
        }

        static void Ripple(Marks m, double x, double y, double radius, double tilt, double width, double a)
        {
            if (a < .008 || radius < .2)
                return;
            double b = radius * tilt;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double h = b * sign;
                m.Bend(x - radius, y, x - .79 * radius, y - h, x + .76 * radius, y - h,
                       x + radius, y, width * 1.96, Lake, .84 * a);
                m.Bend(x - radius, y, x - .79 * radius, y - h, x + .76 * radius, y - h,
                       x + radius, y, width, sign > 0 ? Tide : Foam, a);
            }
            m.Line(x - .44 * radius, y + .67 * b, x - .09 * radius, y + .75 * b, width, Pearl, .86 * a);
        }
    }
}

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
                                "Wind drives three fine showers in the direction you scroll."),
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
                                "Small pools reflect an amber light between the icons.")
                },
                new VoiceBalance(.88, .82, .73, .81, .84, .78), 136);
        }

        internal override string FirstLine { get { return "Rain at the window"; } }
        internal override string SecondLine { get { return "the tide settling."; } }

        // A curved rim, a dark underside and an offset catchlight keep water
        // visible on paper as well as on dark terminals. Small spray is cheaper.
        static void Drop(Marks m, double x, double y, double r, double a, double lean = 0)
        {
            if (a < .01 || r < .11)
                return;
            m.Point(x, y + .3 * r, r * 1.11, Lake, a * .86);
            m.Point(x, y, r, Tide, a * .68);
            if (r > 1.3)
            {
                double neck = x + lean * r;
                m.Bend(x - r, y, x - r, y - r, neck, y - 1.46 * r, neck, y - 2.38 * r,
                       .24 * r, Blue, .91 * a);
                m.Bend(neck, y - 2.38 * r, neck, y - 1.48 * r, x + r, y - .82 * r, x + r, y,
                       .18 * r, Foam, .75 * a);
                m.Bend(x - r, y, x - .95 * r, y + 1.34 * r, x + .94 * r, y + 1.18 * r, x + r, y,
                       .19 * r, Foam, a);
                m.Point(x + .27 * r, y + .39 * r, r * .36, Foam, .72 * a);
            }
            m.Point(x - .31 * r, y - .38 * r, Math.Max(.35, r * .34), Pearl, a);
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

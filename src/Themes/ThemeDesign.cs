// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System.Drawing;

namespace WispDesktop
{
    // One stateless artist per folder. Wisp owns input, timing, geometry, consent,
    // window placement and sound playback. The same artist paints Practice, the
    // Spellbook and the desktop. Edges can be painted on parallel workers.
    internal abstract class ThemeDesign
    {
        internal abstract Theme Describe();
        internal virtual void Prepare() {}

        // Stateless designs opt in by declaring two source hues and presets.
        // Preview and Apply get independent artists, including on the edge workers.
        internal virtual ColourPalette Palette { get { return null; } }
        internal ColourRecipe Original { get { return Palette == null ? null : Palette.Original; } }
        internal ColourMap Tint { get; private set; }
        internal virtual ColourRecipe Colours { get { return Tint == null ? Original : Tint.Choice; } }

        internal virtual ThemeDesign WithColours(ColourRecipe recipe)
        {
            if (Palette == null)
                throw new System.NotSupportedException("This theme has a fixed palette.");
            var next = (ThemeDesign)MemberwiseClone();
            next.Tint = recipe.Matches(Original) ? null : new ColourMap(Original, recipe);
            return next;
        }

        internal int Hue(int rgb) { return Tint == null ? rgb : Tint.Rgb(rgb); }
        internal Color PaintColour(Color c) { return Tint == null ? c : Color.FromArgb(c.A, Color.FromArgb(Tint.Rgb(c.ToArgb()))); }

        internal virtual double InlayInterval { get { return 0; } }
        // A design with its own lift or fold can keep its geometry on Enter.
        internal virtual bool LiftInWaves { get { return true; } }
        internal virtual bool HoldLastFrame { get { return true; } }

        internal abstract void DrawChargeBand(EdgeRenderer.ChargeBand strip, Graphics target, Rectangle rect, int side,
                                    float scale, double phase, double energy, double beat, bool quiet,
                                    double release);
        internal abstract void DrawLetters(Marks m, PointF at, float w, float h, int seed, bool writing,
                                      double u, double amount, bool quiet);
        internal abstract void DrawPracticeMark(Marks m, int slot, double x, double y, double size,
                                        double turn, bool light);
        internal abstract void DrawAppSwitch(Marks m, double half, double reach, double u, double opacity, bool quiet);
        internal abstract void DrawSelection(Graphics target, Rectangle[] boxes, double age, double amount,
                                      float scale, bool reverse);
        internal abstract void DrawDragTrail(Marks m, DragSegment path);
        internal abstract void DrawCaretMovement(Marks m, double x, double y, double nx, double ny,
                                      double tail, double s, double t, double amount, bool page, bool quiet);
        // Shared timing leaves the arrival artwork up to the theme. A new
        // design inherits glints in its accent colour and can replace them.
        internal virtual int CaretShadow { get { return 0x24365E; } }
        internal virtual bool StraightCaret { get { return false; } }
        internal virtual void DrawCaretLanding(Marks m, CaretLanding pulse)
        {
            int tint = Themes.Current.BaseAccent;
            pulse.Glow(m, CaretShadow, tint, 0xF4FEFF);
            while (pulse.Next())
                pulse.Spark(m);
        }

        internal abstract void DrawTaskbar(Marks m, float length, bool left, double time, bool quiet);
        internal virtual void DrawTaskbarLine(Graphics g, float width, bool quiet) {}
        internal abstract void DrawPerformanceIcon(Marks m);

        // Either a packed frame sequence or a brush supplies quick gestures.
        // Renderers never get a window handle or the contents of an editor.
        internal abstract VectorDesign Vectors { get; }
        internal virtual Rectangle PreviewBounds(int scene) { return Rectangle.Empty; }
        internal virtual bool OrnatePanel { get { return false; } }
        internal virtual Color PreviewCaret { get { return Color.FromArgb(157, Themes.Current.Accent); } }
        internal virtual Color PreviewSelection(double fade)
        {
            return Color.FromArgb((int)(fade * 53), Themes.Current.Accent);
        }
        internal virtual string FirstLine { get { return "A moment in time"; } }
        internal virtual string SecondLine { get { return "held on the page."; } }
    }

    internal struct DragSegment
    {
        internal PointF From, To, PreviousA, PreviousB, A, B;
        internal float Scale;
        internal double Distance, Age, Heat, Phase;
        internal int Index;
        internal bool Accent, Released, Glint;
    }
}

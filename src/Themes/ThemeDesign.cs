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

        // Opt in only if the artist supplies a red–yellow heat ramp.
        // Preview creates a separate artist. The live style changes on Apply.
        internal virtual ColourRecipe Colours { get { return null; } }
        internal virtual ThemeDesign WithColours(ColourRecipe recipe)
        {
            throw new System.NotSupportedException("This theme has a fixed palette.");
        }
        internal virtual double InlayInterval { get { return 0; } }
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
            int tint = Themes.Current.Accent.ToArgb() & 0xffffff;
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

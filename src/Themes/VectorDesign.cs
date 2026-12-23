// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System.Drawing;

namespace WispDesktop
{
    // A complete procedural theme. A missing effect is a compiler error.
    internal abstract class VectorDesign : ThemeDesign
    {
        internal sealed override VectorDesign Vectors { get { return this; } }
        internal sealed override void DrawChargeBand(EdgeRenderer.ChargeBand strip, Graphics target, Rectangle area,
                                           int side, float scale, double phase, double energy, double beat,
                                           bool quiet, double release)
        {
            strip.Material(target, this, area, side, scale, phase, energy, beat, quiet, release);
        }

        internal abstract void DrawCharge(EdgeCanvas canvas);
        internal abstract void DrawGesture(Marks m, GestureKind kind, double u, double opacity, float scale);
        internal abstract void DrawPointerTrail(Marks m, double x, double y, double ox, double oy, double s, int kind,
                                    double u, double opacity);
        internal abstract void DrawSelectionLine(Marks m, Rectangle box, int index, double age, double s,
                                         bool reverse, double opacity);
        internal sealed override void DrawSelection(Graphics target, Rectangle[] boxes, double age, double amount,
                                             float scale, bool reverse)
        {
            using (var m = new Marks(target, this))
                for (int i = 0; i < boxes.Length; i++)
                {
                    Rectangle b = boxes[i];
                    if (b.Width <= 1 || b.Height <= 1)
                        continue;
                    double s = SelectionLight.AccentScale(b.Height, scale);
                    DrawSelectionLine(m, b, i, age, s, reverse, amount * (i == 0 ? 1 : .77));
                }
        }
    }
}

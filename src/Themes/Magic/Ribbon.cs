// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WispDesktop
{
    internal sealed partial class MagicDesign
    {
        static Color C(int rgb, double a)
        {
            return Color.FromArgb((int)(Math.Max(0, Math.Min(1, a)) * 255), Color.FromArgb(rgb));
        }

        static void Stroke(Graphics g, Pen pen, PointF a, PointF b, float width, int color, double alpha)
        {
            pen.Color = C(color, alpha);
            pen.Width = width;
            g.DrawLine(pen, a, b);
        }

        internal override void DrawDragTrail(Marks m, DragSegment path)
        {
            var g = m.Target;
            var pen = m.Pen;
            var bead = m.Brush;
            PointF prev = path.From, at = path.To, blue = path.PreviousA, gold = path.PreviousB;
            PointF a = path.A, b = path.B;
            float s = path.Scale;
            double age = path.Age, heat = path.Heat;
            int i = path.Index;
            float taper = s * (float)(.42 + .58 * heat);
            Stroke(g, pen, prev, at, taper * 9.1f, 0x6c31ed, .13 * heat);
            Stroke(g, pen, prev, at, taper * 4.5f, 0x893cfd, .36 * heat);
            Stroke(g, pen, prev, at, taper * 1.94f, 0xc798ff, .88 * heat);
            Stroke(g, pen, prev, at, taper * .82f, 0xfff1ff, .94 * heat);
            Stroke(g, pen, blue, a, taper * 1.09f, 0x63e4ff, .91 * heat);
            Stroke(g, pen, gold, b, taper * .89f, 0xffc472, .98 * heat);
            // Distance-locked highlights and falling sparks, no ring around the tip.
            if (path.Glint)
            {
                double phase = path.Phase;
                float px = (float)(a.X + s * (3 + 8 * age) * Math.Sin(phase)),
                      py = (float)(a.Y + s * (5 * Math.Cos(phase) + 8 * age * age));
                if (i % 8 == 1)
                    EffectBrush.Twinkle(g, px, py, taper * 2.7f, heat, true, true,
                                  (int)(26 + age * 52));
                else
                {
                    bead.Color = C(i % 2 == 1 ? 0xffd88a : 0x8af1ff, heat);
                    g.FillEllipse(bead, px - taper, py - taper, taper * 1.98f, taper * 1.98f);
                }
            }
        }
    }
}

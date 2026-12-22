// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    // Only glyph-sized geometry goes into the particle system. Seeded fragments
    // stay at the previous cells as the caret moves. There is no desktop capture.
    internal sealed class LetterEffects
    {
        internal const double Life = .365, Glint = .216;
        const int Capacity = 8;

        struct Puff
        {
            internal PointF at;
            internal float w, h;
            internal double born;
            internal int salt;
            internal bool ink;
        }

        readonly Puff[] puffs = new Puff[Capacity];
        int next;
        internal bool Active
        {
            get {
                return next != 0;
            }
        }

        internal void Clear()
        {
            next = 0;
            Array.Clear(puffs, 0, puffs.Length);
        }

        internal static Rectangle Cell(Point caret, int h, int w, float scale)
        {
            int height = Math.Max(7, Math.Min((int)Math.Ceiling(55 * scale), h));
            int width = w > 2 ? w : (int)Math.Round(height * .48);
            width = Math.Max(3, Math.Min(height, width));
            return new Rectangle(caret.X, caret.Y - height / 2, width, height);
        }

        internal void Break(Rectangle cell, double now, bool ink = false)
        {
            if (cell.Width < 1 || cell.Height < 1)
                return;
            PointF at = new PointF(cell.Left + cell.Width * .48f, cell.Top + cell.Height * .54f);
            if (next > 0)
            {
                Puff last = puffs[(next - 1) % Capacity];
                // Don't let a selection, pane jump or line wrap allocate a huge layer.
                if (Math.Abs(at.X - last.at.X) > 181 || Math.Abs(at.Y - last.at.Y) > 96)
                    Clear();
            }
            puffs[next % Capacity] = new Puff { at = at,    w = cell.Width,        h = cell.Height,
                                                born = now, salt = next * 29 + 43, ink = ink };
            next++;
        }

        internal Rectangle Area(double now)
        {
            Rectangle box = Rectangle.Empty;
            for (int i = 0; i < puffs.Length; i++)
            {
                Puff p = puffs[i];
                if (p.h <= 0 || now - p.born >= (p.ink ? Glint : Life) || now < p.born)
                    continue;
                var rect =
                    p.ink
                        ? Rectangle.Ceiling(new RectangleF(p.at.X - p.h * 1.47f - 3, p.at.Y - p.h * 1.45f - 3,
                                                           p.h * 2.94f + 6, p.h * 2.76f + 6))
                        : Rectangle.Ceiling(new RectangleF(p.at.X - 2.25f * p.h - 3, p.at.Y - 3.32f * p.h - 3,
                                                           5.1f * p.h + 6, 4.99f * p.h + 6));
                box = box.IsEmpty ? rect : Rectangle.Union(box, rect);
            }
            if (box.IsEmpty)
                Clear();
            return box;
        }

        internal void Paint(Graphics g, double now, bool quiet)
        {
            if (!Active)
                return;
            using (var marks = new Marks(g))
            {
                for (int ageIndex = Capacity - 1; ageIndex >= 0; ageIndex--)
                {
                    Puff p = puffs[(next + Capacity - 1 - ageIndex) % Capacity];
                    double t = (now - p.born) / (p.ink ? Glint : Life);
                    if (p.h <= 0 || t >= 1 || t < 0)
                        continue;
                    double brightness = (quiet ? .54 : 1) * (ageIndex == 0 ? 1 : .79);
                    marks.Letter(p.at, p.w, p.h, p.salt, p.ink, t, brightness, quiet);
                }
            }
        }
    }
}

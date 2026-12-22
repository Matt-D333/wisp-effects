// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class Marks
    {
        // All themes share the head position, life and reach. Only the
        // material changes. Nothing here knows which key caused movement.
        internal void Follow(PointF from, PointF to, double t, double amount, float s, bool page, bool quiet,
                             double settle)
        {
            double dx = to.X - from.X, dy = to.Y - from.Y;
            double distance = Math.Max(.001, Math.Sqrt(dx * dx + dy * dy));
            double headX = from.X + dx * t, headY = from.Y + dy * t;
            double tail = Math.Min(distance * t, s * (quiet ? 5 : page ? 104 : 56));
            tail *= 1 - .92 * settle;
            double nx = dx / distance, ny = dy / distance;
            if (!quiet && !page && tail > .4)
            {
                // A second tapered strand stays legible on white paper.
                double back = tail * .82;
                double bow = Design.StraightCaret ? 0 : Math.Min(back * .25, 3.2 * s) * (1 - settle);
                double x1 = headX - .29 * nx * back + ny * bow, y1 = headY - .29 * ny * back - nx * bow;
                double x2 = headX - .65 * nx * back - ny * bow, y2 = headY - .65 * ny * back + nx * bow;
                double tx = headX - nx * back, ty = headY - ny * back;
                Bend(headX, headY, x1, y1, x2, y2, tx, ty, 2 * s, Design.CaretShadow, .42 * amount);
                Bend(headX, headY, x1, y1, x2, y2, tx, ty, .65 * s, 0xFFF7DE, .67 * amount);
                Light(headX, headY, 9.7 * s, Design.CaretShadow, amount * .48);
            }
            Design.DrawCaretMovement(this, headX, headY, nx, ny, tail, s, t, amount, page, quiet);
        }

        internal void Landing(PointF from, PointF to, double age, float scale, bool jump, bool vivid)
        {
            double phase = EdgeCanvas.Unit((age - .33) / .67);
            if (phase <= 0 || phase >= 1)
                return;
            var pulse = new CaretLanding(phase, to, to.X < from.X ? -1 : 1, scale, jump, vivid);
            Design.DrawCaretLanding(this, pulse);
            Point(to.X, to.Y, 1.45 * pulse.Scale, 0xFFFFFF, pulse.Amount);
        }
    }

    // One short fan around the baseline. A held key steers the existing head.
    internal struct CaretLanding
    {
        internal readonly double X, Y, Phase, Open, Scale, Amount;
        internal double Px, Py, Dx, Dy, Angle, Fade;
        internal int Index;
        readonly int rays, sign;
        int tint, shade, flash;

        internal CaretLanding(double phase, PointF at, int direction, float scale, bool jump, bool vivid)
            : this()
        {
            X = at.X;
            Y = at.Y;
            Phase = phase;
            Open = 1 - (1 - phase) * (1 - phase);
            Scale = scale * (jump ? 1 : .81) * (vivid ? 1 : .89);
            Amount = Marks.Smooth(phase / .23) * (1 - Marks.Smooth((phase - .23) / .77)) * (vivid ? 1 : .84);
            sign = direction;
            rays = jump ? 7 : 4;
            Index = -1;
        }

        internal void Glow(Marks m, int shadow, int colour, int highlight)
        {
            tint = colour;
            shade = shadow;
            flash = highlight;
            m.Light(X, Y, (8 + 4 * Open) * Scale, tint, Amount * .86);
            double width = (2.1 + 4.9 * Open) * Scale;
            m.Line(X - width, Y + Scale * .51, X + width, Y + Scale * .51, 2.1 * Scale, shade, .72 * Amount);
            m.Line(X - width, Y, X + width, Y, .94 * Scale, flash, Amount);
        }

        internal bool Next()
        {
            if (++Index >= rays)
                return false;
            Fade = Amount * (1 - .47 * Phase);
            Angle = Index * 2.40 + .54;
            double reach = Scale * (2 + Open * (6 + 3 * Marks.Rand(Index + 72)));
            Dx = sign * Math.Cos(Angle);
            Dy = Math.Sin(Angle) * .74;
            Px = X + Dx * reach;
            Py = Y + Dy * reach;
            return true;
        }

        internal void Spark(Marks m, double length = 0)
        {
            double reach = length > 0 ? length : (Index % 3 == 0 ? 2.3 : .8);
            double len = reach * (1 - Phase) * Scale;
            m.Line(Px, Py, Px - len * Dx, Py - len * Dy, 1.4 * Scale, shade, Fade * .8);
            m.Line(Px, Py, Px - len * Dx, Py - len * Dy, .84 * Scale, tint, Fade);
            m.Point(Px, Py, .68 * Scale, flash, Fade);
        }
    }

    // A tapering line behind a moving tip. A theme can set the bend at each
    // sample or ignore this helper and draw an entirely different shape.
    internal struct StrokePath
    {
        readonly double x, y, nx, ny, tail, count;
        internal double FromX, FromY, X, Y, U;
        internal int Index;

        internal StrokePath(double x, double y, double nx, double ny, double tail, bool page)
            : this()
        {
            this.x = X = x;
            this.y = Y = y;
            this.nx = nx;
            this.ny = ny;
            this.tail = tail;
            count = page ? 20 : 10;
        }

        internal bool Next()
        {
            U = ++Index / count;
            return Index <= count && tail > .3;
        }

        internal void Bend(double distance)
        {
            FromX = X;
            FromY = Y;
            X = x - nx * tail * U - ny * distance;
            Y = y - ny * tail * U + nx * distance;
        }
    }
}

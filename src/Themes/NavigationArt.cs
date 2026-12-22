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
        internal void Follow(PointF from, PointF to, double t, double amount, float s, bool page, bool quiet)
        {
            double dx = to.X - from.X, dy = to.Y - from.Y;
            double distance = Math.Max(.001, Math.Sqrt(dx * dx + dy * dy));
            double headX = from.X + dx * t, headY = from.Y + dy * t;
            double tail = Math.Min(distance * t, s * (quiet ? 5 : page ? 104 : 32));
            double nx = dx / distance, ny = dy / distance;
            Design.DrawCaretMovement(this, headX, headY, nx, ny, tail, s, t, amount, page, quiet);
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

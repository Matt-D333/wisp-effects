// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    internal sealed class TerminalNavigation
    {
        readonly CaretLocator locator;
        CaretLocator.Reading origin;
        NavigationStep direction;
        double due, deadline;
        bool retry, queued, outstanding;

        internal bool Pending
        {
            get {
                return queued || outstanding;
            }
        }

        internal TerminalNavigation(CaretLocator locator)
        {
            this.locator = locator;
        }

        internal static bool Supports(string app)
        {
            return string.Equals(app, "WindowsTerminal", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(app, "WindowsTerminalPreview", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool Horizontal(NavigationStep step)
        {
            return !step.Extend && (step.Key == 37 || step.Key == 39);
        }

        internal void Cancel(bool keepOrigin = false)
        {
            locator.Cancel();
            direction = new NavigationStep();
            queued = outstanding = false;
            if (!keepOrigin)
                origin = null;
        }

        internal void Expire(double now)
        {
            if (origin != null && (now < origin.when || now - origin.when > 1.5))
                origin = null;
        }

        internal static bool Edited(InputFrame input)
        {
            return !input.enter && !input.primary && !input.navigation && input.wheel == 0 &&
                   (input.commands & ~Chords.Erase) == 0 &&
                   (input.pulses > 0 || input.ink || input.deleting || input.commands == Chords.Erase);
        }

        internal bool Update(IntPtr front, IntPtr child, Rectangle window, NavigationStep step,
                             double stepTime, bool edited, double now, float scale, NavigationMotion stroke)
        {
            Expire(now);
            if (edited || Horizontal(step))
            {
                // A short gap after editing seeds the next move without polling an idle prompt.
                if (edited || !direction.Same(step))
                    Cancel(!edited);
                direction = step;
                due = edited ? now + .065 : now;
                deadline = (edited ? due : stepTime) + .155;
                retry = !edited;
                queued = true;
            }
            if (!Pending)
                return true;
            if (now > deadline)
            {
                Cancel();
                stroke.Clear();
                return true;
            }

            if (outstanding && !locator.Pending)
            {
                outstanding = false;
                var sample = locator.Take(front, now);
                if (sample == null || sample.blocked || sample.child != child || sample.cell.Width <= 0 ||
                    sample.cell.Height <= 0 || sample.panel.IsEmpty || !window.Contains(sample.cell) ||
                    !SelectionGlow.Matches(null, sample.identity))
                {
                    Cancel();
                    stroke.Clear();
                    return sample == null || !sample.blocked;
                }
                var old = origin;
                origin = sample;
                if (!Horizontal(direction) || old == null || old.owner != front || old.child != child ||
                    !SelectionGlow.Matches(old.identity, sample.identity) || old.panel != sample.panel ||
                    old.cell.Y != sample.cell.Y || old.cell.Height != sample.cell.Height ||
                    !window.Contains(old.cell))
                {
                    stroke.Clear();
                    return true;
                }
                int dx = sample.cell.X - old.cell.X;
                int span = Math.Max(old.cell.Width, sample.cell.Width);
                if (dx == 0 && retry && !queued)
                {
                    // A terminal can repaint one frame after handling the arrow.
                    retry = false;
                    due = now + .03;
                    queued = true;
                }
                else if (dx != 0 && (dx < 0) == direction.Reverse &&
                         (direction.Control || Math.Abs(dx) <= 4 * span))
                    stroke.Travel(NavigationMotion.Tip(old.cell), NavigationMotion.Tip(sample.cell),
                                  direction, now, scale);
                else
                    stroke.Clear();
            }
            if (queued && !outstanding && now >= due && !locator.Pending &&
                locator.Request(front, now, false, child))
            {
                queued = false;
                outstanding = true;
            }
            return true;
        }
    }
}

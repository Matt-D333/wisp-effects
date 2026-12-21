// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Threading;

namespace WispDesktop
{
    internal sealed class TerminalNavigationChecks
    {
        static readonly NavigationStep left = new NavigationStep(37, false, false);
        static readonly NavigationStep right = new NavigationStep(39, false, false);
        readonly Rectangle window = new Rectangle(0, 0, 940, 590);
        readonly NavigationMotion stroke = new NavigationMotion();
        readonly TerminalNavigation terminal;
        readonly CaretLocator locator;
        Rectangle cell = new Rectangle(420, 360, 14, 28);
        int[] identity = { 3, 12 };
        Rectangle pane = new Rectangle(5, 50, 920, 500);
        bool blocked;
        int reads;
        double now;

        TerminalNavigationChecks()
        {
            locator = new CaretLocator(r => {
                if (r.owner != (IntPtr)27 || r.child != (IntPtr)44 || r.ink || r.highlight)
                    throw new InvalidOperationException("Unexpected terminal request");
                r.cell = cell;
                r.identity = identity;
                r.panel = pane;
                r.blocked = blocked;
                reads++;
            });
            terminal = new TerminalNavigation(locator);
        }

        static void Expect(bool pass, string detail)
        {
            NavigationChecks.Require(pass, "terminal / " + detail);
        }

        void Tick(double t, NavigationStep step = default(NavigationStep), bool edit = false)
        {
            now = t;
            bool ok = terminal.Update((IntPtr)27, (IntPtr)44, window, step, t, edit, now, 1, stroke);
            Expect(ok == (!blocked || step.Valid) && (!blocked || !stroke.Active(t)), "private field");
            Expect(SpinWait.SpinUntil(() => !locator.Pending, 2000), "locator deadline");
        }

        void Seed()
        {
            Tick(1, edit: true);
            Tick(1.05, edit: true);
            Tick(1.1);
            Expect(reads == 0, "queried during typing");
            Tick(1.12);
            Tick(1.14);
            Expect(reads == 1 && !terminal.Pending && !stroke.Active(now), "seed");
        }

        void Move(int dx, NavigationStep step)
        {
            if (!cell.IsEmpty)
                cell.X += dx;
            Tick(now + .04, step);
            Tick(now + .02);
        }

        static void Reject(string label, Action<TerminalNavigationChecks> change)
        {
            var prompt = new TerminalNavigationChecks();
            prompt.Seed();
            change(prompt);
            prompt.Move(14, right);
            Expect(!prompt.stroke.Active(prompt.now), label);
        }

        internal static void Run()
        {
            Expect(TerminalNavigation.Supports("WINDOWSTERMINAL") &&
                       TerminalNavigation.Supports("WindowsTerminalPreview") &&
                       !TerminalNavigation.Supports("conhost") && !TerminalNavigation.Supports("Code") &&
                       !TerminalNavigation.Supports("WindowsTerminalHelper"), "app scope");
            for (int k = 33; k <= 40; k++)
                for (int mask = 0; mask < 4; mask++)
                    Expect(TerminalNavigation.Horizontal(new NavigationStep(k, (mask & 1) != 0, mask >= 2)) ==
                               ((k == 37 || k == 39) && mask < 2), "unexpected chord");
            var erase = new InputFrame { deleting = true, commands = Chords.Erase };
            Expect(TerminalNavigation.Edited(new InputFrame { pulses = 1 }) &&
                       TerminalNavigation.Edited(erase) &&
                       !TerminalNavigation.Edited(new InputFrame { activity = true }) &&
                       !TerminalNavigation.Edited(new InputFrame { enter = true, ink = true }), "editing");

            var p = new TerminalNavigationChecks();
            p.Seed();
            p.Move(-14, left);
            Expect(p.stroke.Active(p.now), "first left");
            p.Move(14, right);
            Expect(p.stroke.Active(p.now), "right");
            p.Move(-140, new NavigationStep(37, true, false));
            Expect(p.stroke.Active(p.now + .17), "Ctrl+Left");
            p.Move(140, new NavigationStep(39, true, false));
            Expect(p.stroke.Active(p.now + .17), "Ctrl+Right");
            for (int i = 0; i < 20; i++)
            {
                p.Move(-14, left);
                Expect(p.stroke.Active(p.now), "held left");
            }
            int count = p.reads;
            p.Tick(4);
            Expect(!p.stroke.Active(4) && p.reads == count, "idle");

            p = new TerminalNavigationChecks();
            p.Move(0, left);
            Expect(!p.stroke.Active(p.now), "first move guessed");
            p.Move(0, right);
            Expect(!p.stroke.Active(p.now), "stationary");
            p.cell.X += 14;
            p.Tick(p.now + .04);
            p.Tick(p.now + .02);
            Expect(p.stroke.Active(p.now) && p.reads == 3, "delayed repaint");
            p.Tick(1, right);
            p.Tick(1.16);
            Expect(!p.stroke.Active(1.16) && !p.terminal.Pending, "late reply");
            p.Tick(2, left);
            p.terminal.Cancel();
            p.Tick(2.03);
            p.Move(14, right);
            Expect(!p.stroke.Active(p.now), "cancelled pane");

            Reject("line wrap", q => q.cell.Y += 28);
            Reject("changed pane", q => q.identity = new[] { 3, 13 });
            Reject("unknown pane", q => q.identity = null);
            Reject("missing bounds", q => q.pane = Rectangle.Empty);
            Reject("resized pane", q => q.pane.Width -= 12);
            Reject("outside", q => q.cell.X = 980);
            Reject("no caret", q => q.cell = Rectangle.Empty);
            Reject("opposite direction", q => q.cell.X -= 28);
            Reject("unexpected jump", q => q.cell.X += 210);
            Reject("stale", q => q.Tick(3));
            Reject("protected", q => q.blocked = true);
            Console.WriteLine("Windows Terminal arrows, word jumps, repeats, pane changes, stale and " +
                              "private samples passed");
        }
    }
}

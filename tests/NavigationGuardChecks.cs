// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Drawing;

namespace WispDesktop
{
    internal sealed partial class TrayApp
    {
        static void CheckTravel(bool ok, string what)
        {
            NavigationChecks.Require(ok, "desktop / " + what);
        }

        internal static void VerifyNavigation()
        {
            var held = new HashSet<int>();
            var rhythm = new Rhythm(on => on, k => (short)(held.Contains(k) ? -32768 : 0));
            var buttons = new Buttons(false, on => true, on => true);
            FieldGuard.Request pending = null;
            var guard = new FieldGuard(q => pending = q);
            using (var app = new TrayApp(null, rhythm, buttons, guard))
            {
                var top = (IntPtr)71;
                var child = (IntPtr)81;
                CheckTravel(app.caretMovement.Checked && !rhythm.follow && !rhythm.Listening,
                            "default must wait for an approved app");
                app.chargeWhileTyping.Checked = app.newLetters.Checked = false;
                CheckTravel(app.Destination(top, 0, false, false) && rhythm.Listening && rhythm.follow,
                            "sole listener");
                var f = new InputFrame();
                app.Approve(top, child, false, .01, ref f);
                guard.Finish(pending, FieldGuard.Verdict.Safe);
                CheckTravel(app.Approve(top, child, false, .03, ref f), "opening gate");
                held.Add(40);
                rhythm.Activity();
                f = new InputFrame { activity = rhythm.TakeActivity(), step = rhythm.TakeStep() };
                app.Approve(top, child, false, .07, ref f);
                CheckTravel(!f.Any, "unapproved key");
                guard.Finish(pending, FieldGuard.Verdict.Safe);
                app.Approve(top, child, false, .09, ref f);
                CheckTravel(f.step.Key == 40 && app.caretTracker.Approved(f, .09).Key == 40, "approved key lost");
                app.selection.Allowed = true;
                rhythm.Activity();
                var tab = new InputFrame { activity = true, navigation = true, step = rhythm.TakeStep() };
                var sameInlay = app.inlay.SeedLayout();
                CheckTravel(!app.Approve(top, child, false, .10, ref tab) && !tab.Any && sameInlay() &&
                                !app.caretTracker.Approved(f, .10).Valid,
                            "Tab should retain the inlay and cancel the previous step");
                rhythm.Activity();
                CheckTravel(!rhythm.TakeStep().Valid, "held across same-window Tab");
                app.selection.Extend(top, child, new Rectangle(40, 60, 9, 18), false, .1);
                var scroll = new InputFrame { wheel = 120 };
                app.Approve(top, child, false, .11, ref scroll);
                CheckTravel(!app.selection.Active && !app.caretTracker.Approved(f, .11).Valid, "scroll");
                app.selection.Extend(top, child, new Rectangle(40, 60, 9, 18), false, .1);
                var hidden = new InputFrame { step = new NavigationStep(39, false, false) };
                CheckTravel(!app.Approve(top, child, true, .2, ref hidden) && !hidden.Any &&
                                !app.selection.Active && !app.caretTracker.Active && !app.options.Started && !sameInlay(),
                            "protected control");
                app.PauseFor(0, DateTime.UtcNow);
                rhythm.Activity();
                CheckTravel(rhythm.RemovalPending && !rhythm.Listening && !rhythm.TakeStep().Valid &&
                                !rhythm.TakeActivity(),
                            "input while paused after refused removal");
                app.caretMovement.Checked = false;
                app.RestoreDefaults();
                CheckTravel(app.caretMovement.Checked && app.pause.Checked && !rhythm.follow && !rhythm.Listening,
                            "reset should restore movement while respecting pause");
            }

            foreach (int k in new[] { 33, 34, 35, 36, 37, 38, 39, 40 })
                for (int mask = 0; mask < 4; mask++)
                    foreach (bool modifierFirst in new[] { false, true })
                    {
                        held.Clear();
                        using (var keys =
                                   new Rhythm(on => true, code => (short)(held.Contains(code) ? -32768 : 0)))
                        {
                            keys.glints = keys.follow = keys.armed = true;
                            keys.Listen(true);
                            bool ctrl = (mask & 1) != 0, shift = (mask & 2) != 0;
                            if (ctrl)
                            {
                                held.Add(17);
                                keys.Activity();
                            }
                            if (shift)
                            {
                                held.Add(16);
                                keys.Activity();
                            }
                            held.Add(k);
                            for (int j = 0; j < 60; j++)
                                keys.Activity();
                            if (!modifierFirst)
                            {
                                held.Remove(k);
                                keys.Activity();
                            }
                            if (shift)
                            {
                                held.Remove(16);
                                keys.Activity();
                            }
                            if (ctrl)
                            {
                                held.Remove(17);
                                keys.Activity();
                            }
                            if (modifierFirst)
                            {
                                held.Remove(k);
                                keys.Activity();
                            }
                            var step = keys.TakeStep();
                            CheckTravel(
                                step.Valid == (k > 34 || mask == 0) &&
                                    (!step.Valid ||
                                     (step.Key == k && step.Extend == shift && step.Control == ctrl)) &&
                                    !keys.TakeStep().Valid,
                                "direction " + k + "/" + mask + " modifier released first=" + modifierFirst);
                            CheckTravel(keys.Take() == 0 && keys.TakeAfterEnter() == 0 && !keys.Released() &&
                                            !keys.TakeInk(),
                                        "charge");
                            held.Add(k);
                            keys.Transfer();
                            keys.Activity();
                            CheckTravel(!keys.TakeStep().Valid, "held across focus");
                            held.Clear();
                            keys.Activity();
                            held.Add(18);
                            held.Add(k);
                            keys.Activity();
                            CheckTravel(!keys.TakeStep().Valid, "Alt shortcut");
                        }
                    }
            var locator = new CaretLocator();
            var stale = new CaretLocator.Reading();
            CheckTravel(locator.Current(stale), "initial ticket");
            locator.Cancel();
            CheckTravel(!locator.Current(stale), "cancelled geometry ticket");
            CheckMovement();
            Console.WriteLine("Navigation approval, pause, supersession, stale control, editor policy and " +
                              "64 chord/repeat cases passed");
        }

        static void CheckMovement()
        {
            var screen = new Rectangle(0, 0, 900, 560);
            var a = new Rectangle(50, 20, 10, 20);
            var b = new Rectangle(90, 20, 10, 20);
            var step = new NavigationStep(39, true, false);
            CheckTravel(DesktopNavigation.Editor("Notepad") && !DesktopNavigation.Editor("WindowsTerminal") &&
                            !DesktopNavigation.Editor("firefox") &&
                            DesktopNavigation.Readable("WindowsTerminal") &&
                            !DesktopNavigation.Readable("unknown"),
                        "process policy");
            using (var r = new DesktopNavigation())
            {
                CheckTravel(!r.Measure(step, a, screen, 1, 1) && !r.Measure(step, a, screen, 1.03, 1) &&
                                r.Measure(step, b, screen, 1.04, 1),
                            "must move");
                CheckTravel(!r.Measure(step, a, screen, 3.0, 1), "stale position");
                screen.Width++;
                CheckTravel(!r.Measure(step, b, screen, 3.04, 1) && !r.Active, "resized");
                var input = new InputFrame { step = step };
                r.Stamp(ref input, 1);
                CheckTravel(!r.Approved(input, 1.16).Valid, "late response");
                var next = input;
                r.Stamp(ref next, 1.04);
                CheckTravel(r.Approved(input, 1.05).Valid && r.Approved(next, 1.05).Valid,
                            "held repeat starved");
                next.step = new NavigationStep(37, false, false);
                r.Stamp(ref next, 1.06);
                CheckTravel(!r.Approved(input, 1.08).Valid && r.Approved(next, 1.08).Valid, "out of order");
                r.Clear();
                CheckTravel(!r.Approved(next, 1.09).Valid, "survived focus change");
            }

            using (var glow = new SelectionGlow())
            {
                var top = (IntPtr)7;
                var child = (IntPtr)3;
                var result = new CaretLocator.Reading { owner = top, child = child,
                                                        identity = new[] { 32, 1 }, rows = new[] { a } };
                glow.Allowed = true;
                glow.Extend(top, child, a, false, 1);
                CheckTravel(glow.Accept(result, false, 1.02) && glow.Anchored, "keyboard highlight");
                glow.Extend(top, child, b, false, 1.03);
                result.rows = new[] { b };
                CheckTravel(glow.Accept(result, false, 1.05) && glow.Anchored, "extend");
                result.rows = new[] { a };
                CheckTravel(!glow.Accept(result, false, 1.17) && !glow.Active, "moved unexpectedly");
                glow.Extend(top, child, a, false, 2);
                glow.Accept(result, false, 2.01);
                glow.AwaitExtension(2.02);
                glow.ValidateKeyboard(top, child, b, screen, 1, false, 2.04);
                CheckTravel(glow.Keyboard && !glow.Anchored,
                            "pending geometry must hide without losing the editor");
                glow.Extend(top, child, b, false, 2.05);
                result.identity = new[] { 32, 2 };
                CheckTravel(!glow.Accept(result, false, 2.14) && !glow.Active,
                            "same handle different control");
                glow.Extend(top, child, a, false, 3);
                glow.Accept(result, false, 3.01);
                glow.ValidateKeyboard(top, child, a, screen, 1, false, 3.38);
                CheckTravel(!glow.Active, "provider timeout");
                glow.Extend(top, child, a, false, 4);
                glow.Accept(result, false, 4.01);
                result.rows = null;
                CheckTravel(!glow.Accept(result, false, 4.1) && !glow.Active, "deselection");
                glow.Extend(top, child, a, false, 5);
                result.blocked = true;
                CheckTravel(!glow.Accept(result, false, 5.03) && glow.Blocked && !glow.Active,
                            "private reply");
            }
        }
    }
}

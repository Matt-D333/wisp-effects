// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class TrayApp
    {
        static int DestinationCases(string path)
        {
            FieldGuard.Request sent = null;
            var guard = new FieldGuard(q => sent = q);
            bool alt = false, enter = false;
            var key = new Rhythm(on => true,
                                 k => (short)(((k == 18 || k == 9) && alt || k == 13 && enter) ? -32768 : 0));
            var mouse = new Buttons(false, on => true, on => true);
            using (var app = new TrayApp(path, key, mouse, guard))
            {
                IntPtr a = (IntPtr)1, b = (IntPtr)2, child = (IntPtr)5;
                var empty = new InputFrame();
                app.letters.Checked = false;
                app.book.Effects[6].Checked = false;
                app.options.sound.Checked = true;
                app.options.shortcuts.Checked = app.options.pointer.Checked = true;
                if (!app.Destination(a, .01, false, false))
                    return 630;
                key.Activity();
                var frame = new InputFrame { ink = key.TakeInk(), pulses = key.Take() };
                if (!frame.ink || frame.pulses != 1 || app.Approve(a, child, false, .02, ref frame) ||
                    sent == null || frame.Any)
                    return 631;
                app.PlayCue(a, .021, frame, Accent.Click);
                if (app.options.Started)
                    return 632;
                guard.Finish(sent, FieldGuard.Verdict.Password);
                if (app.Approve(a, child, false, .04, ref frame) || frame.Any || !app.protectedField)
                    return 633;
                frame = new InputFrame { deleting = true, commands = Chords.Erase };
                app.PlayCue(a, .05, frame, Accent.Copy);
                if (app.Approve(a, child, false, .4, ref frame) || frame.Any || app.options.Started)
                    return 634;
                guard.Finish(sent, FieldGuard.Verdict.Password);
                if (app.Approve(a, child, false, .42, ref frame) || app.options.Started || app.book.Busy)
                    return 635;

                // An eligible window, with a pending shortcut that must die on departure.
                if (app.Approve(a, child, false, .72, ref empty))
                    return 636;
                guard.Finish(sent, FieldGuard.Verdict.Safe);
                if (!app.Approve(a, child, false, .74, ref empty))
                    return 637;
                for (int i = 0; i <= 300; i++)
                    app.aurora.Simulate(1 + i / 60.0, i % 6 == 0 ? 1 : 0);
                double power = app.aurora.Stored;
                frame = new InputFrame { commands = Chords.Paste, enter = true, ink = true };
                if (!app.Approve(a, child, false, 6, ref frame) || frame.Any)
                    return 638;
                var old = sent;
                alt = true;
                enter = true;
                if (app.Destination(IntPtr.Zero, 6.02, false, false) ||
                    app.Destination((IntPtr)6, 6.04, true, true) || !app.Destination(b, 6.06, false, false) ||
                    key.Released() || app.aurora.Stored < power * .95 || app.book.Busy ||
                    app.aurora.Strike != 0)
                    return 639;
                alt = enter = false;
                guard.Finish(old, FieldGuard.Verdict.Safe);
                if (app.Approve(b, child, false, 6.07, ref empty) || sent == old || empty.Any)
                    return 640;
                guard.Finish(sent, FieldGuard.Verdict.Safe);
                if (!app.Approve(b, child, false, 6.09, ref empty) || empty.commands != Chords.Switch ||
                    empty.enter || empty.ink || empty.pulses != 0 || app.aurora.Stored < power * .95)
                    return 641;
                empty = new InputFrame();
                if (!app.Approve(b, child, false, 6.10, ref empty) || empty.Any)
                    return 642;
                app.aurora.Simulate(6.12, 0, true);
                if (!app.aurora.Busy || app.aurora.Stored != 0)
                    return 643;
                if (!app.Destination(a, 6.15, false, false) || app.aurora.Busy)
                    return 644;

                // Native password and excluded/game policy are hard boundaries.
                app.aurora.Simulate(7, 4);
                frame = new InputFrame { ink = true, pulses = 1 };
                if (app.Approve(a, child, true, 7.01, ref frame) || app.aurora.Busy || app.options.Started ||
                    frame.Any)
                    return 645;
                app.aurora.Simulate(8, 4);
                if (app.Destination(b, 8.01, true, false) || key.Listening || mouse.Registered ||
                    app.aurora.Busy || app.approvedWindow != IntPtr.Zero)
                    return 646;
                if (!app.Destination(a, 8.02, false, false) || !key.Listening || app.aurora.Stored != 0)
                    return 647;

                app.aurora.Simulate(9, 3);
                if (app.Approve(a, child, false, 9.01, ref empty))
                    return 648;
                app.PauseFor(0, DateTime.UtcNow);
                guard.Finish(sent, FieldGuard.Verdict.Safe);
                if (app.Destination(a, 9.02, false, false) || app.Approve(a, child, false, 9.02, ref empty) ||
                    app.aurora.Busy || app.options.Started)
                    return 649;
                enter = true;
                app.pause.PerformClick();
                if (key.Released())
                    return 650;
                Console.WriteLine("Tray guard: glints/dust off, held Enter, stale application, approved " +
                                  "Alt+Tab, pause and hard stops passed.");
            }
            return 0;
        }

        internal static int VerifyPrivacy(string folder)
        {
            // Never register real devices. Failure is persistent until the test allows it.
            int polls = 0, drops = 0;
            bool removal = false;
            Func<bool, bool> install = delegate(bool on)
            {
                if (!on)
                    drops++;
                return on || removal;
            };
            Func<int, short> noKeys = delegate
            {
                polls++;
                return 0;
            };
            var key = new Rhythm(install, noKeys);
            var mouse = new Buttons(false, install, install);
            string path = Path.Combine(folder, "safety-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                using (var app = new TrayApp(path, key, mouse))
                {
                    app.quiet = false;
                    app.Listen();
                    if (!key.Listening || !mouse.Registered || !mouse.PadRegistered)
                        return 600;
                    key.Pulse();
                    mouse.Accumulate(1);
                    app.PauseFor(0, DateTime.UtcNow);
                    if (!app.PendingRemoval || key.Listening || mouse.Registered || mouse.PadRegistered ||
                        key.Take() != 0 || mouse.Sample(false) != 0 || drops != 3 ||
                        !app.tray.Text.Contains("Retrying"))
                        return 601;
                    int frozen = polls;
                    for (int i = 0; i < 50; i++)
                    {
                        key.Activity();
                        key.Pulse();
                        mouse.Accumulate(1);
                        // Invalid pointers must be rejected before decoding while paused.
                        mouse.Accept(IntPtr.Zero, 48, i);
                        if (key.Released() || key.TakeInk() || key.TakeActivity() || key.Take() != 0 ||
                            mouse.Sample(true) != 0 || mouse.TakeScroll() != 0)
                            return 602;
                    }
                    if (polls != frozen || app.options.Started)
                        return 603;
                    app.RetryListeners(4);
                    app.RetryListeners(4.1);
                    if (drops != 6 || !app.PendingRemoval)
                        return 604;
                    removal = true;
                    app.RetryListeners(5.1);
                    if (drops != 9 || app.PendingRemoval || !app.pause.Checked)
                        return 605;
                    app.pause.PerformClick();
                    if (!key.Listening || !mouse.Registered || !mouse.PadRegistered || key.Take() != 0 ||
                        mouse.Sample(false) != 0)
                        return 606;
                    app.options.sound.Checked = true;
                    app.PauseFor(0, DateTime.UtcNow);
                }
                var now = DateTime.UtcNow;
                using (var paused = new TrayApp(path))
                {
                    if (!paused.pause.Checked || !paused.options.sound.Checked || paused.options.Started ||
                        paused.rhythm.Listening || paused.buttons.Registered)
                        return 607;
                    paused.PauseFor(15, now);
                }
                using (var timed = new TrayApp(path))
                {
                    if (timed.pauseUntil != now.AddMinutes(15) || !timed.pause.Checked)
                        return 608;
                    timed.Expire(now.AddMinutes(16));
                }
                using (var resumed = new TrayApp(path)) if (resumed.pause.Checked ||
                                                            resumed.options.Started) return 609;
                int code = DestinationCases(path);
                if (code != 0)
                    return code;
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            Console.WriteLine(
                "Keyboard, mouse and touchpad failed removal, retry and pause persistence passed.");
            return 0;
        }
    }

    internal static partial class Checks
    {
        static void CheckFocusBoundary(FieldGuard.Verdict prior, bool native, bool click, bool tab,
                                       bool changeChild)
        {
            FieldGuard.Request request = null;
            var guard = new FieldGuard(q => request = q);
            var top = (IntPtr)6;
            var child = (IntPtr)27;
            var data = new InputFrame();
            guard.Check(top, child, native, .01, false, ref data);
            if (!native)
            {
                guard.Finish(request, prior);
                guard.Check(top, child, false, .025, false, ref data);
            }
            if (changeChild)
                child = (IntPtr)28;
            request = null;
            data = new InputFrame { pulses = 2, activity = true, ink = true, commands = Chords.Erase,
                                    enter = true, afterEnter = 1, deleting = true, primary = click,
                                    navigation = tab, wheel = 120 };
            double t = click || tab || changeChild ? .075 : .32;
            guard.Check(top, child, false, t, false, ref data);
            if (request == null || data.Any)
                throw new InvalidOperationException("Focus change did not isolate pending activity");
            guard.Finish(request, FieldGuard.Verdict.Safe);
            var result = guard.Check(top, child, false, t + .015, false, ref data);
            if (result != FieldGuard.Status.Open || data.Keys || data.primary != click || data.wheel != 120)
                throw new InvalidOperationException("Mixed focus batch from " + (native ? "native" : prior.ToString()));
            data = new InputFrame { activity = true, pulses = 2 };
            guard.Check(top, child, false, t + .03, false, ref data);
            guard.Finish(request, FieldGuard.Verdict.Safe);
            guard.Check(top, child, false, t + .045, false, ref data);
            if (data.pulses != 2)
                throw new InvalidOperationException("Fresh typing after focus change was lost");
        }

        static int GuardCases()
        {
            foreach (var prior in new[] { FieldGuard.Verdict.Password, FieldGuard.Verdict.Unknown,
                                          FieldGuard.Verdict.PointerOnly, FieldGuard.Verdict.Safe })
            {
                CheckFocusBoundary(prior, false, true, false, false);
                CheckFocusBoundary(prior, false, false, true, false);
                CheckFocusBoundary(prior, false, false, false, true);
            }
            CheckFocusBoundary(FieldGuard.Verdict.Password, true, false, false, true);
            CheckFocusBoundary(FieldGuard.Verdict.Password, false, false, false, false);
            var top = (IntPtr)6;
            var child = (IntPtr)27;
            // These are the real aggregates after disabling Typing glints
            // or Letter dust. UIA protection must not depend on either effect.
            foreach (var candidate in new[] { new InputFrame { pulses = 2, ink = true },
                                              new InputFrame { pulses = 2 },
                                              new InputFrame { commands = Chords.Erase, deleting = true },
                                              new InputFrame { enter = true, afterEnter = 2 },
                                              new InputFrame { primary = true },
                                              new InputFrame { wheel = -120 } })
            {
                FieldGuard.Request request = null;
                var guard = new FieldGuard(delegate(FieldGuard.Request q) { request = q; });
                var f = candidate;
                if (guard.Check(top, child, false, .10, false, ref f) != FieldGuard.Status.Waiting ||
                    request == null || f.Any)
                    return 610;
                guard.Finish(request, FieldGuard.Verdict.Password);
                if (guard.Check(top, child, false, .12, true, ref f) != FieldGuard.Status.Protected || f.Any)
                    return 611;
                f = candidate;
                if (guard.Check(top, child, true, .14, false, ref f) != FieldGuard.Status.Protected || f.Any)
                    return 612;
                f = candidate;
                guard.Check(top, child, false, .16, false, ref f);
                var old = request;
                guard.Clear();
                if (guard.Check((IntPtr)8, child, false, .18, false, ref f) != FieldGuard.Status.Waiting ||
                    request != old || f.Any)
                    return 613;
                guard.Finish(old, FieldGuard.Verdict.Safe);
                if (guard.Check((IntPtr)8, child, false, .20, false, ref f) != FieldGuard.Status.Waiting ||
                    request == old || f.Any)
                    return 614;
                guard.Finish(request, FieldGuard.Verdict.Safe);
                if (guard.Check((IntPtr)8, child, false, .22, false, ref f) != FieldGuard.Status.Open ||
                    f.Any)
                    return 615;
                f = candidate;
                guard.Check((IntPtr)8, child, false, .24, true, ref f);
                if (f.Any || !guard.Checking)
                    return 616;
                guard.Finish(request, FieldGuard.Verdict.Safe);
                if (guard.Check((IntPtr)8, child, false, .26, false, ref f) != FieldGuard.Status.Open ||
                    !f.Any || f.enter != candidate.enter || f.commands != candidate.commands ||
                    f.ink != candidate.ink || f.pulses != candidate.pulses ||
                    f.afterEnter != candidate.afterEnter)
                    return 617;
                f = candidate;
                guard.Check(top, child, false, .28, true, ref f);
                guard.Finish(request, FieldGuard.Verdict.Unknown);
                if (guard.Check(top, child, false, .30, true, ref f) != FieldGuard.Status.Protected || f.Any)
                    return 618;
            }
            Console.WriteLine(
                "Protected, pending, unavailable and stale focus cases passed with glints and dust off.");
            return 0;
        }
    }
}

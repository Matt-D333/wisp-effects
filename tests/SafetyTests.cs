// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class TrayApp
    {
        // Never call Start or connect a real device. Deliver a previously
        // valid response after a theme change, for every possible pair.
        internal static void VerifyThemeChanges()
        {
            foreach (var from in Themes.All)
                foreach (var to in Themes.All)
                {
                    if (from == to)
                        continue;
                    Themes.Use(from.Id);
                    FieldGuard.Request sent = null;
                    var guard = new FieldGuard(request => sent = request);
                    var key = new Rhythm(on => true, k => 0);
                    var buttons = new Buttons(false, on => true, on => true);
                    using (var app = new TrayApp(null, key, buttons, guard))
                    {
                        string step = from.Name + " to " + to.Name + " / ";
                        var top = (IntPtr)8;
                        var child = (IntPtr)9;
                        var input =
                            new InputFrame { ink = true, pulses = 1, enter = true, commands = Chords.Save };
                        if (!app.Destination(top, .01, false, false) ||
                            app.Approve(top, child, false, .02, ref input) || sent == null)
                            throw new InvalidOperationException(step + "missing guarded batch");
                        app.chargeDisplay.Simulate(.03, 15);
                        key.Pulse();
                        buttons.Accumulate(1);
                        var stale = sent;
                        app.options.SetTheme(to.Id);
                        if (Themes.Current != to || app.approvedWindow != IntPtr.Zero || app.chargeDisplay.Busy ||
                            app.options.Started || app.field.Active || app.interactions.Busy || key.Take() != 0 ||
                            buttons.Sample(false) != 0)
                            throw new InvalidOperationException(step + "retained state");
                        guard.Finish(stale, FieldGuard.Verdict.Safe);
                        if (!app.Destination(top, .04, false, false) ||
                            app.Approve(top, child, false, .05, ref input) || input.Any || sent == stale)
                            throw new InvalidOperationException(step + "delivered stale input");
                        guard.Finish(sent, FieldGuard.Verdict.Unknown);
                        if (app.Approve(top, child, false, .06, ref input) || input.Any ||
                            !app.protectedField || app.chargeDisplay.Busy || app.options.Started)
                            throw new InvalidOperationException(step + "unknown field became active");
                        app.PauseFor(0, DateTime.UtcNow);
                        app.options.SetTheme(from.Id);
                        if (!app.pause.Checked || key.Listening || buttons.Registered || app.options.Started)
                            throw new InvalidOperationException(step + "resumed during switch");
                    }
                }
            Console.WriteLine("All {0} theme switches rejected pending activity and respected pause",
                              Themes.All.Length * (Themes.All.Length - 1));
        }

        internal static void VerifyHeldShortcuts()
        {
            var top = (IntPtr)8;
            var child = (IntPtr)9;
            foreach (string boundary in new[] { "pause", "excluded window", "password", "pointer only",
                                                "window switch" })
            {
                bool held = false;
                int polls = 0;
                var keys = new Rhythm(on => true, code => {
                    polls++;
                    return (short)(held && (code == 17 || code == 83 || code == 8) ? -32768 : 0);
                });
                var buttons = new Buttons(false, on => true, on => true);
                FieldGuard.Request sent = null;
                var guard = new FieldGuard(q => sent = q);
                using (var app = new TrayApp(null, keys, buttons, guard))
                {
                    double t = 0;
                    var verdict = FieldGuard.Verdict.Safe;
                    Func<bool, InputFrame> tick = password => {
                        var frame = new InputFrame();
                        if (sent != null)
                        {
                            guard.Finish(sent, verdict);
                            sent = null;
                        }
                        t += .02;
                        if (app.Destination(top, t, false, false))
                        {
                            app.interactions.Collect(ref frame);
                            app.Approve(top, child, password, t, ref frame);
                        }
                        return frame;
                    };
                    tick(false);
                    tick(false);
                    if (boundary == "pause")
                    {
                        app.pause.Checked = true;
                        int start = polls;
                        held = true;
                        tick(false);
                        if (polls != start)
                            throw new InvalidOperationException("Paused shortcut poll");
                        app.pause.Checked = false;
                    }
                    else if (boundary == "pointer only")
                    {
                        held = true;
                        tick(false);
                        verdict = FieldGuard.Verdict.PointerOnly;
                        tick(false);
                        tick(false);
                        held = false;
                        tick(false);
                        held = true;
                        tick(false);
                        verdict = FieldGuard.Verdict.Safe;
                    }
                    else if (boundary == "password")
                    {
                        held = true;
                        tick(true);
                    }
                    else
                    {
                        app.Destination((IntPtr)10, t + .01, boundary == "excluded window", false);
                        held = true;
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        var frame = tick(false);
                        if (frame.commands != 0 || frame.deleting)
                            throw new InvalidOperationException(boundary + " replayed a held shortcut");
                    }
                    held = false;
                    tick(false);
                    held = true;
                    tick(false);
                    var fresh = tick(false);
                    if (fresh.commands != (Chords.Save | Chords.Erase) || !fresh.deleting ||
                        tick(false).commands != 0)
                        throw new InvalidOperationException(boundary + " lost or repeated a fresh shortcut");
                }
            }
        }

        internal static void VerifyMaskedKeys()
        {
            int[] codes = { 67, 86, 90, 83, 8, 46 };
            int[] actions = { Chords.Copy, Chords.Paste, Chords.Undo, Chords.Save, Chords.Erase, Chords.Erase };
            for (int i = 0; i < actions.Length; i++)
                foreach (int modifier in new[] { 0, 16, 18, 91, 92 })
                {
                    int action = actions[i], key = codes[i];
                    if (modifier == 16 && action == Chords.Erase)
                        continue;
                    bool held = true, hidden = false;
                    var chords = new Chords(code => {
                        if (hidden && code == key)
                            throw new InvalidOperationException("Masked key was still sampled");
                        bool down = code == 17 || (held && code == key) || (hidden && code == modifier);
                        return (short)(down ? -32768 : 0);
                    });
                    int enabled = action | Chords.Switch;
                    chords.Clear();
                    chords.Poll(enabled);
                    hidden = true;
                    chords.Poll(modifier == 0 ? Chords.Switch : enabled);
                    hidden = false;
                    chords.Poll(enabled);
                    if (chords.Take() != 0 || chords.Deleting)
                        throw new InvalidOperationException("Masked key reactivated after a boundary");
                    held = false;
                    chords.Poll(enabled);
                    held = true;
                    chords.Poll(enabled);
                    if (chords.Take() != action || chords.Deleting != (action == Chords.Erase))
                        throw new InvalidOperationException("New press stayed suppressed after release");
                }
        }

        internal static void VerifyWindowReuse()
        {
            IntPtr handle = (IntPtr)40;
            foreach (bool early in new[] { false, true })
            {
                FieldGuard.Request request = null;
                var guard = new FieldGuard(q => request = q);
                var keys = new Rhythm(on => true, code => 0);
                var mouse = new Buttons(false, on => true, on => true);
                using (var app = new TrayApp(null, keys, mouse, guard))
                {
                    app.focusRules.ResolveOwner(45, "one.exe", "Edit");
                    app.Destination(handle, .01, false, false);
                    var frame = new InputFrame { commands = Chords.Save };
                    if (app.Approve(handle, handle, false, .05, ref frame) || request == null)
                        throw new InvalidOperationException("Shortcut should be pending");
                    var prior = request;
                    if (early)
                        guard.Finish(prior, FieldGuard.Verdict.Safe);
                    app.focusRules.ResolveOwner(88, "two.exe", "Edit");
                    if (!app.Destination(handle, .07, false, false) ||
                        app.Approve(handle, handle, false, .07, ref frame) || frame.Any)
                        throw new InvalidOperationException("Reused window inherited an old approval");
                    if (!early)
                        guard.Finish(prior, FieldGuard.Verdict.Safe);
                    if (app.Approve(handle, handle, false, .09, ref frame) || frame.Any || request == prior)
                        throw new InvalidOperationException("Owner change did not check the new field");
                    guard.Finish(request, FieldGuard.Verdict.Password);
                    if (app.Approve(handle, handle, false, .11, ref frame) || frame.Any || !app.protectedField)
                        throw new InvalidOperationException("Old shortcut reached a protected field");
                }
            }
        }

        internal static void VerifyPointerFocus()
        {
            var top = (IntPtr)8;
            foreach (bool click in new[] { false, true })
            foreach (bool tab in new[] { false, true })
            {
                int polls = 0;
                var keys = new Rhythm(on => true, code => {
                    if (code != 9)
                        throw new InvalidOperationException("Unexpected key while keyboard effects are off");
                    polls++;
                    return (short)(tab ? -32768 : 0);
                });
                var buttons = new Buttons(false, on => true, on => true);
                FieldGuard.Request sent = null;
                var guard = new FieldGuard(q => sent = q);
                using (var app = new TrayApp(null, keys, buttons, guard))
                {
                    app.newLetters.Checked = app.chargeWhileTyping.Checked = app.caretMovement.Checked = false;
                    var effects = app.interactions.Effects;
                    foreach (int i in new[] { 0, 1, 2, 3, 6 })
                        effects[i].Checked = false;
                    app.Destination(top, .01, false, false);
                    var frame = new InputFrame { primary = click, wheel = click ? 0 : 120 };
                    app.interactions.Collect(ref frame);
                    if (app.Approve(top, top, false, .05, ref frame) || sent == null || polls != 0)
                        throw new InvalidOperationException("Unexpected polling before a pointer check");
                    var before = sent;
                    guard.Finish(before, FieldGuard.Verdict.Safe);
                    app.interactions.Collect(ref frame);
                    bool accepted = app.Approve(top, top, false, .07, ref frame);
                    if (accepted == tab || frame.Any == tab || (sent == before) == tab)
                        throw new InvalidOperationException("Pointer approval did not follow focus");
                    if (tab)
                        guard.Finish(sent, FieldGuard.Verdict.Password);
                    frame = new InputFrame();
                    app.interactions.Collect(ref frame);
                    app.Approve(top, top, false, .09, ref frame);
                    if (frame.Any || keys.Listening || polls != 1)
                        throw new InvalidOperationException("Unexpected replay or idle key polling");
                }
            }
        }

        internal static void VerifyDelayedShortcuts()
        {
            var top = (IntPtr)8;
            var child = (IntPtr)9;
            foreach (bool redirect in new[] { false, true })
            {
                bool tab = false;
                var keys = new Rhythm(on => true, code => (short)(tab && code == 9 ? -32768 : 0));
                var buttons = new Buttons(false, on => true, on => true);
                FieldGuard.Request sent = null;
                var guard = new FieldGuard(q => sent = q);
                using (var app = new TrayApp(null, keys, buttons, guard))
                {
                    app.newLetters.Checked = app.chargeWhileTyping.Checked = app.caretMovement.Checked = false;
                    if (!app.Destination(top, .01, false, false) || keys.Listening)
                        throw new InvalidOperationException("Expected shortcuts without typing rhythm");
                    var frame = new InputFrame { commands = Chords.Copy | Chords.Save | Chords.Erase,
                                                 deleting = true };
                    if (app.Approve(top, child, false, .05, ref frame) || sent == null)
                        throw new InvalidOperationException("Missing initial shortcut check");
                    var before = sent;
                    guard.Finish(before, FieldGuard.Verdict.Safe);
                    if (redirect)
                        tab = true;
                    else
                    {
                        app.interactions.Effects[2].Checked = false;
                        app.interactions.Effects[6].Checked = false;
                    }
                    app.interactions.Collect(ref frame);
                    bool accepted = app.Approve(top, child, false, .07, ref frame);
                    if (keys.Listening)
                        throw new InvalidOperationException("Shortcut check attached a listener");
                    if (!redirect)
                    {
                        if (!accepted || frame.commands != Chords.Copy || frame.deleting)
                            throw new InvalidOperationException("Delayed shortcut ignored its switch");
                        continue;
                    }
                    if (accepted || frame.Any || sent == before)
                        throw new InvalidOperationException("Tab kept approval from the old field");
                    tab = false;
                    guard.Finish(sent, FieldGuard.Verdict.Password);
                    app.interactions.Collect(ref frame);
                    if (app.Approve(top, child, false, .09, ref frame) || frame.Any)
                        throw new InvalidOperationException("Shortcut reached a protected field");
                }
            }
        }

        static int DestinationCases(string path)
        {
            FieldGuard.Request sent = null;
            var guard = new FieldGuard(q => sent = q);
            bool alt = false, enter = false, tab = false, shift = false;
            var key = new Rhythm(on => true,
                                 k => (short)((k == 18 && alt || k == 9 && (tab || alt) ||
                                               k == 16 && shift || k == 13 && enter) ? -32768 : 0));
            var mouse = new Buttons(false, on => true, on => true);
            using (var app = new TrayApp(path, key, mouse, guard))
            {
                IntPtr a = (IntPtr)1, b = (IntPtr)2, child = (IntPtr)5;
                var empty = new InputFrame();
                app.newLetters.Checked = false;
                app.interactions.Effects[6].Checked = false;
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
                if (app.Approve(a, child, false, .42, ref frame) || app.options.Started || app.interactions.Busy)
                    return 635;

                // An eligible window, with a pending shortcut that must die on departure.
                if (app.Approve(a, child, false, .72, ref empty))
                    return 636;
                guard.Finish(sent, FieldGuard.Verdict.Safe);
                if (!app.Approve(a, child, false, .74, ref empty))
                    return 637;
                var layout = app.inlay.SeedLayout();
                for (int i = 0; i < 8; i++)
                {
                    double time = .76 + i * .025;
                    tab = true;
                    shift = i % 2 != 0;
                    key.Activity();
                    frame = new InputFrame { navigation = key.TakeNavigation(), activity = key.TakeActivity(),
                                             pulses = key.Take(), ink = key.TakeInk() };
                    if (!frame.navigation || app.Approve(a, child, false, time, ref frame) ||
                        frame.Any || !layout())
                        throw new InvalidOperationException("Tab disturbed the inlay or released input");
                    guard.Finish(sent, FieldGuard.Verdict.Safe);
                    if (!app.Approve(a, child, false, time + .015, ref frame) || frame.Any || !layout())
                        throw new InvalidOperationException("Tab completion changed the taskbar layout");
                    tab = shift = false;
                    key.Activity();
                    key.Discard();
                }
                Console.WriteLine("Repeated Tab and Shift+Tab kept the taskbar layout through focus checks.");
                for (int i = 0; i <= 300; i++)
                    app.chargeDisplay.Simulate(1 + i / 60.0, i % 6 == 0 ? 1 : 0);
                double power = app.chargeDisplay.Stored;
                frame = new InputFrame { commands = Chords.Paste, enter = true, ink = true };
                if (!app.Approve(a, child, false, 6, ref frame) || frame.Any)
                    return 638;
                var old = sent;
                var switchingLayout = app.inlay.SeedLayout(7);
                alt = true;
                enter = true;
                if (app.Destination(IntPtr.Zero, 6.02, false, false) ||
                    app.Destination((IntPtr)6, 6.04, true, true) || !app.Destination(b, 6.06, false, false) ||
                    key.Released() || app.chargeDisplay.Stored < power * .95 || app.interactions.Busy ||
                    app.chargeDisplay.Strike != 0)
                    return 639;
                if (!switchingLayout() || app.privacy.Authorised || app.options.Started || app.field.Active)
                    throw new InvalidOperationException("Alt+Tab lost the inlay or kept reactive effects");
                alt = enter = false;
                guard.Finish(old, FieldGuard.Verdict.Safe);
                if (app.Approve(b, child, false, 6.07, ref empty) || sent == old || empty.Any)
                    return 640;
                guard.Finish(sent, FieldGuard.Verdict.Safe);
                if (!switchingLayout())
                    throw new InvalidOperationException("Fresh focus check discarded existing inlay");
                if (!app.Approve(b, child, false, 6.09, ref empty) || empty.commands != Chords.Switch ||
                    empty.enter || empty.ink || empty.pulses != 0 || app.chargeDisplay.Stored < power * .95)
                    return 641;
                empty = new InputFrame();
                if (!app.Approve(b, child, false, 6.10, ref empty) || empty.Any)
                    return 642;
                app.chargeDisplay.Simulate(6.12, 0, true);
                if (!app.chargeDisplay.Busy || app.chargeDisplay.Stored != 0)
                    return 643;
                var keptLayout = app.inlay.SeedLayout();
                if (!app.Destination(a, 6.15, false, false) || app.chargeDisplay.Busy || !keptLayout())
                    return 644;

                // A click can race either foreground check in Tick.
                app.LeaveWindow(6.16, false);
                if (!keptLayout() || app.privacy.Authorised || !app.Destination(a, 6.18, false, false))
                    throw new InvalidOperationException("Focus race lost the inlay or retained input approval");

                // Native password and excluded/game policy are hard boundaries.
                app.chargeDisplay.Simulate(7, 4);
                frame = new InputFrame { ink = true, pulses = 1 };
                if (app.Approve(a, child, true, 7.01, ref frame) || app.chargeDisplay.Busy || app.options.Started ||
                    frame.Any)
                    return 645;
                if (keptLayout())
                    throw new InvalidOperationException("Native password left the taskbar artwork visible");
                keptLayout = app.inlay.SeedLayout();
                app.chargeDisplay.Simulate(8, 4);
                if (app.Destination(b, 8.01, true, false) || key.Listening || mouse.Registered ||
                    app.chargeDisplay.Busy || app.approvedWindow != IntPtr.Zero || keptLayout())
                    return 646;
                if (!app.Destination(a, 8.02, false, false) || !key.Listening || app.chargeDisplay.Stored != 0)
                    return 647;

                app.chargeDisplay.Simulate(9, 3);
                if (app.Approve(a, child, false, 9.01, ref empty))
                    return 648;
                keptLayout = app.inlay.SeedLayout();
                app.PauseFor(0, DateTime.UtcNow);
                if (keptLayout())
                    throw new InvalidOperationException("Pause left the taskbar artwork visible");
                guard.Finish(sent, FieldGuard.Verdict.Safe);
                if (app.Destination(a, 9.02, false, false) || app.Approve(a, child, false, 9.02, ref empty) ||
                    app.chargeDisplay.Busy || app.options.Started)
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
            data = new InputFrame { pulses = 2,
                                    activity = true,
                                    ink = true,
                                    commands = Chords.Erase,
                                    enter = true,
                                    afterEnter = 1,
                                    deleting = true,
                                    primary = click,
                                    step = new NavigationStep(40, true, true),
                                    navigation = tab,
                                    wheel = 120 };
            double t = click || tab || changeChild ? .075 : .32;
            guard.Check(top, child, false, t, false, ref data);
            if (request == null || data.Any)
                throw new InvalidOperationException("Focus change did not isolate pending activity");
            guard.Finish(request, FieldGuard.Verdict.Safe);
            var result = guard.Check(top, child, false, t + .015, false, ref data);
            if (result != FieldGuard.Status.Open || data.Keys || data.primary != click || data.wheel != 120)
                throw new InvalidOperationException("Mixed focus batch from " +
                                                    (native ? "native" : prior.ToString()));
            data = new InputFrame { activity = true, pulses = 2 };
            guard.Check(top, child, false, t + .03, false, ref data);
            guard.Finish(request, FieldGuard.Verdict.Safe);
            guard.Check(top, child, false, t + .045, false, ref data);
            if (data.pulses != 2)
                throw new InvalidOperationException("Fresh typing after focus change was lost");
        }

        internal static void VerifyDelayedClick()
        {
            foreach (var verdict in new[] { FieldGuard.Verdict.Safe, FieldGuard.Verdict.PointerOnly,
                                            FieldGuard.Verdict.Password })
            {
                FieldGuard.Request sent = null;
                var guard = new FieldGuard(q => sent = q);
                var origin = new Point(110, 155);
                var input = new InputFrame { primary = true, press = origin };
                guard.Check((IntPtr)8, (IntPtr)9, false, .01, false, ref input);
                guard.Finish(sent, verdict);
                guard.Check((IntPtr)8, (IntPtr)9, false, .13, false, ref input);
                bool expect = verdict != FieldGuard.Verdict.Password;
                if (input.primary != expect || input.press.HasValue != expect ||
                    input.ClickNearby(origin, 1) != expect || input.ClickNearby(new Point(132, 155), 2) != expect ||
                    input.ClickNearby(new Point(610, 300), 1))
                    throw new InvalidOperationException("Misplaced click after a slow " + verdict + " check");
            }
        }

        static int GuardCases()
        {
            VerifyDelayedClick();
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
                                              new InputFrame { step = new NavigationStep(34, false, false) },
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
                    f.afterEnter != candidate.afterEnter || f.step.Key != candidate.step.Key)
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

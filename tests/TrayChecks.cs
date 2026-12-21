// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class TrayApp
    {
        sealed class SilentPanel : SpellbookPanel
        {
            internal SilentPanel(TrayApp app)
                : base(app.options, app.Effects, app.book.Effects, app.pause, app.focusRules, delegate {},
                       app.RestoreDefaults)
            {
            }

            protected override bool ShowWithoutActivation
            {
                get {
                    return true;
                }
            }
        }

        static int Controls(string folder, string file)
        {
            if (Welcome.Accept(file, DialogResult.Cancel, 2, true) || File.Exists(file))
                return 574;
            if (!Welcome.Accept(file, DialogResult.OK, 1, false))
                return 575;
            using (var app = new TrayApp(file))
            {
                var o = app.options;
                if (o.Mode != 1 || o.Volume != 35 || o.Enabled || o.Mask != MagicMix.Default || o.Started ||
                    !o.motion.Checked || o.battery.Checked)
                    return 576;
                o.Listen((IntPtr)8, 1, true, true, false, .8, .75);
                if (o.Started)
                    return 577;
                o.choices[2].PerformClick();
                o.sound.PerformClick();
                o.dust.PerformClick();
                o.hum.PerformClick();
                o.battery.PerformClick();
                o.motion.PerformClick();
                o.SetVolume(73);
                if (!o.Enabled || !o.Strong || o.Mask != (MagicMix.Keys | MagicMix.Cast | MagicMix.Mist))
                    return 578;
                o.Listen((IntPtr)8, 1.5, true, true, true, 1, 1);
                o.Listen((IntPtr)8, 1.6, true, true, false, 1, 1);
                if (o.Started)
                    return 579;
                o.pointer.PerformClick();
                o.shortcuts.PerformClick();
                o.mixes[2].PerformClick();
                if (o.Mask !=
                    (MagicMix.Keys | MagicMix.Cast | MagicMix.Halo | MagicMix.Pointer | MagicMix.Shortcuts))
                    return 595;
                app.focusRules.Change("practice-editor", 1);
                app.thread.PerformClick();
            }
            using (var app = new TrayApp(file))
            {
                var o = app.options;
                if (o.Mode != 2 || o.Volume != 73 || !o.Enabled || !o.battery.Checked || o.motion.Checked ||
                    o.Mask != (MagicMix.Keys | MagicMix.Cast | MagicMix.Halo | MagicMix.Pointer |
                               MagicMix.Shortcuts) ||
                    app.focusRules.Rule("practice-editor") != 1)
                    return 580;
                var now = DateTime.UtcNow;
                foreach (int minutes in new[] { 15, 60 })
                {
                    app.PauseFor(minutes, now);
                    app.Expire(now.AddSeconds(minutes * 60 - 1));
                    if (!app.pause.Checked || app.rhythm.Listening || o.Started)
                        return 581;
                    app.Expire(now.AddMinutes(minutes));
                    if (app.pause.Checked || app.pauseUntil != DateTime.MinValue)
                        return 582;
                }
                app.PauseFor(0, now);
                app.Expire(now.AddDays(4));
                if (!app.pause.Checked)
                    return 583;
                app.RestoreDefaults();
                if (o.Mode != 1 || o.Enabled || o.Mask != MagicMix.Default || !app.pause.Checked ||
                    o.Volume != 35 || !app.thread.Checked || app.focusRules.Rule("practice-editor") != 0)
                    return 584;
                app.pause.PerformClick();
                using (var panel = new SilentPanel(app))
                {
                    panel.StartPosition = FormStartPosition.Manual;
                    panel.ShowInTaskbar = false;
                    panel.Location = new Point(-16000, -16000);
                    panel.Show();
                    panel.PerformLayout();
                    if (panel.stage.Play || panel.stage.Paused || o.Started)
                        return 585;
                    for (int i = 0; i < 4; i++)
                    {
                        panel.Page(i);
                        panel.UpdateView();
                        panel.stage.MoveLight(true, false, false);
                        panel.stage.MoveLight(true, false, false);
                        using (var picture = new Bitmap(panel.Width, panel.Height))
                        {
                            panel.DrawToBitmap(picture, new Rectangle(Point.Empty, picture.Size));
                            picture.Save(Path.Combine(folder, "Settings-" + i + ".png"), ImageFormat.Png);
                        }
                    }
                    panel.Page(1);
                    panel.mixes[2].PerformClick();
                    if (o.Mix != 2 || o.Enabled || o.Started ||
                        panel.stage.Mask != (MagicMix.All | MagicMix.Halo))
                        return 596;
                    panel.mixes[1].PerformClick();
                    if (o.Mix != 1 || o.Started || panel.stage.Mask != MagicMix.All)
                        return 597;
                    panel.mixes[0].PerformClick();
                    if (o.Mix != 0 || panel.stage.Mask != MagicMix.Default || o.Started)
                        return 598;
                    o.sound.Checked = true;
                    panel.UpdateView();
                    foreach (var item in panel.mixes)
                    {
                        item.PerformClick();
                        if (panel.stage.AudioStarted || panel.stage.Level != 0 || o.Started)
                            return 599;
                    }
                    o.sound.Checked = false;
                    panel.UpdateView();
                    panel.stage.MoveLight(false, false, true);
                    panel.Hush();
                    panel.Page(4);
                    if (panel.spellsList.Items.Count != 13 || panel.stage.Visible || panel.preview.Running)
                        return 629;
                    for (int n = 0; n < 13; n++)
                    {
                        panel.spellsList.SelectedIndex = n;
                        if (panel.preview.Running)
                            return 657;
                        panel.PerformLayout();
                        using (var shot = new Bitmap(panel.Width, panel.Height))
                        {
                            panel.DrawToBitmap(shot, new Rectangle(Point.Empty, shot.Size));
                            shot.Save(Path.Combine(folder, "Spells-" + n + ".png"), ImageFormat.Png);
                        }
                    }
                    panel.preview.Replay();
                    if (!panel.preview.Running || app.rhythm.Listening || app.buttons.Registered)
                        return 655;
                    panel.Page(0);
                    if (panel.preview.Running || !panel.stage.Visible)
                        return 656;
                    panel.Close();
                }
            }
            using (var app = new TrayApp(file))
            {
                if (app.options.sound.Checked || app.options.Mode != 1 || app.options.Volume != 35 ||
                    app.focusRules.Rule("practice-editor") != 0 || app.options.Started)
                    return 586;
            }
            Console.WriteLine(
                "Onboarding, presets, protected input, sound defaults, timed pause and reset passed");
            return 0;
        }

        // Exercise the same menu commands and settings as the app, without displaying a
        // duplicate tray icon, launching a browser or writing to a user's preferences.
        internal static int VerifySession(string folder, bool desktop)
        {
            string file = Path.Combine(folder, "session-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                int verified = Controls(folder, file);
                if (verified != 0)
                    return verified;
                Welcome.Write(file, new[] { "Subtle mode=1", "Unused option=1" });
                using (var first = new TrayApp(file))
                {
                    if (first.tray.Visible || first.timer.Enabled || first.buttons.Registered ||
                        first.rhythm.Listening || !first.light.Checked || first.pinned.Checked)
                        return 521;
                    first.pinned.PerformClick();
                    first.atTop.PerformClick();
                    first.thread.PerformClick();
                    if (first.shimmer.Enabled)
                        return 560;
                    first.thread.PerformClick();
                    if (!first.shimmer.Enabled)
                        return 561;
                    first.shimmer.PerformClick();
                    first.rings.PerformClick();
                    first.letters.PerformClick();
                    first.typing.PerformClick();
                    first.prefs.SetFullMode(1);
                    first.prefs.SetAppRule("Sample-Editor", 1);
                    if (!first.pinned.Checked || first.starfall.Enabled || first.shuffle.Enabled ||
                        first.rhythm.Listening || first.buttons.Registered)
                        return 522;
                }
                string contents = File.ReadAllText(file);
                if (contents.Contains("Unused option") || contents.Contains("Show HUD") ||
                    contents.Contains(folder))
                    return 523;
                using (var next = new TrayApp(file))
                {
                    if (next.shimmer.Checked || !next.light.Checked || !next.atTop.Checked ||
                        next.rings.Checked || next.typing.Checked || next.letters.Checked ||
                        next.pinned.Checked || next.prefs.AppRule("SAMPLE-editor") != 1 ||
                        next.prefs.FullMode() != 1)
                        return 524;
                    next.prefs.SetAppRule("sample-editor", 0);
                    if (File.ReadAllText(file).Contains("sample-editor"))
                        return 525;
                    next.typing.PerformClick();
                    next.letters.PerformClick();
                    if (!next.starfall.Enabled || next.rhythm.Listening || next.buttons.Registered)
                        return 526;
                    if (!desktop)
                        return 0;
                    next.quiet = false;
                    next.Listen();
                    for (int j = 0; j < 3; j++)
                    {
                        if (!next.buttons.Registered || !next.rhythm.Listening || !next.rhythm.armed ||
                            !next.rhythm.glints)
                            return 527;
                        next.buttons.Accumulate(1);
                        next.rhythm.Pulse();
                        next.pause.PerformClick();
                        if (next.buttons.Registered || next.buttons.PadRegistered || next.rhythm.Listening ||
                            next.rhythm.Take() != 0 || next.buttons.Sample(false) != 0 || next.vitals.Shown ||
                            next.rhythm.armed || next.rhythm.glints)
                            return 528;
                        next.pause.PerformClick();
                    }
                    next.quiet = true;
                    next.Listen();
                    if (next.buttons.Registered || next.rhythm.Listening)
                        return 529;
                }
                Console.WriteLine("Tray settings, hidden HUD, app exceptions and pause/resume passed");
                return 0;
            }
            finally
            {
                if (File.Exists(file))
                    File.Delete(file);
            }
        }
    }
}

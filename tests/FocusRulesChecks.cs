// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class FocusRules
    {
        internal static void VerifyOwnerLoss()
        {
            using (var parent = new ContextMenuStrip())
            {
                var prefs = new Preferences(null, null);
                var rules = new FocusRules(parent, prefs, delegate { });
                prefs.SetAppRule("editor", 1);
                prefs.SetAppRule("browser", 2);
                foreach (string owner in new[] { "editor", "browser", "cs2", "other" })
                {
                    for (int i = 0; i < 2; i++)
                    {
                        rules.ResolveOwner(10, owner + ".exe", "Window");
                        bool denied = owner == "editor" || owner == "cs2";
                        if (Quiet(rules.name, rules.game, false, false, 0, rules.app) != denied ||
                            rules.Target != owner)
                            throw new InvalidOperationException("Incorrect app policy for " + owner);
                        rules.ResolveOwner(10, "", "Window");
                        if (rules.Switching || rules.app != 0 || rules.Target.Length != 0 ||
                            !Quiet(rules.name, rules.game, false, false, 0, rules.app) ||
                            !Quiet(rules.name, rules.game, true, false, 2, rules.app))
                            throw new InvalidOperationException("Unresolved owner after " + owner);
                    }
                }
            }
        }

        internal static int Verify()
        {
            using (var parent = new ContextMenuStrip())
            using (var sample = new Form())
            {
                var prefs = new Preferences(null, null);
                sample.FormBorderStyle = FormBorderStyle.None;
                sample.ShowInTaskbar = false;
                sample.StartPosition = FormStartPosition.Manual;
                var handle = sample.Handle;
                var desktop = Screen.PrimaryScreen.Bounds;
                var mon = Native.MonitorFromPoint(new Point(desktop.Left + 2, desktop.Top + 2), 2);
                sample.Bounds = desktop;
                if (sample.Visible || !Native.Fullscreen(handle, mon))
                    return 321;
                sample.Bounds = Rectangle.Inflate(desktop, -24, -24);
                if (Native.Fullscreen(handle, mon) || Native.Fullscreen(IntPtr.Zero, mon))
                    return 322;
                int changes = 0;
                var rules = new FocusRules(parent, prefs, delegate { changes++; });
                if (rules.Check(handle, 0))
                    return 323;
                sample.Bounds = desktop;
                if (!rules.Check(handle, .3))
                    return 324;
                sample.Bounds = Rectangle.Inflate(desktop, -24, -24);
                if (rules.Check(handle, .6))
                    return 325;
                for (int i = 0; i < 3; i++)
                {
                    rules.choices[i].PerformClick();
                    if (prefs.FullMode() != i)
                        return 326;
                    for (int j = 0; j < 3; j++)
                        if (rules.choices[j].Checked != (j == i))
                            return 327;
                }
                if (changes != 3)
                    return 328;
                foreach (string s in new[] { "WindowsTerminal", "firefox", "CHROME", "Notepad", "msedge",
                                             "obsidian", "code", "wezterm-gui" })
                {
                    if (Quiet(s, false, true, false, 0, 0) || !Quiet(s, false, true, false, 1, 0) ||
                        !Quiet(s, false, true, true, 2, 0))
                        return 329;
                }
                foreach (string s in new[] { "League of Legends", "LeagueClientUx", "RPG-Win64-Shipping",
                                             "cs2", "VALORANT" })
                {
                    if (!Game(s, "", "") || !Quiet(s, true, true, false, 0, 0) ||
                        !Quiet(s, true, false, false, 0, 0) || !Quiet(s, true, true, false, 2, 0))
                        return 330;
                }
                if (!Game("test", @"D:\Steam\steamapps\common\test\game.exe", "") ||
                    !Game("test", "", "UnityWndClass"))
                    return 331;
                if (Quiet("other", false, false, false, 0, 0) || !Quiet("other", false, true, false, 0, 0) ||
                    Quiet("other", false, true, false, 2, 0))
                    return 332;
                rules.target = "Demo Game";
                rules.Prepare();
                rules.exceptions[1].PerformClick();
                if (!Quiet("Demo Game", false, false, false, 0, prefs.AppRule("DEMO GAME")))
                    return 333;
                rules.exceptions[2].PerformClick();
                if (Quiet("Demo Game", false, true, false, 0, prefs.AppRule("demo game")))
                    return 334;
                rules.exceptions[0].PerformClick();
                if (!Quiet("Demo Game", false, true, false, 0, prefs.AppRule("demo game")))
                    return 335;
                const int required = 8 | 0x20 | 0x80000 | 0x8000000;
                using (var layer = new Layer("Wisp compositor test"))
                {
                    if ((Native.GetWindowLong(layer.Handle, -20) & required) != required)
                        return 336;
                }
            }
            return 0;
        }
    }
}

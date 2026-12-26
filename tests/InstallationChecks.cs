// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static class InstallationChecks
    {
        static void Check(bool ok, string what)
        {
            if (!ok)
                throw new InvalidOperationException("Installation: " + what);
        }

        internal static void Run(string folder)
        {
            string root = Path.Combine(folder, "two editions " + Guid.NewGuid().ToString("N"));
            try
            {
                // Simulate a change of versioned installation directory with one per-user data folder.
                string first = Directory.CreateDirectory(Path.Combine(root, "v1")).FullName;
                string next = Directory.CreateDirectory(Path.Combine(root, "v2")).FullName;
                string data = Directory.CreateDirectory(Path.Combine(root, "user")).FullName;
                Func<string> forbidden = delegate { throw new InvalidOperationException("Unexpected lookup"); };
                Check(Installation.Resolve(5, first, forbidden) == null, "unknown identity fell through");
                Check(Installation.Resolve(122, first, () => null) == null, "missing storage");
                Check(Installation.Resolve(122, first, () => "user") == null, "relative storage");
                Check(Installation.Resolve(122, first, () => Path.Combine(root, "missing")) == null,
                      "unavailable storage");

                Check(Installation.Resolve(122, first + @"\", () => first) == null, "program directory as storage");
                var portable = Installation.Resolve(15700, first, forbidden);
                Check(!portable.Packaged && portable.SettingsPath == Path.Combine(first, "Wisp.preferences.txt"),
                      "portable location changed");
                Welcome.Write(portable.SettingsPath, new[] { "Enable sound=1" });
                var original = File.ReadAllText(portable.SettingsPath);

                var packaged = Installation.Resolve(122, first, () => data);
                Check(packaged.Packaged && packaged.SettingsPath == Path.Combine(data, "Wisp.preferences.txt"),
                      "MSIX location");
                Check(portable.Label == "Portable ZIP  ·  " + Application.ProductVersion &&
                      packaged.Label == "Microsoft Store  ·  " + Application.ProductVersion,
                      "edition and version depend on the wrong identity");
                Check(!Welcome.Recognised(packaged.SettingsPath) && Directory.GetFiles(data).Length == 0,
                      "inherited desktop consent or wrote preferences during discovery");
                new Preferences(null, null).Create(packaged.SettingsPath);
                var prefs = new Preferences(null, packaged.SettingsPath);
                var palettes = new SavedPalettes();
                var style = Themes.All[0];
                Check(palettes.Add(style, "First snow", style.Design.Original), "test palette");
                prefs.KeepPalettes(palettes);
                prefs.Number("Sound volume", 0);
                prefs.SetAppRule("sample-editor", 1);
                prefs.SavePause(true, DateTime.MinValue);
                prefs.Theme = Themes.All[1].Id;

                var upgraded = Installation.Resolve(122, next, () => data);
                var loaded = new Preferences(null, upgraded.SettingsPath);
                Check(upgraded.Label == packaged.Label && loaded.Loaded &&
                      loaded.Number("Sound volume", 35, 100) == 0 &&
                      loaded.Theme == Themes.All[1].Id && loaded.PauseUntil == DateTime.MaxValue &&
                      loaded.AppRule("sample-editor") == 1 && loaded.Palettes.SameAs(palettes),
                      "lost settings across versioned folders");
                Check(Directory.GetFiles(next).Length == 0 && Directory.GetFiles(data).Length == 1 &&
                      original == File.ReadAllText(portable.SettingsPath),
                      "wrong write destination");
                Console.WriteLine("Installation paths, first consent and per-user upgrade fixture passed");
            }
            finally
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, true);
            }
        }
    }
}

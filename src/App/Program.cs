// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly:AssemblyTitle("Wisp")]
[assembly:AssemblyProduct("Wisp")]
[assembly:AssemblyDescription("A portable desktop of light and motion")]
[assembly:AssemblyCopyright("Copyright © 2026 @Matt-D333")]
[assembly:AssemblyVersion("1.20.2.0")]
[assembly:AssemblyFileVersion("1.20.2.0")]
[assembly:AssemblyInformationalVersion("1.20.2")]

namespace WispDesktop
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool first;
            using (var gate = new Mutex(false, @"Local\WispDesktop.Magic.1", out first))
            {
                if (!first)
                {
                    MessageBox.Show("Wisp is already open. Look near the clock or in the hidden icons. " +
                                        "Right-click its star for settings or Quit.",
                                    "Wisp", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (!Welcome.Confirm())
                    return;
                try
                {
                    using (var app = new TrayApp(Welcome.SettingsPath))
                    {
                        app.Start();
                        Application.Run(app);
                    }
                }
                finally
                {
                    Starlight.Release();
                    Lumen.Release();
                }
            }
        }
    }
}

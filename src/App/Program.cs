// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly:AssemblyTitle("Wisp")]
[assembly:AssemblyProduct("Wisp")]
[assembly:AssemblyDescription("Reactive desktop effects for Windows")]
[assembly:AssemblyCopyright("Copyright © 2026 @Matt-D333")]
[assembly:AssemblyVersion("2.3.0.0")]
[assembly:AssemblyFileVersion("2.3.0.0")]
[assembly:AssemblyInformationalVersion("2.3.0")]

namespace WispDesktop
{
    internal static class Program
    {
        // The legacy name protects all Wisp generations in this logon session.
        // Holding a handle keeps the object alive. No wait, takeover or startup shortcut.
        internal const string DesktopName = @"Local\WispDesktop.Magic.1";

        internal static Mutex TryLease(string name)
        {
            try
            {
                bool first;
                var gate = new Mutex(false, name, out first);
                if (first)
                    return gate;
                gate.Dispose();
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (WaitHandleCannotBeOpenedException)
            {
            }
            catch (System.IO.IOException)
            {
            }
            return null;
        }

        static Mutex OpenDesktop()
        {
            if (Installation.Current == null)
            {
                MessageBox.Show("Windows could not open Wisp’s settings location. Desktop effects remain off.",
                                "Wisp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            if (!Welcome.Recognised(Installation.Current.SettingsPath))
            {
                using (var studio = new Studio())
                    return studio.ShowDialog() == DialogResult.OK ? studio.TakeLease() : null;
            }
            var gate = TryLease(DesktopName);
            if (gate == null)
                MessageBox.Show("Wisp is already open. Look for its star near the clock or in hidden icons.",
                                "Wisp", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return gate;
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                using (var gate = OpenDesktop())
                {
                    if (gate == null)
                        return;
                    using (var app = new TrayApp(Installation.Current.SettingsPath))
                    {
                        if (app.Start())
                            Application.Run(app);
                        else
                            MessageBox.Show("Cannot load Wisp.preferences.txt. Desktop effects remain off.",
                                            "Wisp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
            finally
            {
                EdgeRenderer.Release();
                GestureClips.Release();
            }
        }
    }
}

// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).

using System;
using System.Windows.Forms;

namespace WispDesktop
{
    // A second entry point for artists. The normal desktop startup path is
    // never invoked. Practice starts muted and cannot save a preference file.
    internal static class ThemeStudio
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var selection = Themes.All[Themes.All.Length - 1];
            if (args.Length == 1)
                foreach (var item in Themes.All)
                    if (item.Id.ToString() == args[0])
                        selection = item;
            try
            {
                Themes.Use(selection.Id);
                using (var studio = new Studio(true, true))
                    studio.ShowDialog();
            }
            finally
            {
                EdgeRenderer.Release();
                GestureClips.Release();
            }
        }
    }
}

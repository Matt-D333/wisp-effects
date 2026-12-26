// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace WispDesktop
{
    // One preferences format for both installations. Accept only files with our marker.
    internal static class Welcome
    {
        internal const string Marker = "Welcome.v1=1";

        internal static bool Recognised(string path)
        {
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || file.Length > 131072 ||
                    (file.Attributes & FileAttributes.ReparsePoint) != 0)
                    return false;
                using (var input = file.OpenText()) return input.ReadLine() == Marker;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        internal static void Write(string path, IEnumerable<string> lines, bool createOnly = false)
        {
            bool replacing = File.Exists(path);
            if (replacing && (createOnly || !Recognised(path)))
                throw new IOException("Cannot replace existing preferences.");
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            bool created = false;
            try
            {
                using (var stream =
                           new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    using (var output = new StreamWriter(stream, new UTF8Encoding(false)))
                    {
                        output.WriteLine(Marker);
                        foreach (string line in lines)
                        {
                            if (line.IndexOfAny(new[] { '\r', '\n' }) >= 0)
                                throw new ArgumentException("Only one setting per line.");
                            output.WriteLine(line);
                        }
                        output.Flush();
                        if (stream.Length > 131072)
                            throw new IOException("Too many settings.");
                        stream.Flush(true);
                    }
                }
                if (replacing)
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
            finally
            {
                if (created && File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        internal static void ShowAbout()
        {
            MessageBox.Show(
                "Wisp    —    " + Installation.Current.Label + "\r\n" +
                    "Theme    " + Themes.Current.Name + "\r\n" +
                    "Copyright © 2026 @Matt-D333\r\n\r\n" +
                    "Left-click the tray icon to pause. Right-click to change effects or quit.\r\n\r\n" +
                    "You can modify and redistribute Wisp under the GNU GPL version 3 only. " +
                    (Installation.Current.Packaged
                         ? "Provided without warranty. Source, licence and credits are at " +
                               "github.com/Matt-D333/wisp-effects."
                         : "Provided without warranty. See LICENSE and NOTICE beside Wisp.exe for terms and credit."),
                "About Wisp", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}

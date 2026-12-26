// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WispDesktop
{
    // The same executable runs in a writable portable folder and in a read-only MSIX.
    // An unknown identity must never open some other copy's saved desktop consent.
    internal sealed class Installation
    {
        const int NoPackage = 15700, InsufficientBuffer = 122;
        const uint ForceAppDataRedirection = 0x00080000, CreateFolder = 0x00008000;

        internal static readonly Installation Current = Detect();
        internal readonly bool Packaged;
        internal readonly string SettingsPath;

        // Both editions ship the same executable. Use the identity that
        // selected this copy’s preferences, even after a portable folder moves.
        internal string Label
        {
            get { return (Packaged ? "Microsoft Store" : "Portable ZIP") + "  ·  " + Application.ProductVersion; }
        }

        Installation(string folder, bool packaged)
        {
            Packaged = packaged;
            SettingsPath = Path.Combine(folder, "Wisp.preferences.txt");
        }

        [DllImport("kernel32.dll", ExactSpelling = true)]
        static extern int GetCurrentPackageFullName(ref int length, IntPtr name);

        [DllImport("shell32.dll", ExactSpelling = true)]
        static extern int SHGetKnownFolderPath(ref Guid folder, uint flags, IntPtr token, out IntPtr path);

        static string LocalState()
        {
            // Ask Windows for ApplicationData.LocalFolder, including a relocated profile.
            var local = new Guid("F1B32785-6FBA-4FCF-9D55-7B8E7F157091");
            IntPtr path = IntPtr.Zero;
            try
            {
                int result = SHGetKnownFolderPath(ref local, ForceAppDataRedirection | CreateFolder,
                                                  IntPtr.Zero, out path);
                return result == 0 ? Marshal.PtrToStringUni(path) : null;
            }
            finally
            {
                Marshal.FreeCoTaskMem(path);
            }
        }

        static Installation Detect()
        {
            int length = 0;
            int status = GetCurrentPackageFullName(ref length, IntPtr.Zero);
            return Resolve(status, AppDomain.CurrentDomain.BaseDirectory, LocalState);
        }

        internal static Installation Resolve(int status, string program, Func<string> localState)
        {
            if (status == NoPackage)
                return new Installation(program, false);
            if (status != InsufficientBuffer)
                return null;

            string data = localState();
            if (string.IsNullOrEmpty(data) || !Path.IsPathRooted(data) || !Directory.Exists(data))
                return null;
            // Never reuse a consent marker next to the executable if redirection fails.
            if (string.Equals(program.TrimEnd('\\'), data.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                return null;
            return new Installation(data, true);
        }
    }
}

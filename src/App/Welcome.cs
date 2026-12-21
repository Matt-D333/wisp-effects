// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace WispDesktop
{
    // All portable state stays with this copy. No installer, registry entry or startup task.
    internal static class Welcome
    {
        internal const string Marker = "Welcome.v1=1";
        internal static readonly string SettingsPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Wisp.preferences.txt");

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

        internal static void Write(string path, IEnumerable<string> lines)
        {
            bool replacing = File.Exists(path);
            if (replacing && !Recognised(path))
                throw new IOException("Unrecognised preferences.");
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

        internal static bool Accept(string path, DialogResult choice, int intensity, bool sound)
        {
            if (choice != DialogResult.OK)
                return false;
            Write(path, new[] { "Intensity=" + intensity, "Enable sound=" + (sound ? "1" : "0") });
            return true;
        }

        internal static bool Confirm()
        {
            if (Recognised(SettingsPath))
                return true;
            using (var dialog = new Introduction())
            {
                DialogResult choice = dialog.ShowDialog();
                try
                {
                    return Accept(SettingsPath, choice, dialog.Mode, dialog.Listening);
                }
                catch (Exception problem)
                {
                    if (!(problem is IOException) && !(problem is UnauthorizedAccessException))
                        throw;
                    MessageBox.Show(
                        "Wisp couldn't save its settings here. Extract the ZIP into a new " +
                            "folder you can write to and try again. Existing files were left alone.",
                        "Wisp couldn't start", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
        }

        internal static void ShowAbout()
        {
            MessageBox.Show(
                "Wisp " + Application.ProductVersion + "  ·  Magic\r\n" +
                    "Copyright © 2026 @Matt-D333\r\n\r\n" +
                    "Left-click the tray icon to pause. Right-click to change effects or quit.\r\n\r\n" +
                    "You can modify and redistribute Wisp under the GNU GPL version 3 only. " +
                    ("Provided without warranty. See LICENSE and NOTICE beside Wisp.exe for terms and " +
                     "credit."),
                "About Wisp", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    // No desktop listener has been registered when this dialog is shown.
    internal class Introduction : Folio
    {
        internal readonly Practice sample;
        readonly CheckBox sound;
        readonly Button[] modes;
        internal bool Subtle
        {
            get {
                return Mode == 0;
            }
        }
        internal int Mode { get; private set; }
        internal bool Listening
        {
            get {
                return sound.Checked;
            }
        }

        internal Introduction() : base("Wisp  ·  First launch", 500, 522)
        {
            Mode = 1;
            Title(this, "Awaken your desktop", 25, 16, 450);
            Copy(this, "Type here to gather light. Press Enter to cast Starfall.", 27, 58, 450, 24);
            sample = Stage(this, 27, 87, 446, 110);
            Copy(this, "This quick practice runs inside the box. It keeps no words.", 27, 203, 448, 24);
            modes = Presets(this, 27, 237, 446, Choose);
            sound = Check(this, "Enable local sound at 35%", 27, 287, 270);
            sound.CheckedChanged += delegate
            {
                sample.Play = sound.Checked;
                if (!sound.Checked)
                    sample.Silence();
                sample.Focus();
            };
            ActionButton(this, "Try a cast", 342, 282, 131, delegate {
                sample.Focus();
                sample.Replay();
            });
            Copy(this,
                 "After you start, Wisp uses input rhythm, shortcut states, mouse and " +
                     "touchpad motion, caret and selection positions and the active app. " +
                     "It never reads your words or sends them online.",
                 27, 329, 450, 68);
            Copy(this,
                 "Click the star near the clock to pause. Right-click for controls or Quit. " +
                     "Settings stay in this folder.",
                 27, 397, 450, 48);
            ActionButton(this, "Start with Windows…", 27, 459, 177, StartupHelp);
            var cancel = ActionButton(this, "Cancel", 232, 459, 100, null);
            cancel.DialogResult = DialogResult.Cancel;
            CancelButton = cancel;
            var start = ActionButton(this, "Start Wisp", 342, 459, 131, null);
            start.DialogResult = DialogResult.OK;
            SelectButton(start, true);
            Choose(1);
            Shown += delegate
            {
                sample.Focus();
            };
            Activated += delegate
            {
                if (sample.Level > 0)
                    sample.MoveLight(false, false, false);
            };
            Deactivate += delegate
            {
                sample.LeavePractice();
            };
        }

        internal void Choose(int index)
        {
            Mode = index;
            sample.Intensity = MagicOptions.MotionLimited() ? 0 : index;
            for (int i = 0; i < 3; i++)
                SelectButton(modes[i], i == index);
            sample.Focus();
        }
    }
}

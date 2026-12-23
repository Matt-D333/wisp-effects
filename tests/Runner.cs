// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    internal static partial class Checks
    {
        static int Settings(string folder)
        {
            string file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                if (Welcome.Recognised(file))
                    return 501;
                Welcome.Write(file, new[] { "Typing glints=0" });
                var contents = File.ReadAllText(file);
                if (!contents.Contains("Typing glints=0") || contents.Contains("Intensity"))
                    return 503;
                try
                {
                    Welcome.Write(file, new[] { "one\ntwo" });
                    return 504;
                }
                catch (ArgumentException)
                {
                }
                if (File.ReadAllText(file) != contents)
                    return 505;
                File.WriteAllText(file, "Unrelated file.");
                try
                {
                    Welcome.Write(file, new string[0]);
                    return 506;
                }
                catch (IOException)
                {
                }
                if (File.ReadAllText(file) != "Unrelated file.")
                    return 507;
                if (Directory.GetFiles(folder, Path.GetFileName(file) + ".*.tmp").Length != 0)
                    return 508;
                var guide = TrayApp.BookLink(folder);
                if (guide.FileName != Path.Combine(folder, "Spellbook.html") || !guide.UseShellExecute ||
                    guide.Arguments.Length > 0)
                    return 509;
            }
            finally
            {
                if (File.Exists(file))
                    File.Delete(file);
            }
            return 0;
        }

        // Hosted runners need no foreground window or live pointing device.
        static int Synthetic(string folder)
        {
            TrayApp.VerifyUpgrade(folder);
            TrayApp.VerifyColours(folder);
            StudioChecks.Run(folder);
            NavigationChecks.Run(folder);
            ThemeSoundChecks.Run(folder);
            ThemeFrames.Run(folder);
            int code = ChargeDisplay.VerifyHandoff();
            if (code != 0)
                return code;
            try
            {
                foreach (var style in Themes.All)
                {
                    Themes.Use(style.Id);
                    code = CheckEdgeFrames(folder);
                    if (code != 0)
                        throw new InvalidOperationException(style.Name + " / DIB edges / " + code);
                }
            }
            finally
            {
                Themes.Use(ThemeId.Magic);
            }
            if ((code = CheckMotion(folder)) != 0)
                return code;
            if ((code = CheckLetters(folder)) != 0)
                return code;
            if ((code = TestStarfall(folder)) != 0)
                return code;
            if ((code = TestAurora(folder)) != 0)
                return code;
            if ((code = TestArcana(folder)) != 0)
                return code;
            if (!FocusRules.Quiet("demo", true, false, false, 0, 0) ||
                FocusRules.Quiet("firefox", false, true, false, 0, 0) ||
                !FocusRules.Quiet("unknown", false, true, false, 0, 0))
                return 511;
            return 0;
        }

        internal static int Regressions(string folder)
        {
            InstallationChecks.Run(folder);
            FocusRules.VerifyOwnerLoss();
            TaskInlay.VerifySurveyLifetime();
            InteractionEffects.VerifyErasing();
            ChargeDisplay.VerifyOrdering();
            int result = ChargeDisplay.VerifyTravel();
            if (result == 0)
                result = GuardCases();
            if (result == 0)
                AutomationTests.Run(folder);
            if (result == 0)
            {
                try
                {
                    foreach (var style in Themes.All)
                    {
                        Themes.Use(style.Id);
                        result = TrayApp.VerifyPrivacy(folder);
                        if (result != 0)
                            throw new InvalidOperationException(style.Name + " / privacy / " + result);
                    }
                    TrayApp.VerifyThemeChanges();
                    TrayApp.VerifyHeldShortcuts();
                    TrayApp.VerifyMaskedKeys();
                    TrayApp.VerifyDelayedShortcuts();
                    TrayApp.VerifyPointerFocus();
                    TrayApp.VerifyWindowReuse();
                    TrayApp.VerifyNavigation();
                }
                finally
                {
                    Themes.Use(ThemeId.Magic);
                }
            }
            return result;
        }

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string folder = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                bool ci = args.Length == 1 && args[0] == "--ci";
                if (!ci && args.Length != 0)
                    return 64;
                int result = Regressions(folder);
                if (result == 0)
                    result = CheckAudio(folder);
                if (result == 0)
                    result = TestPointerChanges(folder);
                if (result == 0)
                    result = Settings(folder);
                if (result == 0)
                    result = TrayApp.VerifySession(folder, !ci);
                if (result == 0)
                    result = ci ? Synthetic(folder) : Test();
                if (result == 0 && !ci)
                    result = InteractionEffects.TestPacing(folder);
                if (result != 0)
                {
                    Console.Error.WriteLine("Check failed at assertion {0}", result);
                    return 1;
                }
                Console.WriteLine(ci ? "Synthetic checks passed"
                                     : "Windows desktop and pacing checks passed");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
            finally
            {
                EdgeRenderer.Release();
                GestureClips.Release();
            }
        }
    }
}

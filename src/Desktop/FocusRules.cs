// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace WispDesktop
{
    // Match only the foreground image name and its install directory. Never read
    // window titles, scan processes, access a game's memory or inject an overlay.
    internal sealed partial class FocusRules
    {
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder path,
                                                     ref int size);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr obj);
        [DllImport("shell32.dll")]
        static extern int SHQueryUserNotificationState(out int state);
        static readonly HashSet<string> work = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "WindowsTerminal",
            "WindowsTerminalPreview",
            "OpenConsole",
            "conhost",
            "wezterm-gui",
            "alacritty",
            "mintty",
            "Tabby",
            "Hyper",
            "chrome",
            "chrome_proxy",
            "msedge",
            "msedge_proxy",
            "firefox",
            "brave",
            "vivaldi",
            "opera",
            "waterfox",
            "zen",
            "librewolf",
            "Arc",
            "notepad",
            "notepad++",
            "wordpad",
            "onenote",
            "obsidian",
            "notion",
            "joplin",
            "sublime_text",
            "Code",
            "Code - Insiders",
            "VSCodium",
            "devenv",
            "Cursor",
            "Typora",
            "Zed",
            "WINWORD",
            "EXCEL",
            "AcroRd32",
            "Acrobat",
            "SumatraPDF",
            "DrawboardPDF",
            "soffice.bin",
            "explorer",
            "WindowsTerminalCanary",
            "Logseq",
            "Wsltty",
            "WezTerm",
            "pwsh",
            "cmd",
            "powershell",
        };
        static readonly HashSet<string> games = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "League of Legends",
            "LeagueClientUx",
            "LeagueClient",
            "League of Legends (TM) Client",
            "VALORANT-Win64-Shipping",
            "VALORANT",
            "FortniteClient-Win64-Shipping",
            "Overwatch",
            "RocketLeague",
            "cs2",
            "csgo",
            "dota2",
            "RobloxPlayerBeta",
            "Minecraft.Windows",
            "GenshinImpact",
            "Wow",
            "WowClassic",
            "EldenRing",
            "r5apex",
            "RustClient",
            "Warframe.x64",
            "TslGame",
            "GTA5",
            "GTA5_Enhanced",
        };
        static readonly HashSet<string> shell = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "explorer",        "ShellExperienceHost",
            "ShellHost",       "StartMenuExperienceHost",
            "SearchHost",      "SearchApp",
            "TextInputHost",   "LockApp",
            "SystemSettings",  "GameBar",
            "GameBarFTServer", "Wisp",
        };
        static readonly string[] gamePaths = {
            @"\steamapps\common\", @"\riot games\",       @"\epic games\",
            @"\xboxgames\",        @"\gog galaxy\games\", @"\gog games\",
            @"\ea games\",         @"\origin games\",     @"\ubisoft game launcher\games\",
            @"\battle.net\games\"
        };

        internal static bool Game(string name, string folder, string group)
        {
            if (games.Contains(name) ||
                name.EndsWith("-Win64-Shipping", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith("-WinGDK-Shipping", StringComparison.OrdinalIgnoreCase))
                return true;
            if (group == "UnrealWindow" || group == "UnityWndClass" ||
                group == "GLFW30" && name.StartsWith("javaw", StringComparison.OrdinalIgnoreCase))
                return true;
            foreach (var root in gamePaths)
                if (folder.IndexOf(root, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            return false;
        }

        static string ImagePath(uint pid)
        {
            if (pid == 0)
                return "";
            IntPtr proc = OpenProcess(0x1000, false, pid);
            if (proc == IntPtr.Zero)
                return "";
            try
            {
                int count = 2048;
                var value = new StringBuilder(count);
                return QueryFullProcessImageName(proc, 0, value, ref count) ? value.ToString() : "";
            }
            finally
            {
                CloseHandle(proc);
            }
        }

        // "Auto" is intentionally conservative. Allow a known editor in F11,
        // suppress recognised games even if windowed, and fail closed for unfamiliar
        // borderless apps. The user can make a persistent exception by basename.
        internal static bool Quiet(string name, bool game, bool fullscreen, bool exclusive, int mode, int app)
        {
            // A failed lookup cannot establish that an app is outside the exclusion list.
            if (string.IsNullOrEmpty(name) || app == 1 || exclusive)
                return true;
            if (app == 2)
                return false;
            if (game)
                return true;
            return fullscreen && (mode == 1 || mode == 0 && !work.Contains(name));
        }

        static bool IsExclusive()
        {
            try
            {
                int state;
                return SHQueryUserNotificationState(out state) == 0 && state == 3;
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }
        }

        readonly ToolStripMenuItem entry, appMenu;
        internal ToolStripMenuItem Menu
        {
            get {
                return entry;
            }
        }
        readonly ToolStripMenuItem[] choices = new ToolStripMenuItem[3],
                                     exceptions = new ToolStripMenuItem[3];
        readonly string[] labels = { "Auto", "Pause in all full screen apps",
                                     "Allow other full screen apps" };
        readonly string[] local = { "Use default", "Always pause here", "Allow effects here" };
        readonly Preferences prefs;
        int mode, app;
        bool game, exclusive, quiet;
        IntPtr recent;
        internal uint OwnerId { get; private set; }
        double recheck, probe, identity;
        string name = "", target = "", menuTarget = "";
        bool chooser;
        internal bool Switching
        {
            get {
                return chooser && app != 1 && !game && !exclusive;
            }
        }

        internal string Reason
        {
            get {
                if (name.Length == 0)
                    return "Waiting to identify this app";
                return game ? "Paused for game" : app == 1 ? "Paused for this app" : "Paused for full screen";
            }
        }

        void Set(int choice)
        {
            mode = choice;
            entry.Text = "Games and full screen";
            for (int i = 0; i < 3; i++)
                choices[i].Checked = i == choice;
            recheck = -1;
        }

        // Target is the last app displayed in the exclusions menu. A navigation
        // decision must refer to the actual foreground owner instead.
        internal string ForegroundName(IntPtr front)
        {
            return front != IntPtr.Zero && front == recent && !quiet ? name : "";
        }

        internal string Target
        {
            get {
                return target;
            }
        }

        internal string[] SavedApps()
        {
            return prefs.SavedApps();
        }

        internal int Rule(string process)
        {
            return string.IsNullOrEmpty(process) ? 0 : prefs.AppRule(process);
        }

        internal void Change(string process, int policy)
        {
            if (string.IsNullOrEmpty(process) || policy < 0 || policy > 2)
                return;
            prefs.SetAppRule(process, policy);
            recent = IntPtr.Zero;
            recheck = -1;
        }

        internal void Restore()
        {
            Set(0);
            recent = IntPtr.Zero;
            Prepare();
        }

        void Prepare()
        {
            menuTarget = target;
            appMenu.Enabled = menuTarget.Length > 0;
            string label = menuTarget.Length <= 30 ? menuTarget : menuTarget.Substring(0, 27) + "...";
            appMenu.Text =
                appMenu.Enabled ? "App   ·   " + label.Replace("&", "&&") : "Switch to an app first";
            int v = prefs.AppRule(menuTarget);
            for (int i = 0; i < 3; i++)
                exceptions[i].Checked = i == v;
        }

        internal FocusRules(ContextMenuStrip parent, Preferences saved, Action refresh)
        {
            prefs = saved;
            var options = new ToolStripDropDownMenu { ShowImageMargin = false, ShowCheckMargin = true };
            entry = new ToolStripMenuItem() { DropDown = options };
            appMenu = new ToolStripMenuItem();
            var submenu = new ToolStripDropDownMenu { ShowImageMargin = false, ShowCheckMargin = true };
            appMenu.DropDown = submenu;
            options.ShowItemToolTips = true;
            string[] tips = {
                "Keep browsers, notes and terminals lit. Pause in games and unfamiliar full screen apps.",
                "Pause even in browsers and editors when they fill the display.",
                "Keep effects in unknown full screen apps. Recognised games still pause."
            };
            for (int i = 0; i < 3; i++)
            {
                int id = i;
                choices[i] = new ToolStripMenuItem(labels[i]) { ToolTipText = tips[i] };
                choices[i].Click += delegate
                {
                    Set(id);
                    prefs.SetFullMode(id);
                    refresh();
                };
                options.Items.Add(choices[i]);
                exceptions[i] = new ToolStripMenuItem(local[i]);
                exceptions[i].Click += delegate
                {
                    if (menuTarget.Length == 0)
                        return;
                    prefs.SetAppRule(menuTarget, id);
                    recheck = -1;
                    recent = IntPtr.Zero;
                    refresh();
                };
                submenu.Items.Add(exceptions[i]);
            }
            options.Items.Add(new ToolStripSeparator());
            options.Items.Add(appMenu);
            parent.Items.Add(entry);
            parent.Opening += delegate
            {
                Prepare();
            };
            Set(prefs.FullMode());
        }

        internal void ResolveOwner(uint pid, string path, string group)
        {
            OwnerId = pid;
            name = "";
            try
            {
                name = Path.GetFileNameWithoutExtension(path);
            }
            catch (ArgumentException)
            {
            }
            game = Game(name, path, group);
            chooser = shell.Contains(name) &&
                      (group == "MultitaskingViewFrame" || group == "TaskSwitcherWnd" ||
                       group == "XamlExplorerHostIslandWindow");
            if (!shell.Contains(name))
                target = name.Length <= 180 && name.IndexOfAny(new[] { '=', '\r', '\n' }) < 0 ? name : "";
            app = Rule(name);
        }

        internal bool Check(IntPtr front, double now)
        {
            if (front == IntPtr.Zero)
                return quiet;
            uint pid;
            GetWindowThreadProcessId(front, out pid);
            bool change = front != recent || pid != OwnerId;
            if (!change && now < recheck)
                return quiet;
            recheck = now + .24;
            if (change || now >= identity)
            {
                recent = front;
                var c = new StringBuilder(128);
                Native.GetClassName(front, c, c.Capacity);
                ResolveOwner(pid, ImagePath(pid), c.ToString());
                identity = now + (name.Length == 0 ? 3 : 30);
            }
            bool covered = Native.Fullscreen(front, Native.MonitorFromWindow(front, 2));
            if (!covered)
                exclusive = false;
            else if (change || now >= probe)
            {
                exclusive = IsExclusive();
                probe = now + .6;
            }
            quiet = Quiet(name, game, covered, exclusive, mode, app);
            return quiet;
        }
    }
}

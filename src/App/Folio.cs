// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Windows.Forms;

namespace WispDesktop
{
    // Shared portable WinForms surface. No embedded webview, IPC endpoint
    // or access to the content of the active application.
    internal class Folio : Form
    {
        readonly Font body = new Font("Segoe UI", 10);
        readonly Font title = new Font("Georgia", 19);
        readonly Font accent = new Font("Segoe UI", 10, FontStyle.Bold);
        readonly float scale;
        readonly bool contrast = SystemInformation.HighContrast;
        readonly Color paper = Color.FromArgb(27, 23, 44);
        readonly Color ink = Color.FromArgb(238, 234, 250);
        readonly Color gold = Color.FromArgb(249, 214, 151);
        readonly Color plum = Color.FromArgb(47, 41, 70);
        int tab;

        internal int Px(int n)
        {
            return (int)Math.Round(n * scale);
        }

        internal Folio(string name, int width, int height)
        {
            Text = name;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            Font = body;
            scale = body.GetHeight() / body.GetHeight(96f);
            if (!contrast)
            {
                BackColor = paper;
                ForeColor = ink;
            }
            var space = Screen.FromPoint(Cursor.Position).WorkingArea;
            AutoScroll = true;
            ClientSize =
                new Size(Math.Min(Px(width), space.Width - 28), Math.Min(Px(height), space.Height - Px(59)));
            AutoScrollMinSize = new Size(Px(width - 5), Px(height - 5));
        }

        internal T Put<T>(T c, Control parent, int x, int y, int w, int h)
            where T : Control
        {
            c.SetBounds(Px(x), Px(y), Px(w), Px(h));
            c.TabIndex = tab++;
            parent.Controls.Add(c);
            return c;
        }

        internal Label Copy(Control parent, string value, int x, int y, int w, int h)
        {
            var note =
                new Label { Text = value, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
            if (!contrast)
                note.ForeColor = Color.FromArgb(209, 204, 229);
            return Put(note, parent, x, y, w, h);
        }

        internal Label Title(Control parent, string value, int x, int y, int w)
        {
            var heading = Copy(parent, value, x, y, w, 40);
            heading.Font = title;
            if (!contrast)
                heading.ForeColor = gold;
            return heading;
        }

        internal Practice Stage(Control parent, int x, int y, int w, int h)
        {
            return Put(new Practice { Font = accent }, parent, x, y, w, h);
        }

        internal CheckBox Check(Control parent, string value, int x, int y, int w)
        {
            return Put(new CheckBox { Text = value, UseMnemonic = false }, parent, x, y, w, 29);
        }

        internal Button ActionButton(Control parent, string text, int x, int y, int w, Action action)
        {
            var key = Put(new Button { Text = text }, parent, x, y, w, 36);
            if (action != null)
                key.Click += delegate
                {
                    action();
                };
            SelectButton(key, false);
            return key;
        }

        internal void SelectButton(Button key, bool on)
        {
            key.AccessibleDescription = on ? "Selected" : "";
            if (!contrast)
            {
                key.FlatStyle = FlatStyle.Flat;
                key.FlatAppearance.BorderSize = 1;
                key.BackColor = on ? gold : plum;
                key.ForeColor = on ? paper : ink;
                key.FlatAppearance.BorderColor = on ? gold : Color.FromArgb(88, 78, 119);
            }
            key.Font = on ? accent : body;
        }

        internal Button[] Presets(Control parent, int x, int y, int w, Action<int> select)
        {
            var group = new Button[3];
            int step = (w + 7) / 3;
            for (int i = 0; i < group.Length; i++)
            {
                int mode = i;
                group[i] = ActionButton(parent, MagicOptions.Names[i], x + step * i, y, step - 7,
                                        delegate { select(mode); });
            }
            return group;
        }

        internal void StartupHelp()
        {
            MessageBox.Show(
                this,
                "Wisp starts only when you open it. To have Windows start this copy each time you sign in," +
                    " keep its folder in a permanent location.\r\n\r\n" +
                    "1. In File Explorer, select Wisp.exe and press Ctrl+C.\r\n" +
                    "2. Press Windows+R, type shell:startup and press Enter.\r\n" +
                    "3. Right-click inside that folder and choose Paste shortcut. Windows 11 may put it " +
                    "under Show more options.\r\n\r\n" +
                    "To stop automatic starts, delete that shortcut. Wisp never changes startup itself.",
                "Start with Windows", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                title.Dispose();
                body.Dispose();
                accent.Dispose();
            }
        }
    }
}

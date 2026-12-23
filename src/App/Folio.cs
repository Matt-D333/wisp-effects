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
    internal abstract class Folio : Form
    {
        readonly Font body = new Font("Segoe UI", 10);
        readonly Font title = new Font("Georgia", 19);
        readonly Font accent = new Font("Segoe UI", 10, FontStyle.Bold);
        readonly float scale;
        readonly bool contrast = SystemInformation.HighContrast;
        int tab;
        internal Size Available { get; private set; }

        internal static string EffectLabel(string action, string title)
        {
            return string.IsNullOrEmpty(action) || title.IndexOf(action, StringComparison.OrdinalIgnoreCase) >= 0
                       ? title : action + "  ·  " + title;
        }

        internal void Emphasize(Label label) { label.Font = accent; }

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
                BackColor = StudioArt.Paper;
                ForeColor = StudioArt.Text;
            }
            var space = Screen.FromPoint(Cursor.Position).WorkingArea;
            Available = new Size(space.Width - 28, space.Height - Px(59));
            AutoScroll = true;
            Fit(width, height);
        }

        protected void Fit(int width, int height)
        {
            AutoScrollMinSize = new Size(Px(width - 5), Px(height - 5));
            ClientSize = new Size(Math.Min(Px(width), Available.Width), Math.Min(Px(height), Available.Height));
        }

        internal void Box(Control c, int x, int y, int w, int h)
        {
            int left = Px(x), top = Px(y);
            int right = Px(x + w), bottom = Px(y + h);
            if (c.Parent != this)
            {
                right = Math.Min(right, c.Parent.ClientSize.Width);
                bottom = Math.Min(bottom, c.Parent.ClientSize.Height);
            }
            c.SetBounds(left, top, right - left, bottom - top);
        }

        internal T Put<T>(T c, Control parent, int x, int y, int w, int h)
            where T : Control
        {
            c.TabIndex = tab++;
            parent.Controls.Add(c);
            Box(c, x, y, w, h);
            return c;
        }

        internal Label Copy(Control parent, string value, int x, int y, int w, int h)
        {
            var note =
                new Label { Text = value, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
            if (!contrast)
                note.ForeColor = Color.FromArgb(199, 205, 226);
            return Put(note, parent, x, y, w, h);
        }

        internal Label Title(Control parent, string value, int x, int y, int w)
        {
            var heading = Copy(parent, value, x, y, w, 40);
            heading.Font = title;
            if (!contrast)
                heading.ForeColor = StudioArt.Text;
            return heading;
        }

        internal Practice Stage { get; private set; }
        internal SpellPreview Preview { get; private set; }

        protected void PlacePractice(Control parent, int x, int y, int w, int h, Font font = null)
        {
            Stage = Put(new Practice { Font = font ?? accent }, parent, x, y, w, h);
        }

        protected void PlacePreview(EffectSettings options, Control parent, int x, int y, int w, int h)
        {
            Preview = Put(new SpellPreview(options), parent, x, y, w, h);
        }

        protected Button PageSurface(Control parent, int x, int y, int w)
        {
            var button = ActionButton(parent, "Light page", x, y, w, null);
            button.AccessibleDescription = "Switch the practice background without clearing your sample.";
            button.Click += delegate
            {
                Stage.Light = !Stage.Light;
                button.Text = Stage.Light ? "Dark page" : "Light page";
                Stage.FocusEditor();
            };
            return button;
        }

        protected abstract void StepPage(int direction);

        // Form-local shortcuts only. Child controls keep their usual Tab and Escape behaviour.
        protected override bool ProcessCmdKey(ref Message msg, Keys data)
        {
            if (data == (Keys.Control | Keys.Tab) || data == (Keys.Control | Keys.Shift | Keys.Tab))
            {
                StepPage((data & Keys.Shift) == 0 ? 1 : -1);
                return true;
            }
            if (data == Keys.Escape && Preview != null && Preview.Running)
            {
                Preview.Halt();
                Preview.Still();
                return true;
            }
            if (data == Keys.Escape && Stage != null && Stage.Run.ReplayActive)
            {
                Stage.ToggleReplay();
                return true;
            }
            return base.ProcessCmdKey(ref msg, data);
        }

        internal CheckBox Check(Control parent, string value, int x, int y, int w)
        {
            return Put(new StudioCheck { Text = value }, parent, x, y, w, 28);
        }

        internal Button ActionButton(Control parent, string text, int x, int y, int w, Action action)
        {
            var key = Put(new StudioButton { Text = text }, parent, x, y, w, 36);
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
            var button = (StudioButton)key;
            button.Selected = on;
            button.AccessibleDescription = on ? "Selected" : "";
            button.Font = on ? accent : body;
            button.Invalidate();
        }

        internal Button[] Presets(Control parent, int x, int y, int w, Action<int> select)
        {
            var group = new Button[3];
            int step = (w + 7) / 3;
            for (int i = 0; i < group.Length; i++)
            {
                int mode = i;
                group[i] = ActionButton(parent, EffectSettings.Names[i], x + step * i, y, step - 7,
                                        delegate { select(mode); });
            }
            return group;
        }

        internal void StartupHelp()
        {
            MessageBox.Show(
                this,
                Installation.Current.Packaged
                    ? "To start Wisp Effects when you sign in, press Windows+R, enter shell:AppsFolder " +
                      "and find Wisp Effects. Open shell:startup in a second window and drag Wisp Effects " +
                      "there to create a shortcut.\r\n\r\nDelete the shortcut to stop automatic starts."
                    : "Wisp starts only when you open it. To have Windows start this copy each time you sign in," +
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

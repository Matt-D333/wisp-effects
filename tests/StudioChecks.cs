// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Pulse = WispDesktop.Rehearsal.Pulse;

namespace WispDesktop
{
    internal static class StudioChecks
    {
        sealed class Headless : Studio
        {
            internal Headless(bool practiceOnly = false) : base(practiceOnly, practiceOnly) {}
            internal void PageKey(Keys keys)
            {
                var msg = Message.Create(Handle, 0x100, (IntPtr)(keys & Keys.KeyCode), (IntPtr)1);
                if (!ProcessCmdKey(ref msg, keys))
                    throw new InvalidOperationException("Unhandled local command " + keys);
            }

            protected override bool ShowWithoutActivation
            {
                get {
                    return true;
                }
            }
        }

        static void Require(bool ok, string message)
        {
            if (!ok)
                throw new InvalidOperationException("Practice / " + message);
        }

        static void Repeat(Rehearsal r, int count)
        {
            for (int i = 0; i < count; i++)
            {
                r.Advance(.065, Pulse.Type);
                r.Capture();
            }
        }

        internal static void Run(string folder)
        {
            string name = @"Local\Wisp-test-" + Guid.NewGuid().ToString("N");
            using (var first = Program.TryLease(name))
            {
                Require(first != null, "new trial lease failed");
                using (var other = Program.TryLease(name)) Require(other == null, "second trial accepted");
            }
            using (var fresh = Program.TryLease(name)) Require(fresh != null, "trial lease leaked");
            var r = new Rehearsal();
            Repeat(r, 8);
            r.Advance(.04, Pulse.Enter);
            Require(!r.Casting && r.Strike == 0, "eight taps must not cast");
            Repeat(r, 9);
            r.Advance(.04, Pulse.Line);
            Require(r.Armed && !r.Casting, "Shift+Enter spent charge");
            r.Advance(.01, Pulse.Enter);
            Require(r.Casting && r.Strike > 0 && r.Level == 0, "nine taps failed");
            r.Advance(.05, Pulse.Enter);
            Require(r.Strike == 0, "duplicate release");
            Repeat(r, 2);
            Require(r.Level > 0 && r.Casting, "lost new paragraph");
            r.Full();
            Require(r.Level > .999 && r.Armed && !r.Typing && r.Position == Rehearsal.Slots, "pre-roll");
            var c = new Rehearsal();
            c.Full();
            for (int i = 0; i < 40; i++)
            {
                r.Advance(.05, Pulse.Erase);
                c.Advance(.05, Pulse.Rest);
                Require(r.Level == c.Level && r.Meter.phase == c.Meter.phase, "Backspace changed cooling");
            }
            for (int i = 0; i < 100; i++)
                r.Advance(.05, Pulse.Rest);
            Require(!r.Live && r.Level == 0 && r.Position == 0, "idle");
            Repeat(r, Rehearsal.Slots);
            Require(r.Position == Rehearsal.Slots, "last mark missing");
            r.Advance(.04, Pulse.Type);
            Require(r.Position == 1, "row should wrap to the first mark");
            r.Advance(.04, Pulse.Erase);
            Require(r.Position == 0, "first mark should erase");
            r.Reset();
            Repeat(r, 8);
            r.Advance(3, Pulse.Rest);
            Require(!r.Armed && r.Level == 0, "a short phrase should visibly cool");
            r.Advance(.12, Pulse.Type);
            Require(r.Armed, "practice prompt disagrees with the meter after a short rest");
            r.Advance(.01, Pulse.Enter);
            Require(r.Strike > 0, "ready after a short rest must cast");
            r.BeginReplay();
            int releases = 0;
            double peak = 0;
            for (int i = 1; i <= Rehearsal.Duration; i++)
            {
                r.ReplayTo(i);
                if (r.Strike > 0)
                {
                    releases++;
                    Console.WriteLine("Fast replay at {0} / 60s, strength {1:F4}", i, r.Strike);
                }
                peak = Math.Max(peak, r.Level);
            }
            Require(peak >= .999 && releases == 3 && !r.ReplayActive,
                    "matched replay, peak " + peak + ", releases " + releases);
            using (var practice = new Headless(true))
            {
                string path = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".preferences");
                Require(practice.Text == "Wisp    ·    Theme practice", "practice labelled as a release");
                Require(practice.Controls["Desktop"].Text == "Done" && !practice.Options.Enabled &&
                        !practice.Stage.AudioStarted && !practice.Accept(path, DialogResult.OK) &&
                        !File.Exists(path) && practice.TakeLease() == null, "practice can start or save");
            }
            using (var studio = new Headless())
            {
                Require(studio.Text.Contains(Installation.Current.Label), "missing edition on first launch");
                studio.StartPosition = FormStartPosition.Manual;
                studio.ShowInTaskbar = false;
                studio.Location = new Point(-16500, -16500);
                studio.Show();
                Cards(studio, folder);
                studio.Page(false);
                studio.Stage.Editor.CheckEditing();
                studio.Stage.Editor.TypeSample("A page change clears this phrase");
                studio.Stage.Editor.Press(Keys.Control | Keys.Tab);
                Require(studio.Navigation.Visible && studio.Stage.Editor.TextLength == 0,
                        "navigation should clear the practice phrase");
                studio.PageKey(Keys.Control | Keys.Tab);
                Require(studio.Preview.Visible && !studio.Preview.Running, "gallery shortcut");
                studio.Preview.Replay();
                studio.PageKey(Keys.Escape);
                Require(!studio.Preview.Running && studio.Visible, "Escape should only stop a replay");
                studio.PageKey(Keys.Control | Keys.Tab);
                Require(studio.Stage.Visible, "forward wrap to Practice");
                studio.Stage.Editor.Press(Keys.Control | Keys.Shift | Keys.Tab);
                Require(studio.Preview.Visible && !studio.Preview.Running, "backward wrap to Spellbook");
                studio.Page(false);
                Require(studio.TakeLease() == null && !studio.Options.Enabled && !studio.Stage.AudioStarted,
                        "unsafe launch");
                foreach (var style in Themes.All)
                {
                    studio.Pick(style.Id);
                    Require(studio.Stage.Level == 0 && !studio.Preview.Running && !studio.Stage.AudioStarted,
                            style.Name + " stale activity");
                    studio.Stage.Editor.TypeSample("Every letter leaves a little light.");
                    studio.Stage.Jump();
                    studio.Stage.Editor.TypeSample(" ✧");
                    Require(studio.Stage.Level > .998, style.Name + " jump");
                    Shot(studio, folder, "Practice-" + style.Id);
                    studio.Page(false, true);
                    Require(studio.Stage.Level == 0 && !studio.Stage.AudioStarted,
                            "navigation should be silent");
                    studio.Navigation.Navigate(new NavigationStep(39, true, true), 0);
                    Shot(studio, folder, "Navigate-" + style.Id);
                    Require(studio.Navigation.Selected > 0, "no local selection");
                    studio.Pick((ThemeId)(((int)style.Id + 1) % Themes.All.Length));
                    Require(studio.Navigation.Selected == 0, "selection survived a theme switch");
                    studio.Pick(style.Id);
                    studio.Page(true);
                    Require(studio.Stage.Level == 0 && !studio.Preview.Running,
                            "unexpected preview autoplay");
                    Shot(studio, folder, "Studio-" + style.Id);
                    studio.Preview.Replay();
                    Require(studio.Preview.Running, style.Name + " replay did not start");
                    studio.Pick((ThemeId)(((int)style.Id + 1) % Themes.All.Length));
                    Require(!studio.Preview.Running &&
                                studio.Preview.AccessibleName == "Type and erase preview",
                            "stale gallery after a switch");
                    studio.Pick(style.Id);
                    studio.Page(false);
                    studio.Stage.MoveLight(true, false, false);
                    studio.Stage.Jump();
                    Require(studio.Stage.Level > .999, "switch must begin charged");
                }
                studio.Pick(ThemeId.Magic);
                studio.ClientSize = new Size(studio.Px(808), studio.Px(400));
                BrowseCards(studio);
                foreach (var page in new[] { 0, 1, 2 })
                {
                    studio.Page(page == 2, page == 1);
                    CheckBounds(studio);
                }
                var choice = studio.Controls.OfType<StudioButton>().Single(b => b.Text == "Unleashed");
                studio.Options.ApplyLimits(true, false);
                studio.Options.Select(2);
                studio.Page(false);
                Require(choice.Selected && studio.Stage.Intensity == 0 &&
                        studio.Controls.OfType<Label>().Any(l => l.Text.Contains("Whisper (reduced motion)")),
                        "automatic Whisper must explain why and keep the saved intensity visible");
                studio.Options.ApplyLimits(false, false);
                studio.Page(false);
                Require(choice.Selected && studio.Stage.Intensity == 2,
                        "studio did not restore the selected intensity");
                studio.Close();
            }
            Console.WriteLine("First launch, desktop lease and shared charge checks passed");
        }

        internal static void CheckBounds(Control page)
        {
            foreach (Control item in page.Controls)
            {
                if (!item.Visible)
                    continue;
                Require(page.ClientRectangle.Contains(item.Bounds),
                        "clipped control: " + item.Text + " " + item.Bounds + " in " + page.ClientSize);
                if (item is ThemeTile)
                    Require(item.Width >= item.GetPreferredSize(Size.Empty).Width, "clipped theme name");
                if (item is Panel)
                    CheckBounds(item);
            }
        }

        static void BrowseCards(Studio studio)
        {
            var before = Themes.Current;
            var tiles = studio.Controls.OfType<ThemeTile>().OrderBy(c => c.TabIndex).ToArray();
            var buttons = studio.Controls.OfType<Button>();
            var prev = buttons.Single(c => c.AccessibleName == "Previous themes");
            var next = buttons.Single(c => c.AccessibleName == "More themes");
            Require(tiles.Length == Themes.All.Length, "missing theme button");
            for (int page = 0; page < tiles.Length && prev.Visible && prev.Enabled; page++)
                prev.PerformClick();
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int page = 0; page < tiles.Length; page++)
            {
                int right = 0;
                foreach (var tile in tiles.Where(c => c.Visible))
                {
                    Require(studio.ClientRectangle.Contains(tile.Bounds) && tile.Left >= right &&
                                tile.Width >= tile.GetPreferredSize(Size.Empty).Width, "overlap in theme row");
                    seen.Add(tile.AccessibleName);
                    right = tile.Right;
                }
                if (!next.Visible || !next.Enabled)
                    break;
                next.PerformClick();
            }
            Require(seen.SetEquals(Themes.All.Select(theme => theme.Name)), "unreachable theme");
            Require(Themes.Current == before, "browsing selected a theme");
            studio.Pick(before.Id);
            Require(tiles[(int)before.Id].Visible, "hidden selected theme");
        }

        static void Cards(Studio studio, string folder)
        {
            var row = Rectangle.Empty;
            int count = 0;
            foreach (Control tile in studio.Controls)
            {
                if (!(tile is ThemeTile) || !tile.Visible)
                    continue;
                Require(studio.ClientRectangle.Contains(tile.Bounds), "clipped theme");
                var preferred = tile.GetPreferredSize(Size.Empty);
                Require(tile.Width >= preferred.Width && tile.Height >= preferred.Height,
                        "truncated card for " + tile.AccessibleName);
                row = row.IsEmpty ? tile.Bounds : Rectangle.Union(row, tile.Bounds);
                count++;
            }
            Require(count > 0, "no visible themes");
            BrowseCards(studio);
            using (var image = new Bitmap(row.Width, row.Height))
            {
                foreach (Control tile in studio.Controls)
                    if (tile is ThemeTile && tile.Visible)
                        tile.DrawToBitmap(image, new Rectangle(tile.Left - row.Left, 0, tile.Width, tile.Height));
                image.Save(Path.Combine(folder, "Theme-cards.png"), System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        static void Shot(Form control, string folder, string title)
        {
            using (var bmp = new Bitmap(control.Width, control.Height))
            {
                control.DrawToBitmap(bmp, new Rectangle(Point.Empty, bmp.Size));
                var origin = control.PointToScreen(Point.Empty);
                origin.Offset(-control.Left, -control.Top);
                using (var view = bmp.Clone(new Rectangle(origin, control.ClientSize), bmp.PixelFormat))
                    view.Save(Path.Combine(folder, title + ".png"), System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}

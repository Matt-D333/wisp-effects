// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Windows.Forms;

namespace WispDesktop
{
    // Exercise only our own offscreen edit control. No desktop keystrokes,
    // clipboard, hooked input, external windows or real profile are involved.
    internal sealed partial class PracticeEditor
    {
        internal void TypeSample(string sample)
        {
            foreach (char key in sample)
                Local(Character, key);
        }

        void Local(int kind, int code)
        {
            var msg = Message.Create(Handle, kind, (IntPtr)code, (IntPtr)1);
            WndProc(ref msg);
        }

        internal void Press(Keys data, bool repeat = false)
        {
            var msg = Message.Create(Handle, KeyDownMessage, (IntPtr)(data & Keys.KeyCode),
                                     (IntPtr)(repeat ? 0x40000001 : 1));
            Require(ProcessCmdKey(ref msg, data), "unhandled " + data);
        }

        static void Require(bool ok, string message)
        {
            if (!ok)
                throw new InvalidOperationException("Practice editor / " + message);
        }

        internal void CheckEditing()
        {
            stage.ResetPage();
            Require(MaxLength == Limit && !ShortcutsEnabled && !AcceptsTab && Multiline, "field settings");
            TypeSample("12345678");
            Require(TextLength == 8 && !stage.Run.Armed && stage.Run.Position == 8, "eight letters");
            Press(Keys.Shift | Keys.Enter);
            Require(TextLength == 10 && !stage.Run.Armed && !stage.Run.Casting, "soft line break");
            TypeSample("9");
            Require(stage.Run.Armed && TextLength == 11 && Cell(10).Y > Cell(0).Y, "new line position");
            Press(Keys.Enter);
            Require(stage.Run.Strike > 0 && stage.Run.Casting && TextLength == 11, "release");
            Press(Keys.Enter, true);
            Require(stage.Run.Strike > 0 && TextLength == 11, "key repeat released twice");
            Press(Keys.Escape);
            Require(TextLength == 0 && !CanUndo && !stage.Run.Live, "reset");

            TypeSample("one");
            Press(Keys.Shift | Keys.Enter);
            Require(CaretCell(TextLength).Y > Cell(0).Y && CaretCell(TextLength).X == 0,
                    "empty final line");
            TypeSample("word");
            stage.Silence();
            Local(KeyDownMessage, (int)Keys.Up);
            Require(SelectionStart < 4 && stage.Moving && !stage.Run.Live, "previous line");
            stage.ResetPage();
            Require(!stage.Moving, "stale movement after clear");
            TypeSample("one word");
            stage.Silence();
            Local(KeyDownMessage, (int)Keys.Right);
            Require(SelectionStart == 8 && !stage.Moving, "step at end of sample");
            Local(KeyDownMessage, (int)Keys.Left);
            Require(SelectionStart == 7 && stage.Moving && !stage.Run.Live && !stage.AudioStarted,
                    "silent step from end");
            Local(KeyDownMessage, (int)Keys.Home);
            Require(SelectionStart == 0 && stage.Moving, "jump home");
            Local(KeyDownMessage, (int)Keys.Left);
            Require(!stage.Moving, "no phantom step before start");
            Local(KeyDownMessage, (int)Keys.End);
            Require(SelectionStart == 8 && stage.Moving, "jump to final insertion point");
            TypeSample("s");
            Require(!stage.Moving && stage.Run.Typing, "fresh letter stopped movement");
            Local(KeyDownMessage, (int)Keys.Left);
            Press(Keys.Control | Keys.A);
            Require(SelectionLength == TextLength && !stage.Moving, "selection interrupted step");
            stage.ResetPage();
            TypeSample("writing");
            Select(1, 4);
            TypeSample("i");
            Require(TextLength == 4 && stage.Run.Typing && !stage.Run.Back, "replace a selection");
            Local(KeyDownMessage, (int)Keys.Delete);
            Require(TextLength == 3 && stage.Run.Back, "forward deletion");
            TypeSample("\b");
            Require(TextLength == 2 && stage.Run.Back && SelectionStart == 1, "backward deletion");
            Press(Keys.Control | Keys.A);
            TypeSample("\b");
            Require(TextLength == 0 && stage.Run.Back, "erase selection");
            stage.MoveLight(false, false, false);
            TypeSample("\b");
            Local(KeyDownMessage, (int)Keys.Delete);
            Require(!stage.Run.Back && !stage.Run.Typing, "empty deletion produced a cue");

            TypeSample("Practice stays local");
            int size = TextLength;
            foreach (bool light in new[] { true, false })
            {
                stage.Light = light;
                using (var page = new Bitmap(Width, Height))
                {
                    DrawToBitmap(page, ClientRectangle);
                    var edge = page.GetPixel(Width - 8, face.Height / 3);
                    Require(edge.ToArgb() == BackColor.ToArgb(), "native editor painted its default background");
                    int ink = 0;
                    for (int y = 0; y < face.Height; y++)
                        for (int x = 0; x < 4 * advance; x++)
                            if (page.GetPixel(x, y).ToArgb() != edge.ToArgb())
                                ink++;
                    Require(ink > 10, "text invisible");
                }
            }
            stage.Jump();
            Require(stage.Run.Armed && TextLength == size, "full charge disturbed input");
            stage.ToggleReplay();
            Require(stage.Run.ReplayActive && !Visible, "replay exposed the editor");
            stage.ToggleReplay();
            Require(TextLength == size && Visible, "lost text during replay");
            stage.Paused = true;
            Require(TextLength == 0 && !CanUndo && !Visible && !stage.Run.Live, "pause");
            stage.Paused = false;
            Require(Visible && !stage.AudioStarted && TextLength == 0, "resume");
            SelectedText = new string('a', Limit - 1);
            Press(Keys.Shift | Keys.Enter);
            Require(TextLength == Limit - 1, "line break at length limit");
            TypeSample("ab");
            Require(TextLength == Limit && stage.Run.Position == 1, "no charge beyond length limit");
            stage.ResetPage();
            Console.WriteLine("Local edits, silent movement, release, repeat, replacement, deletion, pause and length limit passed");
        }
    }
}

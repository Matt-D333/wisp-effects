// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Windows.Forms;
using Pulse = WispDesktop.Rehearsal.Pulse;

namespace WispDesktop
{
    // A normal multiline edit control. Only a pulse and a local rectangle
    // leave it. The desktop input path never supplies text to this control.
    internal sealed partial class PracticeEditor : TextBox
    {
        const int KeyDownMessage = 0x100, Character = 0x102, PrintClient = 0x318;
        const int BeginComposition = 0x10d, EndComposition = 0x10e;
        internal const int Limit = 2048;
        readonly Practice stage;
        readonly Font face = new Font("Consolas", 14);
        bool composing;
        readonly int advance;

        internal PracticeEditor(Practice stage)
        {
            this.stage = stage;
            AccessibleName = "Practice typing";
            AccessibleDescription = "Type, erase and use the arrow keys. Enter releases charge. " +
                                    "Shift plus Enter starts a new line. Escape clears your text.";
            Multiline = WordWrap = true;
            AcceptsTab = ShortcutsEnabled = false;
            BorderStyle = BorderStyle.None;
            MaxLength = Limit;
            Font = face;
            advance = TextRenderer.MeasureText("M", face, Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        internal void ResetPage()
        {
            if (!IsHandleCreated)
                return;
            Clear();
            ClearUndo();
            composing = false;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys data)
        {
            if (composing)
                return base.ProcessCmdKey(ref msg, data);
            if (data == Keys.Escape)
            {
                stage.ResetPage();
                return true;
            }
            if (data == (Keys.Control | Keys.A))
            {
                stage.StopTravel();
                SelectAll();
                return true;
            }
            if (data != Keys.Enter && data != (Keys.Shift | Keys.Enter))
                return base.ProcessCmdKey(ref msg, data);
            // Windows sets bit 30 when this press is an auto-repeat.
            if ((msg.LParam.ToInt64() & (1L << 30)) == 0)
            {
                if (data == Keys.Enter)
                    stage.Edit(Pulse.Enter, Rectangle.Empty);
                else if (TextLength - SelectionLength <= Limit - Environment.NewLine.Length)
                {
                    SelectedText = Environment.NewLine;
                    stage.Edit(Pulse.Line, Rectangle.Empty);
                }
            }
            return true;
        }

        Rectangle Cell(int index)
        {
            if (index < 0 || index >= TextLength)
                return Rectangle.Empty;
            var point = GetPositionFromCharIndex(index);
            int width = advance;
            if (index + 1 < TextLength)
            {
                var next = GetPositionFromCharIndex(index + 1);
                if (next.Y == point.Y && next.X > point.X)
                    width = Math.Min(face.Height, next.X - point.X);
            }
            return new Rectangle(point.X, point.Y, width, face.Height);
        }

        // An edit control only reports character positions, not the empty
        // cell after the last letter. Allow a wrap or a trailing line break.
        Rectangle CaretCell(int index)
        {
            if (index < TextLength || index == 0)
                return Cell(index);
            var last = Cell(index - 1);
            if (GetLineFromCharIndex(index) != GetLineFromCharIndex(index - 1))
                return new Rectangle(0, last.Bottom, advance, face.Height);
            return new Rectangle(last.Right, last.Top, advance, face.Height);
        }

        void MoveCaret(ref Message m, int key)
        {
            // Let the native editor move first. Recognise a word jump by
            // distance so there's no need to poll the physical Ctrl key.
            int before = SelectionStart;
            bool range = SelectionLength != 0;
            base.WndProc(ref m);
            int after = SelectionStart;
            if (before == after || range || SelectionLength != 0)
            {
                stage.StopTravel();
                return;
            }
            var start = CaretCell(before);
            var end = CaretCell(after);
            bool jump = start.Y == end.Y && Math.Abs(after - before) > 1;
            stage.Travel(new NavigationStep(key, jump, false), start, end);
        }

        protected override void WndProc(ref Message m)
        {
            // Let Windows install the normal edit font, brushes and caret.
            // Only take over painting for the duration of a paint request.
            const int PaintMessage = 0x0f;
            if (m.Msg == PaintMessage || m.Msg == PrintClient)
            {
                SetStyle(ControlStyles.UserPaint, true);
                try { base.WndProc(ref m); }
                finally { SetStyle(ControlStyles.UserPaint, false); }
                return;
            }
            if (m.Msg == BeginComposition || m.Msg == EndComposition)
                composing = m.Msg == BeginComposition;
            if (m.Msg == KeyDownMessage && !composing)
            {
                int key = (int)m.WParam;
                if (key >= (int)Keys.PageUp && key <= (int)Keys.Down)
                {
                    MoveCaret(ref m, key);
                    return;
                }
            }
            const int PrimaryDown = 0x201;
            if (m.Msg == BeginComposition || m.Msg == PrimaryDown)
                stage.StopTravel();
            bool back = m.Msg == Character && m.WParam == (IntPtr)Keys.Back;
            bool erase = back || (m.Msg == KeyDownMessage && m.WParam == (IntPtr)Keys.Delete);
            bool insert = m.Msg == Character && m.WParam.ToInt64() >= 32;
            if (composing || (!erase && !insert))
            {
                base.WndProc(ref m);
                return;
            }

            int before = TextLength, selected = SelectionLength;
            var cell = erase ? Cell(SelectionStart - (back && selected == 0 ? 1 : 0)) : Rectangle.Empty;
            base.WndProc(ref m);
            // Use the old position for erasing, the final position after
            // wrapping for an insertion. A selection can shrink on typing.
            if (erase && TextLength < before)
                stage.Edit(Pulse.Erase, cell);
            else if (!erase && TextLength > before - selected)
                stage.Edit(Pulse.Type, Cell(SelectionStart - 1));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Let this edit control draw its own text, selection and scroll
            // position into the same buffer as the short-lived letter effects.
            var g = e.Graphics;
            g.Clear(BackColor);
            if (TextLength == 0 && !composing)
            {
                var muted = SystemInformation.HighContrast ? ForeColor :
                    Color.FromArgb((ForeColor.R * 2 + BackColor.R) / 3, (ForeColor.G * 2 + BackColor.G) / 3,
                                   (ForeColor.B * 2 + BackColor.B) / 3);
                TextRenderer.DrawText(g, "Type here…", face, new Point(4, 0), muted,
                                      TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            else
            {
                var dc = g.GetHdc();
                try
                {
                    const int ClientAndBackground = 0x04 | 0x08;
                    var paint = Message.Create(Handle, PrintClient, dc, (IntPtr)ClientAndBackground);
                    SetStyle(ControlStyles.UserPaint, false);
                    DefWndProc(ref paint);
                }
                finally
                {
                    SetStyle(ControlStyles.UserPaint, true);
                    g.ReleaseHdc(dc);
                }
            }
            stage.PaintEdits(g);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                face.Dispose();
            base.Dispose(disposing);
        }
    }
}

// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class InteractionEffects : IDisposable
    {
        // Ask Windows for the native insertion point when there is one. Many custom
        // editors don't publish a caret. In that case stay at the user's pointer.
        [StructLayout(LayoutKind.Sequential)]
        struct FocusInfo
        {
            internal int size, flags;
            internal IntPtr active, focus, capture, owner, move, caret;
            internal Native.Rect rect;
        }

        [DllImport("user32.dll")]
        static extern bool GetGUIThreadInfo(uint id, ref FocusInfo info);
        [DllImport("user32.dll")]
        static extern bool ClientToScreen(IntPtr hwnd, ref Point point);

        // Check only the class and ES_PASSWORD style. Native inputs can
        // advertise this even when there is no visible caret.
        static bool PasswordEdit(IntPtr control)
        {
            if (control == IntPtr.Zero || (Native.GetWindowLong(control, -16) & 0x20) == 0)
                return false;
            var name = new StringBuilder(96);
            Native.GetClassName(control, name, name.Capacity);
            return name.ToString().IndexOf("edit", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static bool ProtectedInput(IntPtr front)
        {
            IntPtr unused;
            return ProtectedInput(front, out unused);
        }

        internal static bool ProtectedInput(IntPtr front, out IntPtr control)
        {
            bool password;
            return !TryField(front, out control, out password) || password;
        }

        // No stable native target is common inside the task switcher. Never
        // draw there, and never equate a failed lookup with permission.
        internal static bool TryField(IntPtr front, out IntPtr control, out bool password)
        {
            var q = new FocusInfo();
            q.size = Marshal.SizeOf(q);
            control = IntPtr.Zero;
            password = false;
            if (front == IntPtr.Zero || !GetGUIThreadInfo(0, ref q) || q.active != front)
                return false;
            control = q.focus;
            password = PasswordEdit(q.focus) || (q.focus != q.caret && PasswordEdit(q.caret));
            return true;
        }

        static Point? Caret(IntPtr front)
        {
            var q = new FocusInfo();
            q.size = Marshal.SizeOf(q);
            if (!GetGUIThreadInfo(0, ref q) || q.active != front || q.caret == IntPtr.Zero ||
                q.rect.bottom <= q.rect.top || PasswordEdit(q.caret) || PasswordEdit(q.focus))
                return null;
            Point p = new Point(q.rect.left, q.rect.top + (q.rect.bottom - q.rect.top) / 2);
            if (!ClientToScreen(q.caret, ref p) || Native.MonitorFromPoint(p, 0) == IntPtr.Zero)
                return null;
            return p;
        }

        internal static Rectangle NativeCell(IntPtr front)
        {
            bool blocked;
            return NativeCell(front, out blocked);
        }

        internal static Rectangle NativeCell(IntPtr front, out bool blocked,
                                             IntPtr expected = default(IntPtr))
        {
            blocked = false;
            var q = new FocusInfo();
            q.size = Marshal.SizeOf(q);
            if (!GetGUIThreadInfo(0, ref q) || q.active != front || q.caret == IntPtr.Zero)
                return Rectangle.Empty;
            if (PasswordEdit(q.caret) || PasswordEdit(q.focus))
            {
                blocked = true;
                return Rectangle.Empty;
            }
            if (expected != IntPtr.Zero && (q.focus != expected || q.caret != expected))
                return Rectangle.Empty;
            int height = q.rect.bottom - q.rect.top;
            if (height < 4 || height > 155)
                return Rectangle.Empty;
            Point p = new Point(q.rect.left, q.rect.top + height / 2);
            if (!ClientToScreen(q.caret, ref p))
                return Rectangle.Empty;
            Native.Rect frame;
            if (!Native.GetWindowRect(front, out frame) || p.X < frame.left || p.X >= frame.right ||
                p.Y < frame.top || p.Y >= frame.bottom)
                return Rectangle.Empty;
            var panel = Native.MonitorFromPoint(p, 0);
            return panel == IntPtr.Zero
                       ? Rectangle.Empty
                       : LetterEffects.Cell(p, height, q.rect.right - q.rect.left, Native.Scale(panel));
        }

        // Compute the cursor segment's intersection with the *shared* screen edge.
        // dir is a clockwise quarter turn from travel to the right.
        internal static bool Crossing(Rectangle a, Rectangle b, Point from, Point to, out Point at,
                                      out int dir)
        {
            at = Point.Empty;
            dir = 0;
            if (!a.Contains(from) || !b.Contains(to))
                return false;
            bool across = a.Right == b.Left || a.Left == b.Right;
            if (!across && a.Bottom != b.Top && a.Top != b.Bottom)
                return false;
            int lo = across ? Math.Max(a.Top, b.Top) : Math.Max(a.Left, b.Left);
            int hi = across ? Math.Min(a.Bottom, b.Bottom) : Math.Min(a.Right, b.Right);
            if (hi <= lo)
                return false;
            int seam = across ? Math.Max(a.Left, b.Left) : Math.Max(a.Top, b.Top);
            double dx = to.X - from.X, dy = to.Y - from.Y;
            double t = across ? (seam - from.X) / dx : (seam - from.Y) / dy;
            int pos = (int)Math.Round(across ? from.Y + t * dy : from.X + t * dx);
            pos = Math.Max(lo, Math.Min(hi - 1, pos));
            dir = across ? (dx > 0 ? 0 : 2) : (dy > 0 ? 1 : 3);
            at = across ? new Point(seam, pos) : new Point(pos, seam);
            return true;
        }

        readonly Chords chords;
        readonly ScrollMotion scrollMotion = new ScrollMotion();
        internal readonly ToolStripMenuItem copyPaste, undo, save, switchApps, scroll, crossDisplays, deletions;

        internal void ConfigurePad(Buttons mouse, ToolStripMenuItem caretMovement = null)
        {
            Action refreshPad = delegate
            {
                mouse.SetPad(scroll.Checked || (caretMovement != null && caretMovement.Checked));
            };
            refreshPad();
            if (caretMovement != null)
                caretMovement.CheckedChanged += delegate
                {
                    refreshPad();
                };
            scroll.CheckedChanged += delegate
            {
                refreshPad();
                scrollMotion.Reset();
                mouse.TakeScroll();
                foreach (var f in live)
                    if (f.kind == GestureKind.Scroll)
                        f.Stop();
            };
        }

        internal bool Erasing { get; private set; }
        internal bool Blocked { get; private set; }
        internal bool Strong;
        internal bool HearErase;
        internal ToolStripMenuItem[] Effects
        {
            get {
                return new[] { copyPaste, undo, save, switchApps, scroll, crossDisplays, deletions };
            }
        }
        bool tourPending;
        internal readonly ToolStripMenuItem Previews;
        readonly ToolStripMenuItem one;

        internal InteractionEffects(ContextMenuStrip menu, Preferences prefs, Action resume, Func<int, short> keys = null)
        {
            chords = new Chords(keys);
            art = GestureClips.Shared;
            live = new[] { new Flash(art, 1), new Flash(art, 2), new Flash(art, 3) };
            crystal = new Flash(art, 4);
            // Keep the original preference keys stable when the labels evolve.
            copyPaste = prefs.Option(menu, "Arcane transfer    Ctrl+C / V", true);
            undo = prefs.Option(menu, "Time reversal    Ctrl+Z", true);
            save = prefs.Option(menu, "Golden seal    Ctrl+S", true);
            switchApps = prefs.Option(menu, "Teleport    Alt+Tab", true);
            scroll = prefs.Option(menu, "Meteor shower    Scroll", true);
            crossDisplays = prefs.Option(menu, "Portals    Cross monitors", true);
            deletions = prefs.Option(menu, "Backspace sparks", true);
            Previews = new ToolStripMenuItem("Preview on desktop");
            menu.Items.Add(Previews);
            var tourItem = new ToolStripMenuItem("All seven actions", null, delegate {
                if (resume != null)
                    resume();
                tourPending = true;
            });
            Previews.DropDownItems.Add(tourItem);
            one = new ToolStripMenuItem("One action");
            Previews.DropDownItems.Add(one);
            var items = Effects;
            for (int i = 0; i < items.Length; i++)
            {
                int start = i == 0 ? 1 : i + 2;
                one.DropDownItems.Add(items[i].Text, null, delegate {
                    if (resume != null)
                        resume();
                    selected = start;
                });
            }
            Describe(Themes.Current);
        }

        internal void Describe(Theme style)
        {
            var entries = Effects;
            var scenes = new[] { Effect.CopyPaste, Effect.Undo, Effect.Save, Effect.SwitchApps,
                                 Effect.Scroll, Effect.CrossDisplays, Effect.Letters };
            string[] actions = { "Ctrl+C / Ctrl+V", "Ctrl+Z", "Ctrl+S", "Alt+Tab", "", "", "" };
            for (int i = 0; i < entries.Length; i++)
            {
                var item = entries[i];
                int preview = (int)scenes[i];
                item.Text = item == deletions ? EffectNames.Deletions : EffectPreview.ById[preview].Name;
                item.ShowShortcutKeys = actions[i].Length > 0;
                item.ShortcutKeyDisplayString = actions[i];
                item.ToolTipText = style.Titles[preview] + "   " + style.Notes[preview];
                one.DropDownItems[i].Text = item.Text;
            }
        }

        int selected, limit;
        int Enabled
        {
            get {
                return (copyPaste.Checked ? Chords.Copy | Chords.Paste : 0) |
                       (undo.Checked ? Chords.Undo : 0) | (save.Checked ? Chords.Save : 0) |
                       (switchApps.Checked ? Chords.Switch : 0) | (deletions.Checked || HearErase ? Chords.Erase : 0);
            }
        }

        // Tiny, non-activating layers are pooled. Reuse the oldest slot in a storm.
        sealed class Flash : IDisposable
        {
            internal readonly Layer panel;
            readonly GestureClips art;
            internal double birth, span;
            internal Point center;
            internal float scale;
            internal GestureKind kind;
            internal int dir;
            internal bool mirror;
            int lastFrame = -1;
            Point lastCenter;
            float lastDpi;
            bool lastSubtle;

            internal Flash(GestureClips book, int i)
            {
                art = book;
                panel = new Layer("Wisp Everyday " + i);
            }

            internal void Stop()
            {
                span = 0;
                lastFrame = -1;
                panel.Hide();
            }

            internal void Start(GestureKind action, Point pt, float dpi, double now, int direction,
                                bool reflection = false)
            {
                if (panel.Displayed)
                    panel.Hide();
                birth = now;
                kind = action;
                center = pt;
                scale = dpi;
                dir = direction;
                mirror = reflection;
                span = GestureClips.Duration(action);
                lastFrame = -1;
            }

            internal void Render(double t, bool subtle)
            {
                if (span == 0 || t < birth)
                    return;
                double u = (t - birth) / span;
                if (u >= 1)
                {
                    Stop();
                    return;
                }
                int frame = art.Nearest(kind, u);
                if (frame == lastFrame && center == lastCenter && scale == lastDpi && subtle == lastSubtle)
                    return;
                art.Display(panel, kind, frame, dir, mirror, center, scale, subtle);
                lastFrame = frame;
                lastCenter = center;
                lastDpi = scale;
                lastSubtle = subtle;
            }

            public void Dispose()
            {
                panel.Dispose();
            }
        }

        readonly GestureClips art;
        readonly Flash[] live;
        readonly Flash crystal;
        PanelMetric screen;
        Point mouse;
        double last, refresh, lastCrossing = -1, nextDemo;
        int demo;
        double switchDue = -1;
        bool active, tracking;
        readonly EditAndSwitchOverlays overlays = new EditAndSwitchOverlays();
        // Sample only the foreground editor, after the application's edit. Geometry
        // is transient. Nothing here decodes keyboard packets or asks for text.
        readonly CaretLocator locator = new CaretLocator();
        IntPtr erasingIn;
        double lookup = -1, lastPress = -1, lastEmission = -1, expires, again, backoff;
        int misses;
        bool writing;
        internal Rectangle LatestLetter
        {
            get {
                return previousCell;
            }
        }
        Rectangle previousCell;

        void CancelEdits()
        {
            locator.Cancel();
            overlays.EndEdits();
            erasingIn = IntPtr.Zero;
            lookup = lastPress = lastEmission = -1;
            previousCell = Rectangle.Empty;
            misses = 0;
            backoff = again = 0;
        }

        void Emit(Rectangle cell, double now)
        {
            if (cell.IsEmpty)
                return;
            if (writing)
                cell.X -= cell.Width;
            bool changed = previousCell.IsEmpty || Math.Abs(previousCell.X - cell.X) > 1 ||
                           Math.Abs(previousCell.Y - cell.Y) > 2;
            // Delete removes the next letter without moving the caret. Only a fresh
            // erase pulse may reuse the cell, never a second lookup for the same pulse.
            if (!changed && (writing || lastPress <= lastEmission))
                return;
            // Fill a gap left by a fast burst. Never bridge a word jump or line wrap.
            if (!previousCell.IsEmpty && now - lastEmission < .155 &&
                Math.Abs(previousCell.Y - cell.Y) < cell.Height * .37)
            {
                int distance = previousCell.X - cell.X;
                int advance = writing ? -distance : distance;
                if (advance > 1.68 * cell.Width && advance < cell.Width * 4.65 &&
                    Math.Abs(previousCell.Width - cell.Width) <= 1)
                {
                    int n = Math.Min(4, (int)Math.Round((double)advance / cell.Width));
                    for (int k = n - 1; k > 0; k--)
                    {
                        var part = cell;
                        part.X += (int)Math.Round((double)distance * k / n);
                        overlays.ShowEdit(part, now - k * .012, writing);
                    }
                }
            }
            overlays.ShowEdit(cell, now, writing);
            previousCell = cell;
            lastEmission = now;
        }

        void TrackEdits(IntPtr focus, double t, bool pressed, bool held, bool inkOn, bool pulse)
        {
            bool eraseNow = deletions.Checked && (pressed || held);
            bool typeNow = inkOn && pulse && !pressed && !held;
            bool request = eraseNow || typeNow;
            if (erasingIn != IntPtr.Zero && (focus != erasingIn || !(writing ? inkOn : deletions.Checked)))
                CancelEdits();
            if (request)
            {
                if (erasingIn == IntPtr.Zero || writing != typeNow)
                {
                    locator.Cancel();
                    previousCell = Rectangle.Empty;
                    writing = typeNow;
                    erasingIn = focus;
                    backoff = 0;
                    misses = 0;
                    again = 0;
                    lookup = -1;
                }
                if (typeNow || pressed || lastPress < 0)
                {
                    lastPress = t;
                    if (lookup < 0)
                        lookup = t + .010;
                }
                expires = t + .174;
            }
            if (erasingIn == IntPtr.Zero)
                return;
            var r = locator.Take(focus, t);
            if (r != null && t <= expires)
            {
                if (r.blocked)
                {
                    Blocked = true;
                    CancelEdits();
                    return;
                }
                if (!r.cell.IsEmpty)
                {
                    misses = 0;
                    Emit(r.cell, t);
                }
                else if (++misses >= 2)
                {
                    // Back off when a custom app doesn't expose an insertion point.
                    backoff = t + .40;
                    misses = 0;
                }
            }
            if (t > expires)
            {
                if (!overlays.ShowingEdits)
                    CancelEdits();
                return;
            }
            if (held && lookup < 0)
                lookup = t;
            if (lookup < 0 || t < lookup || t < again || t < backoff || locator.Pending)
                return;
            bool blockedField;
            Rectangle cell = NativeCell(focus, out blockedField);
            if (blockedField)
            {
                Blocked = true;
                CancelEdits();
                return;
            }
            bool native = !cell.IsEmpty;
            if (native)
            {
                Emit(cell, t);
            }
            else if (!locator.Request(focus, t, writing))
                return;
            again = t + (native ? .013 : .035);
            // Allow for a delayed redraw after a pulse.
            lookup = held ? t + (native ? .021 : .04) : t - lastPress < .045 ? t + .053 : -1;
        }

        internal bool Busy
        {
            get {
                return active || demo != 0 || overlays.Busy || erasingIn != IntPtr.Zero || switchDue >= 0 ||
                       chords.Switching;
            }
        }

        internal bool Pulse()
        {
            if (!tracking)
                return false;
            bool held = chords.Deleting;
            chords.Poll(Enabled);
            return held || chords.Deleting;
        }

        internal bool AppSwitchEnabled
        {
            get {
                return switchApps.Checked;
            }
        }
        internal bool Switching
        {
            get {
                return chords.Switching;
            }
        }
        internal Accent SoundCue { get; private set; }

        internal void Collect(ref InputFrame input)
        {
            int enabled = Enabled;
            chords.Poll(enabled);
            // Shortcut polling can be active without the typing listener.
            if (enabled != 0 && !chords.Switching && chords.TabDown)
                input.navigation = true;
            input.commands = chords.Take();
            input.deleting = chords.Deleting;
        }

        internal bool RedirectedPointer(bool clickWaiting, bool scrollWaiting)
        {
            // With all keyboard effects off, only check Tab for an outstanding pointer effect.
            return (clickWaiting || (scrollWaiting && scroll.Checked)) && Enabled == 0 && chords.TabDown;
        }

        internal void ApplySwitches(ref InputFrame input)
        {
            int enabled = Enabled;
            input.commands &= enabled;
            input.deleting &= (enabled & Chords.Erase) != 0;
        }

        internal void DiscardPending()
        {
            chords.Clear(sampled: true);
            selected = 0;
            tourPending = false;
        }

        internal void Stop(bool sampled = false)
        {
            SoundCue = Accent.None;
            Erasing = Blocked = false;
            foreach (var x in live)
                x.Stop();
            overlays.Stop();
            switchDue = -1;
            CancelEdits();
            crystal.Stop();
            chords.Clear(sampled);
            scrollMotion.Reset();
            active = tracking = false;
            screen = new PanelMetric();
            demo = 0;
        }

        void Cast(GestureKind kind, Point at, float dpi, double t, int dir)
        {
            Flash free = null, oldest = live[0], rainSlot = null;
            foreach (var x in live)
            {
                if (x.span == 0 || t >= x.birth + x.span)
                {
                    if (free == null)
                        free = x;
                    continue;
                }
                if (x.birth + x.span < oldest.birth + oldest.span)
                    oldest = x;
                if (x.kind == GestureKind.Scroll)
                    rainSlot = x;
            }
            // Reuse one layer for the entire scroll stream. A shortcut can always
            // displace it, but scroll lightning never displaces a shortcut.
            if (kind == GestureKind.Scroll && rainSlot == null && free == null)
                return;
            Flash slot = kind == GestureKind.Scroll ? rainSlot ?? free : free ?? rainSlot ?? oldest;
            // A 180 degree turn plus an X reflection is a vertical flip.
            // The branches keep the same positions when the scroll reverses.
            slot.Start(kind, at, dpi, t, dir, kind == GestureKind.Scroll && dir < 0);
        }

        static Point Middle(Rectangle b)
        {
            return new Point(b.Left + b.Width / 2, b.Top + b.Height / 2);
        }

        static float Dpi(Point p, PanelMetric screen)
        {
            return screen.bounds.Contains(p) ? screen.scale : Native.Scale(Native.MonitorFromPoint(p, 2));
        }

        static readonly GestureKind[] tour = { GestureKind.Copy, GestureKind.Paste,   GestureKind.Undo, GestureKind.Save,
                                        GestureKind.SwitchApps,   GestureKind.Scroll, GestureKind.CrossDisplays,   GestureKind.CopyHold };

        internal static double DemoSpacing(GestureKind kind)
        {
            return kind == GestureKind.Copy  ? 1.21
                   : kind == GestureKind.SwitchApps  ? .47
                   : kind == GestureKind.CopyHold ? .55
                                        : GestureClips.Duration(kind) + .12;
        }

        void Preview(double t)
        {
            bool all = tourPending;
            tourPending = false;
            if (all || selected != 0)
            {
                demo = all ? 1 : selected;
                limit = all ? tour.Length : Math.Max(2, selected);
                selected = 0;
                nextDemo = t;
                crystal.Stop();
                overlays.Stop();
                foreach (Flash x in live)
                    x.Stop();
            }
            if (demo == 0 || t < nextDemo)
                return;
            GestureKind kind = tour[demo - 1];
            Point p = Middle(screen.work);
            if (kind == GestureKind.Copy)
            {
                p.X -= (int)(68 * screen.scale);
                crystal.Start(GestureKind.CopyHold, p, screen.scale, t + .48, 0);
            }
            if (kind == GestureKind.Paste)
            {
                crystal.Stop();
                p.X += (int)(68 * screen.scale);
            }
            if (kind == GestureKind.SwitchApps)
                overlays.ShowAppSwitch(screen, t);
            else if (kind == GestureKind.CopyHold)
                overlays.Example(p, screen.scale, t);
            else
                Cast(kind, p, screen.scale, t, kind == GestureKind.Scroll ? 1 : 0);
            nextDemo = t + DemoSpacing(kind);
            if (++demo > limit)
                demo = 0;
        }

        internal void Step(double t, Point pt, bool visible, IntPtr display, IntPtr focus, InputFrame input,
                           bool subtle, Field field, bool inkOn)
        {
            SoundCue = Accent.None;
            Erasing = Blocked = false;
            if (focus == IntPtr.Zero || (tracking && t - last > .3))
                Stop();
            if (focus == IntPtr.Zero)
                return;
            int commands = input.commands, delta = input.wheel;
            bool inkPulse = input.ink && !input.enter;
            bool changed = display != screen.display;
            if (changed || t >= refresh)
            {
                var m = PanelMetric.Measure(display);
                if (m.scale <= 0)
                {
                    Stop();
                    return;
                }
                if (changed && tracking && visible && crossDisplays.Checked && t - lastCrossing > .25 && t - last < .14)
                {
                    Point at;
                    int dir;
                    if (Crossing(screen.bounds, m.bounds, mouse, pt, out at, out dir))
                    {
                        Cast(GestureKind.CrossDisplays, at, Math.Min(m.scale, screen.scale), t, dir);
                        lastCrossing = t;
                        SoundCue = Accent.CrossDisplays;
                    }
                }
                screen = m;
                refresh = t + 2;
            }
            mouse = pt;
            last = t;
            tracking = true;
            Erasing = (deletions.Checked || HearErase) && ((commands & Chords.Erase) != 0 || input.deleting);
            float scale = screen.scale * (Strong && !subtle ? 1.12f : 1f);
            if ((commands & Chords.Copy) != 0)
            {
                SoundCue = Accent.Copy;
                Cast(GestureKind.Copy, pt, scale, t, 0);
                crystal.Start(GestureKind.CopyHold, pt, scale, t + .401, 0);
            }
            if ((commands & Chords.Paste) != 0)
            {
                crystal.Stop();
                var target = Caret(focus) ?? pt;
                SoundCue = Accent.Paste;
                Cast(GestureKind.Paste, target, Dpi(target, screen), t, 0);
            }
            if ((commands & Chords.Undo) != 0)
            {
                SoundCue = Accent.Undo;
                field.UndoTrail(pt, scale, t);
                Cast(GestureKind.Undo, pt, scale, t, 0);
            }
            if ((commands & Chords.Save) != 0)
            {
                SoundCue = Accent.Save;
                Cast(GestureKind.Save, pt, scale, t, 0);
            }
            if ((commands & Chords.Switch) != 0)
                switchDue = t + .018;
            if (switchDue >= 0 && t >= switchDue)
            {
                if (t - switchDue < .12 && switchApps.Checked && !chords.Switching)
                {
                    SoundCue = Accent.SwitchApps;
                    overlays.ShowAppSwitch(PanelMetric.Measure(Native.MonitorFromWindow(focus, 2)), t);
                }
                switchDue = -1;
            }
            TrackEdits(focus, t, input.ErasePulse, input.deleting, inkOn, inkPulse && commands == 0);
            int scrollDirection = scroll.Checked ? scrollMotion.Add(delta, t) : 0;
            if (scrollDirection != 0)
            {
                if (SoundCue == Accent.None)
                    SoundCue = Accent.Scroll;
                Cast(GestureKind.Scroll, pt, scale, t, scrollDirection);
            }
            else if (delta != 0 && scroll.Checked)
            {
                // A moving pointer can leave the original scroll layer behind.
                // Follow only while fresh scroll input is arriving.
                foreach (var f in live)
                    if (f.kind == GestureKind.Scroll && f.span > 0)
                    {
                        f.center = pt;
                        f.scale = scale;
                    }
            }
            Preview(t);
            overlays.Render(t, subtle);
            active = false;
            foreach (var x in live)
            {
                x.Render(t, subtle);
                active |= x.span > 0;
            }
            if (crystal.span > 0)
            {
                if (demo == 2)
                {
                    var origin = Middle(screen.work);
                    double v = Math.Min(1, Math.Max(0, (t - crystal.birth) / .73));
                    v = v * v * (3 - 2 * v);
                    origin.X += (int)(scale * (-83 + 136 * v));
                    origin.Y += (int)((16 - 29 * Math.Sin(Math.PI * v)) * scale);
                    crystal.center = origin;
                }
                else
                    crystal.center = pt;
                crystal.scale = scale;
                crystal.Render(t, subtle);
                active |= crystal.span > 0;
            }
        }

        public void Dispose()
        {
            locator.Cancel();
            overlays.Dispose();
            crystal.Dispose();
            foreach (var x in live)
                x.Dispose();
        }
    }
}

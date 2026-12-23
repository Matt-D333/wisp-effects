// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace WispDesktop
{
    internal sealed partial class TrayApp : ApplicationContext
    {
        readonly InteractionEffects interactions;

        readonly TaskInlay inlay = new TaskInlay();
        readonly ToolStripMenuItem taskbarArtwork;
        readonly VitalHud vitals = new VitalHud();
        readonly ToolStripMenuItem pinned, atTop;

        readonly Rhythm rhythm;
        readonly ChargeDisplay chargeDisplay = new ChargeDisplay();

        readonly ToolStripMenuItem chargeWhileTyping, newLetters, releaseOnEnter;

        bool launchRelease;
        bool launchTyping;
        readonly FocusRules focusRules;
        bool quiet = true;

        readonly FieldGuard privacy;
        IntPtr approvedWindow;
        uint approvedProcess;
        bool protectedField;
        double showArrivalUntil = -1;
        IntPtr departure;
        bool MayRender
        {
            get {
                return !pause.Checked && !quiet && !inspecting;
            }
        }
        double removalRetry;
        bool PendingRemoval
        {
            get {
                return rhythm.RemovalPending || buttons.RemovalPending;
            }
        }

        void RetryListeners(double now)
        {
            if (!PendingRemoval || now < removalRetry)
                return;
            removalRetry = now + 1;
            rhythm.RetryRemoval();
            buttons.RetryRemoval();
        }

        void Listen()
        {
            privacy.Clear();
            caretTracker.Clear();
            selection.Clear();
            rhythm.follow = caretMovement.Checked && !quiet && !pause.Checked && !inspecting;
            departure = IntPtr.Zero;
            showArrivalUntil = -1;
            releaseOnEnter.Enabled = chargeWhileTyping.Checked;
            buttons.Listen(!quiet && !pause.Checked && !inspecting);
            if (quiet || inspecting || pause.Checked)
            {
                rhythm.armed = rhythm.glints = false;
                rhythm.Listen(false);
                return;
            }
            bool on = chargeWhileTyping.Checked && !pause.Checked;
            rhythm.armed = on && releaseOnEnter.Checked;
            if (!on)
                chargeDisplay.Stop();
            rhythm.glints =
                (newLetters.Checked || (on && options.sound.Checked && options.keys.Checked)) && !pause.Checked;
            bool need = on || rhythm.glints || rhythm.follow;
            if (!rhythm.Listen(need) && need)
            {
                if (caretMovement.Checked)
                    caretMovement.Checked = false;
                if (newLetters.Checked)
                    newLetters.Checked = false;
                chargeWhileTyping.Checked = false;
                tray.ShowBalloonTip(3000, "Wisp", "Typing rhythm unavailable. Mouse effects remain active.",
                                    ToolTipIcon.Warning);
            }
        }

        readonly Preferences prefs;
        readonly ToolStripMenuItem dragTrail, textSelection, caretMovement;
        readonly DesktopNavigation caretTracker = new DesktopNavigation();
        readonly SelectionGlow selection = new SelectionGlow();
        readonly Field field = new Field();
        readonly Buttons buttons;
        PanelMetric metrics;
        double refreshMetrics = -1;
        readonly Layer layer = new Layer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly ToolStripMenuItem pointerTrail, clicks, varyClicks, light, pause;

        bool sample = true;
        string state = "";
        readonly Icon badge;
        double last, checkedAt = -1;
        bool prior, cleaned;
        IntPtr screen, front;
        Point mouse;
        float zoom = 1;
        Native.Cursor pointer;

        ToolStripMenuItem Check(string title, bool value)
        {
            ToolStripMenuItem item =
                title == "Pause effects" ? new ToolStripMenuItem(title) : prefs.Option(menu, title, value);
            if (title == "Pause effects")
            {
                item.CheckOnClick = true;
                menu.Items.Add(item);
            }
            item.CheckedChanged += delegate
            {
                Clear();
            };
            return item;
        }

        internal TrayApp(string preferencesPath, Rhythm keyboard = null, Buttons pointerInput = null,
                         FieldGuard guard = null)
        {
            rhythm = keyboard ?? new Rhythm();
            buttons = pointerInput ?? new Buttons(false);
            privacy = guard ?? new FieldGuard();
            badge = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            menu.ShowCheckMargin = true;
            menu.ShowImageMargin = false;
            var replay = new ToolStripMenuItem("Spellbook…", null, delegate { ShowControls(true); }) {
                ShortcutKeyDisplayString = "v" + Application.ProductVersion, ShowShortcutKeys = true,
                ToolTipText = "See all 13 offline replays and how to cast them."
            };
            prefs = new Preferences(tray, preferencesPath);
            if (prefs.Loaded)
            {
                prefs.LoadColours();
                Themes.Use(prefs.Theme);
            }
            var monitor = new ToolStripMenuItem("Performance HUD");
            var views = new ToolStripDropDownMenu { ShowImageMargin = false, ShowCheckMargin = true };
            monitor.DropDown = views;
            // Show the HUD only on request. Remember its corner between sessions.
            pinned = new ToolStripMenuItem("Show HUD") { CheckOnClick = true };
            pinned.ToolTipText = "Show the performance panel until you hide it or quit Wisp.";
            views.Items.Add(pinned);
            var peek = views.Items.Add("Show for 15 seconds", null,
                                       delegate { vitals.Peek(clock.Elapsed.TotalSeconds); });
            peek.Enabled = !pinned.Checked;
            pinned.CheckedChanged += delegate
            {
                peek.Enabled = !pinned.Checked;
                vitals.CancelPeek();
            };
            atTop = prefs.Option(views, "Move to top right", false);
            atTop.CheckedChanged += delegate
            {
                vitals.Hide();
            };
            views.Items.Add(new ToolStripSeparator());
            views.Items.Add(new ToolStripMenuItem("System    CPU, RAM and GPU \u00b0C") { Enabled = false });
            views.Items.Add(new ToolStripMenuItem("Wisp     CPU and resident RAM") { Enabled = false });
            // These legacy strings are keys in saved preferences. EffectGroups sets the visible labels.
            pointerTrail = Check("Stardust trail", true);
            dragTrail = Check("Drag threads", true);
            textSelection = Check("Selection shimmer", true);
            caretMovement = Check("Silent text navigation", true);
            caretMovement.Text = "Caret movement (arrows)";
            caretMovement.ToolTipText = "Follow the text cursor with arrows. Windows Terminal supports " +
                                  "Left/Right and Ctrl+Left/Right. Page Up and Page Down light the edge. " +
                                  "Navigation is silent.";
            textSelection.Enabled = dragTrail.Checked;
            dragTrail.CheckedChanged += delegate
            {
                textSelection.Enabled = dragTrail.Checked;
            };
            clicks = Check("Click wisps", true);
            varyClicks = Check("Vary click wisps", true);
            varyClicks.Enabled = clicks.Checked;
            clicks.CheckedChanged += delegate
            {
                varyClicks.Enabled = clicks.Checked;
            };

            taskbarArtwork = Check("Celestial taskbar", true);
            chargeWhileTyping = Check("Typing aurora", true);
            newLetters = Check("Typing glints", true);
            releaseOnEnter = Check("Enter casts Starfall", true);
            interactions = new InteractionEffects(menu, prefs, null, rhythm.Read);
            interactions.ConfigurePad(buttons, caretMovement);
            rhythm.shortcutPulse = interactions.Pulse;
            light = Check("Subtle mode", false);
            options = new EffectSettings(menu, prefs, light, Clear);
            options.sound.CheckedChanged += delegate
            {
                Listen();
            };
            options.keys.CheckedChanged += delegate
            {
                Listen();
            };
            focusRules = new FocusRules(menu, prefs, Clear);
            pause = Check("Pause effects", false);
            pause.CheckedChanged += delegate
            {
                if (!pause.Checked)
                    pauseUntil = DateTime.MinValue;
                Describe();
            };
            ArrangeMenu(replay, monitor);
            tray.Icon = badge;
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object o, MouseEventArgs a)
            {
                if (a.Button == MouseButtons.Left)
                    pause.Checked = !pause.Checked;
            };
            Describe();
            chargeWhileTyping.CheckedChanged += delegate
            {
                Listen();
            };
            caretMovement.CheckedChanged += delegate
            {
                Listen();
            };
            newLetters.CheckedChanged += delegate
            {
                Listen();
            };
            releaseOnEnter.CheckedChanged += delegate
            {
                Listen();
            };
            pause.CheckedChanged += delegate
            {
                Listen();
                if (pause.Checked)
                {
                    options.Stop();
                    if (controls != null)
                        controls.Hush();
                    Clear();
                    vitals.CancelPeek();
                    inlay.Step(clock.Elapsed.TotalSeconds, false, false);
                    interactions.Stop();
                    interactions.DiscardPending();
                    chargeDisplay.Stop();
                    sample = launchTyping = launchRelease = false;
                }
            };
            pause.CheckedChanged += delegate
            {
                Describe();
                prefs.SavePause(pause.Checked, pauseUntil);
            };
            var savedPause = prefs.PauseUntil;
            if (savedPause > DateTime.UtcNow)
            {
                pauseUntil = savedPause == DateTime.MaxValue ? DateTime.MinValue : savedPause;
                pause.Checked = true;
            }
            else if (savedPause != DateTime.MinValue)
                prefs.SavePause(false, DateTime.MinValue);
            timer.Interval = 15;
            timer.Tick += Tick;
            releaseOnEnter.Enabled = chargeWhileTyping.Checked;
        }

        // Construction is inert. Only start observing after the user accepts.
        internal bool Start()
        {
            if (!prefs.Loaded)
                return false;
            quiet = focusRules.Check(Native.GetForegroundWindow(), clock.Elapsed.TotalSeconds);
            if (quiet)
                sample = false;
            Listen();
            tray.Visible = true;
            timer.Start();
            return true;
        }

        internal static ProcessStartInfo BookLink(string root)
        {
            string path = Path.Combine(root, "Spellbook.html");
            return new ProcessStartInfo(path) { UseShellExecute = true,
                                                WorkingDirectory = Path.GetDirectoryName(path) };
        }

        void OpenBook()
        {
            try
            {
                var info = BookLink(AppDomain.CurrentDomain.BaseDirectory);
                if (!File.Exists(info.FileName))
                    throw new FileNotFoundException();
                using (Process browser = Process.Start(info)) {}
            }
            catch (Exception)
            {
                tray.ShowBalloonTip(4000, "Wisp Spellbook",
                                    Installation.Current.Packaged
                                        ? "Could not open the offline guide. Try the Spellbook tab in Studio."
                                        : "Could not open the guide. Keep Spellbook.html next to Wisp.exe after " +
                                              "extracting the ZIP.",
                                    ToolTipIcon.Info);
            }
        }

        void Report(string next)
        {
            if (PendingRemoval)
                next = (pause.Checked ? "Paused" : "Input disabled") + " | Retrying listener removal";
            if (state == next)
                return;
            state = next;
            tray.Text = "Wisp | " + state;
        }

        void Describe()
        {
            Report(pause.Checked ? "Paused | Click to resume" : "Click to pause | Right-click for options");
        }

        void Burst(Point center, double t)
        {
            // Visible feedback at startup or during Show sample. No synthetic input.
            if (pointerTrail.Checked)
            {
                Point prev = new Point(center.X - (int)(96 * zoom), center.Y);
                for (int j = 1; j <= 24; j++)
                {
                    double f = j / 24.0;
                    Point p = new Point(center.X + (int)((f - 1) * 96 * zoom),
                                        center.Y - (int)(Math.Sin(Math.PI * f) * 26 * zoom));
                    field.Stroke(prev, p, zoom, t - .08 * (1 - f), .003, options.Whisper);
                    prev = p;
                }
            }
            if (clicks.Checked)
                field.Click(center, zoom, t, options.Whisper, varyClicks.Checked);
        }

        void Clear()
        {
            Clear(false);
        }

        void Clear(bool pointerOnly)
        {
            if (!pointerOnly)
                caretTracker.Clear();
            layer.Hide();
            field.Reset();
            if (!pointerOnly || !selection.Keyboard)
                selection.Clear();
            buttons.Discard();
            prior = false;
            checkedAt = -1;
        }

        // The taskbar decoration contains no input and can stay through a routine focus check.
        void Conceal(double tick, bool discard, bool keepInlay = false)
        {
            if (discard && caretMovement.Checked)
                rhythm.InhibitDirection();
            if (discard)
                options.Stop();
            else
                options.Mute();
            if (!keepInlay || !taskbarArtwork.Checked)
                inlay.Step(tick, false, false);
            vitals.Hide();
            interactions.Stop(sampled: !discard && approvedWindow != IntPtr.Zero);
            if (discard)
            {
                departure = IntPtr.Zero;
                showArrivalUntil = -1;
                interactions.DiscardPending();
                sample = launchTyping = launchRelease = false;
                chargeDisplay.Stop();
                vitals.CancelPeek();
            }
            else
                chargeDisplay.Transit(tick);
            Clear();
        }

        void LeaveWindow(double tick, bool hard, bool keepInlay = false)
        {
            privacy.Clear();
            approvedWindow = IntPtr.Zero;
            approvedProcess = 0;
            rhythm.Transfer();
            Conceal(tick, hard, keepInlay);
        }

        // Discard pending input and reactive drawings on departure. The one
        // optional rift represents a freshly approved destination, never input
        // replayed from the window we have left.
        bool Destination(IntPtr top, double t, bool suppress, bool switching)
        {
            if (pause.Checked || inspecting)
                return false;
            if (top != IntPtr.Zero && suppress && !switching)
            {
                if (!quiet)
                {
                    quiet = true;
                    Listen();
                    LeaveWindow(t, true);
                }
                options.Stop();
                interactions.DiscardPending();
                Report(focusRules.Reason);
                timer.Interval = 92;
                return false;
            }
            // Windows can recycle both the foreground and its child handle between ticks.
            bool reused = top != IntPtr.Zero && top == approvedWindow && approvedProcess != focusRules.OwnerId;
            if (top == IntPtr.Zero || switching || top != approvedWindow || reused)
            {
                if (!reused && approvedWindow != IntPtr.Zero && !protectedField && !quiet &&
                    (interactions.Switching || switching || rhythm.SwitchChord))
                {
                    departure = approvedWindow;
                    showArrivalUntil = t + .58;
                }
                if (switching && departure != IntPtr.Zero)
                    showArrivalUntil = t + .58;
                LeaveWindow(t, reused, keepInlay: top != IntPtr.Zero && !switching);
                if (top == IntPtr.Zero || switching)
                {
                    timer.Interval = 24;
                    return false;
                }
                approvedWindow = top;
                approvedProcess = focusRules.OwnerId;
            }
            if (quiet)
            {
                quiet = false;
                Listen();
            }
            return true;
        }

        bool Approve(IntPtr top, IntPtr child, bool password, double t, ref InputFrame input)
        {
            if (!MayRender || top != approvedWindow || top == IntPtr.Zero)
            {
                input = new InputFrame();
                privacy.Clear();
                Conceal(t, true);
                return false;
            }
            if (!password && !input.primary && !input.navigation &&
                interactions.RedirectedPointer(privacy.PendingClick && (clicks.Checked || dragTrail.Checked),
                                       privacy.PendingScroll))
                input.navigation = true;
            if (caretMovement.Checked)
            {
                if (input.navigation || input.primary || password || privacy.Changed(top, child))
                    rhythm.InhibitDirection();
                if (privacy.Changed(top, child))
                {
                    selection.Clear();
                    caretTracker.Clear();
                }
                // Tab, clicks, scrolls and edits invalidate even an in-flight
                // navigation step, before approval of the new input.
                if (input.InterruptsTravel ||
                    (input.step.Valid && (!input.step.Extend || !selection.Keyboard)))
                    selection.Clear();
                else if (input.step.Valid && input.step.Extend)
                    selection.AwaitExtension(t);
                caretTracker.Stamp(ref input, t);
            }
            else
            {
                if (input.Any)
                    selection.Clear();
                input.step = new NavigationStep();
            }
            bool active = chargeDisplay.Busy || interactions.Busy || options.SoundPreview || launchTyping || launchRelease ||
                          sample || caretTracker.Active || selection.Active || field.Active || pinned.Checked;
            bool wasPointerOnly = privacy.PointerOnly;
            var status = privacy.Check(top, child, password, t, active, ref input);
            protectedField = status == FieldGuard.Status.Protected;
            if (caretMovement.Checked && status == FieldGuard.Status.PointerOnly)
                rhythm.InhibitDirection();
            if (status == FieldGuard.Status.PointerOnly)
            {
                if (!wasPointerOnly || sample || launchTyping || launchRelease || options.SoundPreview)
                    Conceal(t, true, keepInlay: true);
                interactions.DiscardPending();
                return true;
            }
            if (status != FieldGuard.Status.Open)
            {
                Conceal(t, protectedField, keepInlay: status == FieldGuard.Status.Waiting);
                if (protectedField)
                    Report("Private field or unavailable focus");
                timer.Interval = protectedField ? 65 : 15;
                return false;
            }
            if (departure != IntPtr.Zero &&
                (t >= showArrivalUntil || (!rhythm.HoldingAlt && !privacy.Checking)))
            {
                if (t < showArrivalUntil && top != departure && interactions.AppSwitchEnabled && !privacy.Checking)
                    input.commands |= Chords.Switch;
                departure = IntPtr.Zero;
            }
            interactions.ApplySwitches(ref input);
            return true;
        }

        void PlayCue(IntPtr top, double t, InputFrame input, Accent cue)
        {
            // No new note is sent while a request is outstanding. A
            // previously authorised batch may complete in the same tick.
            if (!MayRender || protectedField || top != approvedWindow || !privacy.Authorised)
            {
                options.Mute();
                return;
            }
            if (!privacy.Checking || input.Any)
                options.Listen(top, t, input.ink && !input.enter && !interactions.Erasing, interactions.Erasing, false,
                               chargeDisplay.Level, chargeDisplay.Strike, cue);
        }

        void Tick(object sender, EventArgs args)
        {
            RetryListeners(clock.Elapsed.TotalSeconds);
            if (pauseUntil != DateTime.MinValue)
                Expire(DateTime.UtcNow);
            if (pause.Checked || inspecting)
            {
                options.Stop();
                if (inspecting)
                    options.Refresh(clock.Elapsed.TotalSeconds);
                inlay.Step(clock.Elapsed.TotalSeconds, false, false);
                vitals.Hide();
                Describe();
                timer.Interval = 110;
                return;
            }
            double tick = clock.Elapsed.TotalSeconds;
            IntPtr top = Native.GetForegroundWindow();
            options.Refresh(tick);
            bool suppress = focusRules.Check(top, tick);
            if (!Destination(top, tick, suppress, focusRules.Switching))
                return;
            if (menu.Visible)
            {
                departure = IntPtr.Zero;
                privacy.Clear();
                rhythm.Discard();
                rhythm.InhibitDirection();
                options.Mute();
                interactions.Stop();
                chargeDisplay.Stop();
                Clear();
                timer.Interval = 110;
                return;
            }

            double t = clock.Elapsed.TotalSeconds;
            chargeDisplay.Strong = interactions.Strong = options.Strong;
            interactions.HearErase = options.Enabled && options.deletions.Checked;
            var input = new InputFrame { activity = rhythm.TakeActivity(),
                                         navigation = rhythm.TakeNavigation(),
                                         step = rhythm.TakeStep(),
                                         enter = rhythm.Released(),
                                         ink = rhythm.TakeInk(),
                                         pulses = rhythm.Take(),
                                         afterEnter = rhythm.TakeAfterEnter(),
                                         wheel = buttons.TakeScroll(),
                                         primary = buttons.ReadPrimary() };
            interactions.Collect(ref input);
            IntPtr child;
            bool password;
            if (!InteractionEffects.TryField(top, out child, out password))
            {
                LeaveWindow(t, false);
                timer.Interval = 24;
                return;
            }
            if (input.primary && clicks.Checked && !password)
            {
                var press = new Native.Cursor();
                if (Native.TryPointer(ref press) && (press.flags & 1) != 0)
                    input.press = press.point;
            }
            if (!Approve(top, child, password, t, ref input))
                return;
            if (Native.GetForegroundWindow() != top)
            {
                LeaveWindow(t, false);
                return;
            }
            inlay.Step(t, taskbarArtwork.Checked, options.Whisper);
            vitals.AvoidText(interactions.LatestLetter, t);
            vitals.Step(t, pinned.Checked, atTop.Checked, false);
            if (launchTyping)
            {
                launchTyping = false;
                chargeDisplay.Preview(t);
            }
            if (launchRelease)
            {
                launchRelease = false;
                chargeDisplay.PreviewRelease(t);
            }
            bool read = Native.TryPointer(ref pointer);
            Point pt = pointer.point;
            IntPtr monitor = read ? Native.MonitorFromPoint(pt, 2) : IntPtr.Zero;
            if (!read || monitor == IntPtr.Zero)
                interactions.Stop();
            else
                interactions.Step(t, pt, (pointer.flags & 1) != 0, monitor, top, input, options.Whisper, field,
                          privacy.Authorised && newLetters.Checked);
            if (interactions.Blocked || options.Suppressed(top, t))
            {
                privacy.Clear();
                Conceal(t, true);
                return;
            }
            selection.Allowed = caretMovement.Checked && dragTrail.Checked && textSelection.Checked;
            if (caretMovement.Checked && privacy.Authorised &&
                !caretTracker.Update(top, child, focusRules.ForegroundName(top), input, selection, t,
                               options.Whisper ? 0 : options.Mode))
            {
                privacy.Clear();
                Conceal(t, true);
                return;
            }
            if (chargeWhileTyping.Checked || chargeDisplay.Busy)
                chargeDisplay.Step(t, chargeWhileTyping.Checked ? input.pulses : 0, options.Whisper,
                            input.enter && rhythm.armed, top, chargeWhileTyping.Checked ? input.afterEnter : 0);
            if (!read || (pointer.flags & 1) == 0)
            {
                PlayCue(top, t, input, interactions.SoundCue);
                buttons.Discard();
                Report(read ? "Pointer hidden" : "Waiting for Windows pointer");
                if (prior || field.Active || (selection.Active && !selection.Keyboard))
                    Clear(true);
                int interval = chargeDisplay.Busy || interactions.Busy || caretTracker.Active || selection.Active ? 15
                               : (chargeWhileTyping.Checked || newLetters.Checked || caretMovement.Checked)      ? 33
                                                                                             : 80;
                if (timer.Interval != interval)
                    timer.Interval = interval;
                return;
            }
            if (t - checkedAt >= .25 || screen != monitor || top != front)
            {
                if (monitor != screen || t >= refreshMetrics)
                {
                    PanelMetric next = PanelMetric.Measure(monitor);
                    if (next.scale <= 0)
                    {
                        Clear();
                        return;
                    }
                    if (screen != monitor)
                    {
                        layer.Hide();
                        field.Reset();
                        if (!selection.Keyboard)
                            selection.Clear();
                        prior = false;
                    }
                    else if (next.work != metrics.work || next.scale != zoom || next.bounds != metrics.bounds)
                    {
                        Clear();
                    }
                    metrics = next;
                    screen = monitor;
                    zoom = metrics.scale;
                    refreshMetrics = t + 2;
                }
                front = top;
                checkedAt = t;
            }
            if (timer.Interval != 15)
                timer.Interval = 15;
            Describe();
            bool primary = input.primary;
            bool click = clicks.Checked && input.ClickNearby(pt, zoom);
            if (sample)
            {
                sample = false;
                Burst(pt, t);
            }
            // The same charge touches the pointer. The quill remains precise.
            float brush =
                zoom * (float)((options.Strong ? 1.12 : 1) + (options.Whisper ? 0 : .055 * chargeDisplay.Level));
            bool pulling = field.dragTrail.Pulling, selected = selection.Anchored;
            if (click)
                field.Click(pt, brush, t, options.Whisper, varyClicks.Checked);
            if (dragTrail.Checked)
                field.dragTrail.Step(pt, brush, t, buttons.LeftHeld, primary, options.Whisper);
            if (dragTrail.Checked && textSelection.Checked && privacy.Authorised && !selection.Keyboard)
            {
                selection.Step(top, pt, metrics.bounds, zoom, buttons.LeftHeld, primary, field.dragTrail.Pulling,
                               options.Whisper, t, child);
                if (selection.Blocked)
                {
                    privacy.Clear();
                    Conceal(t, true);
                    return;
                }
            }
            var cue = interactions.SoundCue;
            if (cue == Accent.None)
            {
                if (click)
                    cue = Accent.Click;
                else if (!selected && selection.Anchored && !selection.Keyboard)
                    cue = Accent.Selection;
                else if (!pulling && field.dragTrail.Pulling)
                    cue = Accent.Drag;
            }
            PlayCue(top, t, input, cue);
            if (prior && pointerTrail.Checked && !field.dragTrail.Pulling && mouse != pt)
                field.Stroke(mouse, pt, brush, t, t - last, options.Whisper);
            last = t;
            prior = true;
            mouse = pt;
            if (!ShowField(field, layer, t, mouse, zoom))
                Report("Could not display overlay");
        }

        internal static bool ShowField(Field field, Layer layer, double now, Point mouse, float scale)
        {
            Rectangle box = field.Active ? field.Area(now, mouse, scale) : Rectangle.Empty;
            if (box.IsEmpty)
            {
                layer.Hide();
                return true;
            }
            if (box.Width > 2400 || box.Height > 2080)
            {
                field.Reset();
                layer.Hide();
                return false;
            }
            field.Paint(layer.Begin(box), now);
            layer.Present(box);
            return layer.Displayed;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !cleaned)
            {
                cleaned = true;
                timer.Stop();
                timer.Dispose();
                if (controls != null)
                    controls.Dispose();
                privacy.Clear();
                options.Dispose();
                inlay.Dispose();
                rhythm.Dispose();
                interactions.Dispose();
                chargeDisplay.Dispose();
                vitals.Dispose();
                tray.Visible = false;
                tray.Dispose();
                menu.Dispose();
                light.Dispose();
                badge.Dispose();
                caretTracker.Dispose();
                selection.Dispose();
                buttons.Dispose();
                layer.Dispose();
                field.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

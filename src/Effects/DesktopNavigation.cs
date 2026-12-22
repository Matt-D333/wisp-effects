// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;

namespace WispDesktop
{
    // The pointer may be hidden by the editor, on a second screen or absent.
    internal sealed class DesktopNavigation : IDisposable
    {
        readonly NavigationMotion stroke = new NavigationMotion();
        Layer layer;
        Rectangle client, previous;
        double observed;
        int serial;
        NavigationStep last;
        readonly TerminalNavigation terminal = new TerminalNavigation(new CaretLocator());
        bool showing;
        internal bool Active
        {
            get {
                return showing || terminal.Pending;
            }
        }

        internal static bool Editor(string app)
        {
            return string.Equals(app, "notepad", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(app, "wordpad", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(app, "notepad++", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool Readable(string app)
        {
            if (Editor(app) || TerminalNavigation.Supports(app))
                return true;
            switch ((app ?? "").ToLowerInvariant())
            {
            case "firefox":
            case "chrome":
            case "msedge":
            case "brave":
            case "vivaldi":
            case "mintty":
            case "wezterm-gui":
            case "alacritty":
            case "conhost":
            case "code":
                return true;
            }
            return false;
        }

        internal void Clear()
        {
            unchecked
            {
                serial++;
            }
            last = new NavigationStep();
            previous = client = Rectangle.Empty;
            observed = 0;
            terminal.Cancel();
            EndStroke();
        }

        void EndStroke()
        {
            stroke.Clear();
            if (layer != null)
                layer.Hide();
            showing = false;
        }

        // Keep one generation through identical repeats. Otherwise a new
        // pulse on every tick would starve even a timely approval.
        internal void Stamp(ref InputFrame input, double now)
        {
            if (input.InterruptsTravel)
            {
                Clear();
                input.step = new NavigationStep();
            }
            else if (input.step.Valid)
            {
                if (!last.Same(input.step))
                {
                    unchecked
                    {
                        serial++;
                    }
                    terminal.Cancel(TerminalNavigation.Horizontal(input.step));
                    last = input.step;
                }
                input.stepEpoch = serial;
                input.stepTime = now;
            }
        }

        internal NavigationStep Approved(InputFrame input, double now)
        {
            return last.Valid && last.Same(input.step) && input.stepEpoch == serial &&
                           now >= input.stepTime && now - input.stepTime <= .155 && !input.InterruptsTravel
                       ? input.step
                       : new NavigationStep();
        }

        // A stationary caret, stale sample or moved/resized editor can seed
        // the next measurement but can never invent a motion of its own.
        internal bool Measure(NavigationStep step, Rectangle next, Rectangle window, double now, float zoom)
        {
            bool valid = step.Valid && !step.Page && !previous.IsEmpty && !next.IsEmpty && client == window &&
                         window.Contains(previous) && window.Contains(next) &&
                         next.Location != previous.Location && now >= observed && now - observed <= 1.5;
            if (client != window)
                EndStroke();
            if (valid)
            {
                stroke.Travel(NavigationMotion.Tip(previous), NavigationMotion.Tip(next), step, now, zoom);
                showing = true;
            }
            previous = next;
            observed = now;
            client = window;
            return valid;
        }

        internal bool Update(IntPtr front, IntPtr child, string app, InputFrame input, SelectionGlow selected,
                             double now, int intensity)
        {
            var step = Approved(input, now);
            bool editor = Editor(app) && child != IntPtr.Zero;
            terminal.Expire(now);
            if (!step.Valid && !Active && !input.Keys && !selected.Keyboard)
                return true;
            bool prompt = child != IntPtr.Zero && TerminalNavigation.Supports(app);
            bool horizontal = prompt && TerminalNavigation.Horizontal(step);
            bool seed = prompt && !last.Valid && TerminalNavigation.Edited(input);
            bool unsupported = step.Valid && !step.Page && !horizontal;
            if (!Readable(app) || (!editor && (selected.Keyboard || unsupported)))
            {
                Clear();
                selected.CancelKeyboard();
                return true;
            }
            if (!editor && !step.Page && !Active && !horizontal && !seed)
                return true;
            Native.Rect outer;
            if (!Native.GetWindowRect(front, out outer))
            {
                Clear();
                selected.CancelKeyboard();
                return true;
            }
            var monitor = PanelMetric.Measure(Native.MonitorFromWindow(front, 0));
            var window = Rectangle.Intersect(
                monitor.bounds, Rectangle.FromLTRB(outer.left, outer.top, outer.right, outer.bottom));
            if (monitor.scale <= 0 || window.Width < 120 || window.Height < 120)
            {
                Clear();
                selected.CancelKeyboard();
                return true;
            }
            if (client != window)
            {
                terminal.Cancel();
                previous = Rectangle.Empty;
                selected.CancelKeyboard();
                EndStroke();
                client = window;
            }
            if (step.Page)
            {
                selected.Clear();
                previous = Rectangle.Empty;
                stroke.Flip(window, step.Reverse, now, monitor.scale);
                showing = true;
            }
            else if (prompt)
            {
                if (!terminal.Update(front, child, window, step, input.stepTime, seed, now, monitor.scale,
                                     stroke))
                    return false;
            }
            else if (editor && (step.Valid || input.Keys || selected.Keyboard))
            {
                bool blocked;
                var cell = InteractionEffects.NativeCell(front, out blocked, child);
                if (blocked)
                    return false;
                bool moved = false;
                if (step.Valid || input.InterruptsTravel || (input.Keys && previous.IsEmpty))
                    moved = Measure(step, cell, window, now, monitor.scale);
                if (step.Valid && step.Extend && selected.Allowed &&
                    (moved ||
                     ((selected.Awaiting || !selected.Keyboard) && !cell.IsEmpty && window.Contains(cell))))
                    selected.Extend(front, child, cell, step.Reverse, now);
                if (selected.Keyboard)
                {
                    selected.ValidateKeyboard(front, child, cell, window, monitor.scale, intensity == 0, now);
                    if (selected.Blocked)
                        return false;
                }
            }
            if (stroke.Active(now))
            {
                var rect = stroke.Clip(monitor.scale, window);
                if (rect.Width < 1 || rect.Height < 1)
                {
                    EndStroke();
                    return true;
                }
                if (layer == null)
                    layer = new Layer("Wisp reading light");
                stroke.Paint(layer.Begin(rect), now, monitor.scale, intensity);
                IntPtr still;
                if (Native.GetForegroundWindow() != front || InteractionEffects.ProtectedInput(front, out still) ||
                    child != still)
                    return false;
                layer.Present(rect);
                showing = true;
            }
            else if (showing)
                EndStroke();
            return true;
        }

        public void Dispose()
        {
            Clear();
            if (layer != null)
                layer.Dispose();
        }
    }
}

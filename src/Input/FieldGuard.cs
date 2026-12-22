// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Drawing;
using System.Threading;
using System.Windows.Automation;

namespace WispDesktop
{
    // At most one aggregate per outstanding check. Nothing here identifies
    // letters, contains an input packet or survives a focus or policy change.
    internal struct InputFrame
    {
        internal int commands, pulses, afterEnter, wheel;
        internal NavigationStep step;
        internal int stepEpoch;
        internal double stepTime;
        internal bool ErasePulse
        {
            get { return (commands & Chords.Erase) != 0 || (deleting && activity); }
        }
        internal bool InterruptsTravel
        {
            get {
                return primary || navigation || wheel != 0 || commands != 0 || deleting || enter ||
                       pulses != 0 || afterEnter != 0 || ink;
            }
        }
        internal bool enter, ink, deleting, activity, navigation, primary;
        internal Point? press;

        // Only the current, approved pointer can carry a click. The transient
        // press location lets us skip the flare if the mouse has moved away.
        internal bool ClickNearby(Point pointer, float scale)
        {
            if (!primary || !press.HasValue)
                return false;
            double dx = (double)pointer.X - press.Value.X, dy = (double)pointer.Y - press.Value.Y;
            return dx * dx + dy * dy <= 16 * 16 * scale * scale;
        }

        internal bool Keys
        {
            get {
                return activity || step.Valid || pulses != 0 || afterEnter != 0 || ink || enter || deleting ||
                       commands != 0;
            }
        }
        internal bool Any
        {
            get {
                return Keys || primary || wheel != 0;
            }
        }

        internal InputFrame PointerOnly()
        {
            return new InputFrame { primary = primary, press = press, wheel = wheel };
        }

        internal void Merge(InputFrame other)
        {
            commands |= other.commands;
            // At most one release per batch. Counts on opposite sides of Enter
            // belong to separate paragraphs, even when focus approval is slow.
            if (!enter)
                pulses = Math.Min(6, pulses + other.pulses);
            if (other.enter)
                afterEnter = other.afterEnter;
            else if (enter)
                afterEnter = Math.Min(6, afterEnter + other.pulses);
            activity |= other.activity;
            if (other.primary)
            {
                primary = true;
                press = other.press;
            }
            ink |= other.ink;
            enter |= other.enter;
            navigation |= other.navigation;
            deleting |= other.deleting;
            if (other.wheel != 0)
                wheel = other.wheel;
            if (InterruptsTravel)
                step = new NavigationStep();
            else if (other.step.Valid)
            {
                step = other.step;
                stepEpoch = other.stepEpoch;
                stepTime = other.stepTime;
            }
        }
    }

    // UI Automation can block in another process. Use one outstanding request
    // and read only control metadata. Geometry is an independent opt-in path.
    internal sealed class FieldGuard
    {
        internal enum Status
        {
            Waiting,
            Open,
            PointerOnly,
            Protected
        }

        internal enum Verdict
        {
            Unknown,
            Safe,
            PointerOnly,
            Password
        }

        internal sealed class Request
        {
            internal IntPtr owner, control;
            internal double issued;
            internal Verdict result;
            internal int epoch;
        }

        readonly Action<Request> dispatch;
        Request pending, answer;
        IntPtr window, control;
        int epoch;
        Status status;
        internal bool PointerOnly
        {
            get {
                return status == Status.PointerOnly;
            }
        }
        internal bool Authorised
        {
            get {
                return status == Status.Open;
            }
        }
        internal bool PendingClick
        {
            get { return checking.primary || next.primary; }
        }
        internal bool PendingScroll
        {
            get { return checking.wheel != 0 || next.wheel != 0; }
        }
        internal bool Checking
        {
            get {
                return pending != null || next.Any;
            }
        }
        double until, retry;
        InputFrame checking, next;

        internal FieldGuard(Action<Request> send = null)
        {
            dispatch = send ?? Queue;
        }

        void Queue(Request request)
        {
            try
            {
                if (!ThreadPool.QueueUserWorkItem(Observe, request))
                    Finish(request, Verdict.Unknown);
            }
            catch (Exception)
            {
                Finish(request, Verdict.Unknown);
            }
        }

        // The convenience getter substitutes false for a missing password flag.
        // Only an explicit false can authorise keyboard effects or text geometry.
        internal static Verdict Classify(AutomationElement focus, IntPtr desktopList = default(IntPtr))
        {
            if (focus == null)
                return Verdict.Unknown;
            var flag = focus.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty, true);
            if (flag is bool)
            {
                if ((bool)flag)
                    return Verdict.Password;
                if (desktopList == IntPtr.Zero)
                    return Verdict.Safe;
            }
            else if (flag != AutomationElement.NotSupported)
                return Verdict.Unknown;

            // Standard non-editing controls often omit IsPassword. Keep their
            // pointer effects without granting them text, geometry or audio.
            var role = focus.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty, true);
            object pattern;
            if (desktopList != IntPtr.Zero)
            {
                // Explorer can leave focus on an icon after a wallpaper click. Its ValuePattern
                // supports renaming. Only a direct item of the shell's own list gets this exception.
                if (role == ControlType.ListItem)
                {
                    var parent = TreeWalker.ControlViewWalker.GetParent(focus);
                    if (parent == null || !Automation.Compare(parent, AutomationElement.FromHandle(desktopList)))
                        return Verdict.Unknown;
                    return focus.TryGetCurrentPattern(TextPattern.Pattern, out pattern)
                               ? Verdict.Unknown
                               : Verdict.PointerOnly;
                }
                if (role != ControlType.List)
                    return Verdict.Unknown;
            }
            if (role != ControlType.Button && role != ControlType.Pane && role != ControlType.CheckBox &&
                role != ControlType.RadioButton && role != ControlType.List && role != ControlType.Text)
                return Verdict.Unknown;
            return focus.TryGetCurrentPattern(TextPattern.Pattern, out pattern) ||
                           focus.TryGetCurrentPattern(ValuePattern.Pattern, out pattern)
                       ? Verdict.Unknown
                       : Verdict.PointerOnly;
        }

        internal static Verdict InspectFocus(Func<AutomationElement> focused, Func<bool> current,
                                             IntPtr desktopList = default(IntPtr))
        {
            try
            {
                var first = focused();
                var before = Classify(first, desktopList);
                if (before == Verdict.Unknown || before == Verdict.Password)
                    return before;
                if (!current())
                    return Verdict.Unknown;
                var second = focused();
                if (second == null || !Automation.Compare(first, second))
                    return Verdict.Unknown;
                var after = Classify(second, desktopList);
                if (after == Verdict.Password)
                    return after;
                return before == after && current() ? after : Verdict.Unknown;
            }
            catch (Exception)
            {
                // A provider can fail at either sample, including after a safe first read.
                return Verdict.Unknown;
            }
        }

        static Verdict Inspect(Request request)
        {
            if (Native.GetForegroundWindow() != request.owner)
                return Verdict.Unknown;
            bool desktopIcons = Native.DesktopIcons(request.owner, request.control);
            return InspectFocus(() => AutomationElement.FocusedElement, delegate {
                IntPtr current;
                return !InteractionEffects.ProtectedInput(request.owner, out current) && current == request.control &&
                       Native.GetForegroundWindow() == request.owner &&
                       (!desktopIcons || Native.DesktopIcons(request.owner, current));
            }, desktopIcons ? request.control : IntPtr.Zero);
        }

        void Observe(object state)
        {
            var request = (Request)state;
            Finish(request, Inspect(request));
        }

        internal void Finish(Request request, Verdict verdict)
        {
            request.result = verdict;
            Interlocked.Exchange(ref answer, request);
        }

        internal void Clear()
        {
            epoch++;
            status = Status.Waiting;
            window = control = IntPtr.Zero;
            checking = next = new InputFrame();
            until = retry = 0;
            // Do not start a second worker if an old provider is unresponsive.
        }

        internal bool Changed(IntPtr owner, IntPtr child)
        {
            return owner != window || control != child;
        }

        Status Block()
        {
            Clear();
            status = Status.Protected;
            return status;
        }

        internal Status Check(IntPtr owner, IntPtr child, bool password, double t, bool active,
                              ref InputFrame input)
        {
            InputFrame incoming = input;
            input = new InputFrame();
            if (password || owner == IntPtr.Zero)
                return Block();
            bool changed = Changed(owner, child);
            bool redirect = incoming.primary || incoming.navigation;
            // A single batch can span two fields. Its keys cannot be assigned to either one.
            if (redirect || (changed && window != IntPtr.Zero) || status == Status.Protected)
                incoming = incoming.PointerOnly();
            if (changed || redirect)
            {
                Clear();
                window = owner;
                control = child;
            }
            var done = Interlocked.Exchange(ref answer, null);
            if (done != null && done == pending)
            {
                pending = null;
                if (done.epoch == epoch)
                {
                    bool fresh = t >= done.issued && t - done.issued <= .22;
                    status = Status.Protected;
                    if (fresh && done.result == Verdict.Safe)
                    {
                        status = Status.Open;
                        input = checking;
                        until = t + .28;
                    }
                    else if (fresh && done.result == Verdict.PointerOnly)
                    {
                        status = Status.PointerOnly;
                        input = checking.PointerOnly();
                        next = next.PointerOnly();
                        until = t + .28;
                    }
                    else
                    {
                        next = new InputFrame();
                        retry = t + .24;
                    }
                    checking = new InputFrame();
                }
            }
            if (pending != null && t - pending.issued > .22)
                return Block();
            // A key on a pointer-only surface can prompt a new check, but it
            // may never be replayed when a later editor becomes eligible.
            bool refresh = PointerOnly && incoming.Keys;
            if (refresh)
                incoming = incoming.PointerOnly();
            if (status != Status.Protected || t >= retry)
                next.Merge(incoming);
            if (pending == null && t >= retry &&
                (refresh || next.Any || status == Status.Waiting || status == Status.Protected ||
                 (active && t >= until)))
            {
                checking = next;
                next = new InputFrame();
                pending = new Request { owner = owner, control = child, issued = t, epoch = epoch };
                dispatch(pending);
            }
            // Only a completed, same-focus batch is delivered. While waiting
            // for another batch let previously authorised frames decay in place.
            return status;
        }
    }
}

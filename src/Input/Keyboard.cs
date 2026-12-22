// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WispDesktop
{
    // Observe the current Enter and enabled shortcut states. Never suppress input,
    // read a raw keyboard packet, or look at the contents of the focused app.
    internal sealed class CastKey
    {
        bool held, queued;
        internal Func<int, short> Read = Native.GetAsyncKeyState;

        internal void Sample(bool down, bool modified, bool armed)
        {
            if (down && !held && armed && !modified)
                queued = true;
            held = down;
            if (!armed)
                queued = false;
        }

        internal bool Take()
        {
            bool b = queued;
            queued = false;
            return b;
        }

        internal bool Queued
        {
            get {
                return queued;
            }
        }

        internal bool Held
        {
            get {
                return held;
            }
        }

        internal void Poll(bool armed)
        {
            if (!armed)
            {
                Sample(false, false, false);
                return;
            }
            bool enter = Read(13) < 0;
            bool chord =
                enter && (Read(16) < 0 || Read(17) < 0 || Read(18) < 0 || Read(91) < 0 || Read(92) < 0);
            Sample(enter, chord, true);
        }
    }

    // A message-only window. WM_INPUT is a pulse. Never request the keyboard packet or text.
    internal sealed class Rhythm : NativeWindow, IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Device
        {
            public ushort page, usage;
            public uint flags;
            public IntPtr target;
        }

        [DllImport("user32.dll")]
        static extern bool RegisterRawInputDevices(ref Device device, uint n, uint cb);
        readonly InputRegistration registration;
        internal readonly Func<int, short> Read;
        internal bool Listening
        {
            get {
                return registration.Active;
            }
        }
        internal bool RemovalPending
        {
            get {
                return registration.RemovalPending;
            }
        }
        int pulses, afterEnter;
        internal bool glints, follow;
        NavigationStep travel, heldDirection;
        bool inhibit;

        // Use the same navigation-state bits that suppress typing. Don't
        // decode WM_INPUT or infer a character from a keyboard layout.
        void ObserveDirection()
        {
            int code = 0;
            for (int k = 33; k <= 40; k++)
            {
                if (Read(k) >= 0)
                    continue;
                if (code != 0)
                {
                    inhibit = true;
                    travel = new NavigationStep();
                    break;
                }
                code = k;
            }
            if (code == 0)
            {
                heldDirection = new NavigationStep();
                inhibit = false;
                return;
            }
            if (Read(18) < 0 || Read(91) < 0 || Read(92) < 0 || Read(8) < 0 || Read(9) < 0 || Read(13) < 0 ||
                Read(27) < 0 || Read(46) < 0)
            {
                inhibit = true;
                travel = new NavigationStep();
            }
            if (inhibit)
                return;
            var direction = new NavigationStep(code, Read(17) < 0, Read(16) < 0);
            // A modifier release is itself a pulse. Never re-interpret an
            // unsupported shortcut as an unmodified page turn on key-up.
            if (heldDirection.Valid && !heldDirection.Same(direction))
            {
                inhibit = true;
                return;
            }
            if (!direction.Valid)
            {
                inhibit = true;
                travel = new NavigationStep();
                return;
            }
            heldDirection = travel = direction;
        }

        internal NavigationStep TakeStep()
        {
            var result = travel;
            travel = new NavigationStep();
            return result;
        }

        bool pendingInk, blockedInk, upperHeld, activity, navigating;

        // Ignore Shift transitions without decoding the keyboard packet. Pulses
        // between the two edges still count, so capital letters work as usual.
        internal static bool ModifierEdge(bool down, ref bool prior)
        {
            bool changed = down != prior;
            prior = down;
            return changed;
        }

        // Only test navigation, edit and modifier states. Raw packets stay unopened.
        bool OtherAction()
        {
            if (Read(8) < 0 || Read(9) < 0 || Read(13) < 0 || Read(17) < 0 || Read(18) < 0 || Read(27) < 0 ||
                Read(46) < 0 || Read(91) < 0 || Read(92) < 0)
                return true;
            for (int nav = 33; nav <= 40; nav++)
                if (Read(nav) < 0)
                    return true;
            return false;
        }

        internal bool TakeNavigation()
        {
            bool change = navigating;
            navigating = false;
            return change;
        }

        internal bool TakeActivity()
        {
            bool hit = activity;
            activity = false;
            return hit;
        }

        internal bool TakeInk()
        {
            bool on = pendingInk;
            pendingInk = false;
            return on;
        }

        internal Func<bool> shortcutPulse;
        readonly CastKey key = new CastKey();
        internal bool armed;

        internal bool Released()
        {
            key.Poll(Listening && armed);
            return key.Take();
        }

        internal Rhythm(Func<bool, bool> install = null, Func<int, short> keys = null)
        {
            registration = new InputRegistration(install ?? Register);
            key.Read = Read = keys ?? Native.GetAsyncKeyState;
            CreateHandle(new CreateParams { Caption = "Wisp typing rhythm", Parent = new IntPtr(-3) });
        }

        bool Register(bool enabled)
        {
            Device d = new Device { page = 1, usage = 6, flags = enabled ? 0x100u : 1u,
                                    target = enabled ? Handle : IntPtr.Zero };
            return RegisterRawInputDevices(ref d, 1, (uint)Marshal.SizeOf(typeof(Device)));
        }

        internal void Discard()
        {
            heldDirection = travel = new NavigationStep();
            inhibit = true;
            pulses = afterEnter = 0;
            activity = navigating = pendingInk = blockedInk = false;
            key.Poll(false);
        }

        internal bool HoldingAlt
        {
            get {
                return Listening && Read(18) < 0;
            }
        }
        internal bool SwitchChord
        {
            get {
                return HoldingAlt && Read(9) < 0;
            }
        }

        // A key already held in the old window is not a fresh Enter.
        internal void Transfer()
        {
            Discard();
            if (!Listening)
                return;
            key.Sample(Read(13) < 0, true, armed);
            upperHeld = Read(16) < 0;
            blockedInk = OtherAction();
            InhibitDirection();
        }

        internal void InhibitDirection()
        {
            heldDirection = travel = new NavigationStep();
            if (follow && Listening)
            {
                inhibit = false;
                for (int k = 33; k <= 40; k++)
                    inhibit |= Read(k) < 0;
            }
        }

        internal bool Listen(bool enabled)
        {
            Discard();
            bool ok = registration.Set(enabled);
            if (Listening)
                Transfer();
            return ok;
        }

        internal void RetryRemoval()
        {
            registration.Retry();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0xff)
                Activity();
            base.WndProc(ref m);
        }

        internal void Activity()
        {
            if (!Listening)
                return;
            activity = true;
            bool erasing = shortcutPulse != null && shortcutPulse();
            bool wasHeld = key.Held;
            key.Poll(armed);
            bool modifier = ModifierEdge(Read(16) < 0, ref upperHeld);
            // Ignore both edges and repeats even with every letter effect disabled.
            navigating |= Read(9) < 0;
            if (follow)
                ObserveDirection();
            bool action = key.Held || OtherAction();
            if (!modifier && !blockedInk && !action && !wasHeld && !erasing)
            {
                travel = new NavigationStep();
                Pulse();
                pendingInk |= glints;
            }
            if (action || wasHeld || erasing)
                pendingInk = false;
            blockedInk = action;
        }

        internal void Pulse()
        {
            if (!Listening)
                return;
            // Split the aggregate at the already observed Enter edge. Neither
            // counter needs keyboard packets or a list of events.
            if (key.Queued)
                afterEnter = Math.Min(6, afterEnter + 1);
            else
                pulses = Math.Min(6, pulses + 1);
        }

        internal int TakeAfterEnter()
        {
            int n = afterEnter;
            afterEnter = 0;
            return n;
        }

        internal int Take()
        {
            int n = pulses;
            pulses = 0;
            return n;
        }

        public void Dispose()
        {
            Listen(false);
            DestroyHandle();
        }
    }

    // Latch shortcut edges until the keys come up. The operating system owns the action.
    internal sealed class Chords
    {
        internal const int Copy = 1, Paste = 2, Undo = 4, Save = 8, Switch = 16, Erase = 32;
        internal bool Deleting
        {
            get {
                return (held & Erase) != 0;
            }
        }
        int held, queued, suppressed;
        bool switchPending;
        internal bool Switching
        {
            get {
                return switchPending;
            }
        }

        internal void Clear(bool sampled = false)
        {
            // After a listening gap the first poll is a baseline. An ordinary focus
            // wait already has a sample, so a fresh press can still join the next batch.
            suppressed = sampled ? suppressed | held : ~0;
            held = queued = 0;
            switchPending = false;
        }

        readonly Func<int, short> read;

        internal Chords(Func<int, short> read = null)
        {
            this.read = read ?? Native.GetAsyncKeyState;
        }

        bool Pressed(int code)
        {
            return read(code) < 0;
        }

        internal bool TabDown
        {
            get { return Pressed(9); }
        }

        internal void Poll(int enabled)
        {
            if (enabled == 0)
            {
                Clear();
                return;
            }
            bool ctrl = Pressed(17), alt = Pressed(18);
            bool system = (ctrl || alt || (enabled & Erase) != 0) && (Pressed(91) || Pressed(92));
            const int shortcuts = Copy | Paste | Undo | Save;
            int observed = 0;
            if (!system && ctrl && !alt && !Pressed(16))
                observed |= shortcuts;
            if (!system && alt && !ctrl)
                observed |= Switch;
            if (!system && !alt)
                observed |= Erase;
            observed &= enabled;

            int keys = 0;
            if ((observed & Copy) != 0 && Pressed(67))
                keys |= Copy;
            if ((observed & Paste) != 0 && Pressed(86))
                keys |= Paste;
            if ((observed & Undo) != 0 && Pressed(90))
                keys |= Undo;
            if ((observed & Save) != 0 && Pressed(83))
                keys |= Save;
            if ((observed & Switch) != 0 && TabDown)
                keys |= Switch;
            if ((observed & Erase) != 0 && (Pressed(8) || Pressed(46)))
                keys |= Erase;

            // An intervening modifier or disabled effect can hide a key without releasing it.
            int possible = (ctrl ? shortcuts : 0) | (alt ? Switch : 0) | Erase;
            Sample(keys, alt, switchPending && Pressed(27), possible & ~observed);
        }

        internal void Sample(int keys, bool alt, bool cancel, int masked = 0)
        {
            suppressed = (suppressed & keys) | ((suppressed | held) & masked);
            keys &= ~suppressed;
            int edge = keys & ~held;
            held = keys;
            queued |= edge & ~Switch;
            if ((edge & Switch) != 0)
                switchPending = true;
            if (cancel)
                switchPending = false;
            if (!alt && switchPending)
            {
                queued |= Switch;
                switchPending = false;
            }
        }

        internal int Take()
        {
            int q = queued;
            queued = 0;
            return q;
        }
    }

    internal sealed class ScrollMotion
    {
        // One input begins a pass. A stream is coalesced into successive passes.
        // A reversal replaces the active pass right away. Nothing is queued.
        int direction;
        double born, previous;

        internal void Reset()
        {
            direction = 0;
            born = previous = 0;
        }

        internal int Add(int delta, double t)
        {
            if (delta == 0)
                return 0;
            int next = -Math.Sign(delta);
            bool change = next != direction || t < previous;
            bool complete = t - born >= GestureClips.Duration(GestureKind.Scroll) - .060;
            bool newStroke = t - previous >= .185 && t - born >= .28;
            previous = t;
            if (!change && !complete && !newStroke)
                return 0;
            direction = next;
            born = t;
            return next;
        }
    }
}

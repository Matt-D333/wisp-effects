// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    // No keyboard hooks, words or timestamps of individual keys. The matched run
    // is a fixed sequence of pulses and pauses, shared by every theme.
    internal sealed class Rehearsal
    {
        internal enum Pulse
        {
            Rest,
            Type,
            Erase,
            Enter,
            Line
        }

        internal readonly Charge Meter = new Charge();
        internal double Phase, Beat, Strength, Released, Time, Strike;
        internal double Level
        {
            get {
                return Meter.power;
            }
        }
        internal bool Typing, Back, ReplayActive;
        internal const int Slots = 29;
        internal int Position;
        internal bool Armed
        {
            get {
                return Meter.Armed;
            }
        }
        internal double Progress
        {
            get {
                return (Time - Released) / EdgeRenderer.Span(Strength);
            }
        }
        internal bool Casting
        {
            get {
                return Strength > 0 && Progress >= 0 && Progress < 1;
            }
        }
        internal bool Live
        {
            get {
                return ReplayActive || Level > .0001 || Casting;
            }
        }
        double shownPhase, shownBeat, shownLevel;
        int frame;
        const int Warm = 565, Rest = Warm + 264, Cast = Rest + 90, End = Cast + 162;
        internal const int Duration = End;
        internal string Cue
        {
            get {
                if (!ReplayActive)
                    return "";
                if (frame < 63)
                    return "Eight taps   /   too soon";
                if (frame < 137)
                    return "Nine taps   /   first release";
                if (frame < 437)
                    return "Build a phrase";
                if (frame < 557)
                    return "Two seconds of corrections";
                if (frame < Rest)
                    return "Sustained typing   /   fast climb";
                if (frame < Cast)
                    return "Shift + Enter   /   rest";
                if (frame < Cast + 18)
                    return Themes.Current.Release;
                return "Next paragraph";
            }
        }

        internal Rehearsal()
        {
            Reset();
        }

        internal void Reset()
        {
            Meter.Reset();
            Time = Strength = Strike = Phase = Beat = 0;
            Released = -10;
            Typing = Back = ReplayActive = false;
            Position = frame = 0;
            Capture();
        }

        // When Enter arrives between frames, remember exactly which pattern
        // was visible. Spend always uses the current envelope for eligibility.
        internal void Capture()
        {
            shownPhase = Meter.phase;
            shownBeat = Meter.beat;
            shownLevel = Level;
        }

        void Step(double dt, Pulse pulse)
        {
            Time += Math.Max(0, dt);
            if (pulse == Pulse.Enter)
            {
                Strike = Meter.Spend(Time);
                if (Strike > 0)
                {
                    Phase = shownPhase;
                    Beat = shownBeat;
                    Strength = shownLevel >= .012 ? shownLevel : Strike;
                    Released = Time;
                }
                Position = 0;
                shownLevel = 0;
            }
            if (pulse == Pulse.Type)
            {
                Typing = true;
                Position = Position % Slots + 1;
            }
            if (pulse == Pulse.Erase)
            {
                Back = true;
                Position = Math.Max(0, Position - 1);
            }
            if (pulse == Pulse.Line)
                Position = 0;
            Meter.Advance(Time, pulse == Pulse.Type ? 1 : 0);
        }

        internal void Advance(double elapsed, Pulse pulse)
        {
            if (ReplayActive && pulse != Pulse.Rest)
                Reset();
            Typing = Back = false;
            Strike = 0;
            Step(elapsed, pulse);
        }

        internal void Full()
        {
            Reset();
            // Pre-roll real pulses silently. The very next tick still observes
            // the production quiet hold and cooling curve.
            for (int i = 0; i < 3600 && Level < .99999; i++)
                Step(1.0 / 60, i % 4 == 0 ? Pulse.Type : Pulse.Rest);
            Typing = false;
            Position = Slots;
            Capture();
        }

        internal void BeginReplay()
        {
            Reset();
            ReplayActive = true;
        }

        internal void ReplayTo(int target)
        {
            Typing = Back = false;
            Strike = 0;
            while (ReplayActive && frame < target)
            {
                int n = frame++;
                if (n >= Warm && n < Rest)
                {
                    // Only the long charge is time-compressed. The musical
                    // accents are coalesced to at most one per display update.
                    for (int j = 0; j < 8; j++)
                        Step(1.0 / 60, (8 * n + j) % 4 == 0 ? Pulse.Type : Pulse.Rest);
                    Typing = n % 4 == 0;
                }
                else
                {
                    Pulse pulse = Pulse.Rest;
                    if (n == 52 || n == 123 || n == 558 || n == Cast)
                        pulse = Pulse.Enter;
                    else if (n == Rest + 4)
                        pulse = Pulse.Line;
                    else if (n >= 437 && n < 557 && n % 10 == 4)
                        pulse = Pulse.Erase;
                    else if ((n < 48 && n % 6 == 0) || (n >= 63 && n < 117 && n % 6 == 3) ||
                             (n >= 137 && n < 437 && n % 4 == 1) ||
                             (n >= Cast + 18 && n < Cast + 68 && n % 5 == 0))
                        pulse = Pulse.Type;
                    Step(1.0 / 60, pulse);
                }
                Capture();
                if (frame >= End)
                    ReplayActive = false;
            }
        }
    }
}

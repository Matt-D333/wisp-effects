// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    // Quick pulses light the tips; a slower pace estimate and a sustained run
    // control the high tier. No characters or individual timings are kept.
    internal sealed class Charge
    {
        internal double power, beat, phase;
        internal const double FullHold = 1.53, FullFade = 4.79;
        double quick, pace, run, last, previous, stored;
        int energy;

        // The indicator reads the same pulse counter and level as Spend.
        // A faded short phrase may still contribute its pulses to the next burst.
        internal bool Armed
        {
            get {
                return energy >= 9 && power >= .062;
            }
        }

        internal void Reset()
        {
            power = beat = phase = quick = pace = run = last = previous = stored = 0;
            energy = 0;
        }

        // The visible edge and the energy available to Enter use the same envelope.
        // A paragraph survives a pause for thought. A few taps leave much less light.
        internal static double Remaining(double level, double silence)
        {
            double reserve = Math.Max(0, Math.Min(1, (level - .09) / .78));
            double u = Math.Max(0, Math.Min(1, (silence - .39 - (FullHold - .39) * reserve) /
                                                   (1.92 + (FullFade - 1.92) * reserve)));
            return level * (1 - u * u * (3 - 2 * u));
        }

        internal double Spend(double t)
        {
            if (t < previous || t - previous > FullHold + FullFade || energy < 9)
            {
                Reset();
                return 0;
            }
            double value = t - last < .2 ? power : Remaining(stored, t - last);
            Reset();
            // Nine real pulses still arm the cast. A fading short sentence can
            // release its remaining light after a correction, at that exact level.
            return value < .062 ? 0 : Math.Min(1, value);
        }

        internal void Advance(double t, int pulses)
        {
            if (t < previous || t - last >= FullHold + FullFade)
                Reset();
            // A missed frame during a window switch is elapsed rest. Catch up
            // before adding a new pulse so stale light can never be resurrected.
            if (t - previous > .15 && energy > 0)
            {
                double skipped = t - previous - .15;
                quick *= Math.Exp(-skipped / 1.30);
                pace *= Math.Exp(-skipped / 2.5);
                run *= Math.Exp(-skipped / (t - last > 1.6 ? 3.1 : 43));
                beat *= Math.Exp(-skipped / .23);
                power = Remaining(stored, t - last);
            }
            double dt = Math.Min(.15, Math.Max(0, t - previous));
            previous = t;
            double quiet = t - last;
            quick = Math.Min(20, quick * Math.Exp(-dt / 1.30) + pulses);
            double speed = Math.Min(1, quick / 16.2);
            pace += (speed - pace) * (1 - Math.Exp(-dt / 2.5));
            run = Math.Min(1, run * Math.Exp(-dt / (quiet > 1.6 ? 3.1 : 43)) + .0475 * dt * speed);
            beat *= Math.Exp(-dt / .23);
            if (pulses > 0)
            {
                energy = Math.Min(256, energy + pulses);
                last = t;
                beat = Math.Min(1, beat + .56 * pulses);
                if (power < .085)
                    power = .085;
            }
            if (pulses > 0 || quiet < .2)
            {
                double boost = Math.Max(0, Math.Min(1, (pace - .53) / .40));
                double finish = Math.Max(0, Math.Min(1, (run - .69) / .31));
                double target = .19 * Math.Min(1, quick / 13) + .50 * run + .31 * boost * finish;
                // Let the last few pulses finish rising without dipping into the fade.
                if (pulses > 0 || target > power)
                    power += (target - power) * (1 - Math.Exp(-dt / (target > power ? .31 : .81)));
                stored = power;
            }
            else
                power = Remaining(stored, quiet);
            phase += dt * (.58 + 1.06 * power);
        }
    }

}

// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal sealed partial class ChargeDisplay
    {
        // Test-only views of the same envelope that feeds the live edges.
        internal double Stored
        {
            get {
                return charge.power;
            }
        }

        internal void Simulate(double t, int pulses, bool enter = false)
        {
            Advance(t, pulses, enter);
        }

        // Exercise the same approved frames as the desktop timer. A slow reply
        // groups the final pulse and Enter in the following request.
        static void TimingCase(int count, int interval, int lastDelay, int enterGap, int slowPulse)
        {
            FieldGuard.Request pending = null;
            var guard = new FieldGuard(q => pending = q);
            int last = count * interval, enter = last + enterGap, approved = 0, releases = 0;
            using (var light = new ChargeDisplay())
            {
                for (int step = 0; step <= enter + 48; step++)
                {
                    if (pending != null)
                    {
                        int issued = (int)Math.Round(pending.issued * 100);
                        if (step - issued >= (issued == slowPulse ? lastDelay : 1))
                        {
                            guard.Finish(pending, FieldGuard.Verdict.Safe);
                            pending = null;
                        }
                    }
                    var input =
                        new InputFrame { pulses = step > 0 && step <= last && step % interval == 0 ? 1 : 0,
                                         enter = step == enter };
                    double now = step * .01;
                    if (guard.Check((IntPtr)1, (IntPtr)2, false, now, light.Busy, ref input) !=
                        FieldGuard.Status.Open)
                        continue;
                    approved += input.pulses;
                    light.Advance(now, input.pulses, input.enter, input.afterEnter);
                    if (light.began == now)
                        releases++;
                }
            }
            if (approved != count || releases != (count >= 9 ? 1 : 0))
                throw new InvalidOperationException(
                    string.Format("Starfall {0} pulses, interval {1}, Enter gap {2}, delay {3} at tick {4} " +
                                      "gave {5} pulses, {6} releases",
                                  count, interval, enterGap, lastDelay, slowPulse, approved, releases));
        }

        internal static void VerifyOrdering()
        {
            TimingCase(9, 10, 16, 3, 80);
            int cases = 0;
            foreach (int count in new[] { 8, 9, 10, 11, 12, 15, 30, 55, 110 })
                foreach (int interval in new[] { 5, 7, 9, 10, 12 })
                    foreach (int gap in new[] { 1, 2, 3, 6, 9 })
                        foreach (int delay in new[] { 1, 6, 12, 16, 18, 21 })
                            foreach (int before in new[] { 1, 2 })
                            {
                                TimingCase(count, interval, delay, gap, (count - before) * interval);
                                cases++;
                            }

            // Both a single tick and several merged ticks can straddle Enter.
            bool enter = false;
            using (var keys = new Rhythm(on => true, code => (short)(code == 13 && enter ? -32768 : 0)))
            {
                keys.armed = true;
                keys.Listen(true);
                keys.Activity();
                enter = true;
                keys.Activity();
                enter = false;
                keys.Activity();
                keys.Activity();
                if (!keys.Released() || keys.Take() != 1 || keys.TakeAfterEnter() != 1)
                    throw new InvalidOperationException("One tick must separate counts around Enter");
            }
            var batch = new InputFrame { pulses = 1 };
            batch.Merge(new InputFrame { enter = true });
            batch.Merge(new InputFrame { pulses = 1 });
            if (batch.pulses != 1 || batch.afterEnter != 1)
                throw new InvalidOperationException("Delayed focus reply joined two paragraphs");
            using (var light = new ChargeDisplay())
            {
                for (int i = 1; i <= 7; i++)
                    light.Advance(i * .1, 1, false);
                light.Advance(.8, batch.pulses, batch.enter, batch.afterEnter);
                if (light.began >= 0 || light.Stored <= 0)
                    throw new InvalidOperationException("A later pulse armed an eight-pulse release");
                for (int i = 9; i <= 16; i++)
                    light.Advance(i * .1, 1, false);
                light.Advance(1.7, 0, true);
                if (light.began != 1.7 || light.Stored != 0)
                    throw new InvalidOperationException("Next paragraph lost its first pulse");
            }
            Console.WriteLine("Starfall ordering passed the original late reply, {0} timing cases and the " +
                                  "paragraph boundary.",
                              cases);
        }

        internal static int VerifyTravel()
        {
            foreach (bool glints in new[] { false, true })
                foreach (int skip in new[] { 8, 9, 18, 46 })
                {
                    int down = 0;
                    using (var k = new Rhythm(delegate { return true; },
                                              delegate(int code) {
                                                  return (short)(code == down ? -32768 : 0);
                                              })) using (var a = new ChargeDisplay()) using (var control =
                                                                                          new ChargeDisplay())
                    {
                        k.glints = glints;
                        k.Listen(true);
                        for (int i = 0; i < 300; i++)
                        {
                            if (i % 6 == 0)
                                k.Activity();
                            a.Advance(i / 60.0, k.Take(), false);
                            control.Advance(i / 60.0, i % 6 == 0 ? 1 : 0, false);
                        }
                        k.TakeInk();
                        double earned = a.charge.power;
                        down = skip;
                        for (int i = 300; i < 420; i++)
                        {
                            if (i == 419)
                                down = 0;
                            k.Activity();
                            if (k.Take() != 0 || k.TakeInk())
                                return 620;
                            if (skip == 9 || skip == 18)
                                a.Transit(i / 60.0);
                            else
                                a.Advance(i / 60.0, 0, false);
                            control.Advance(i / 60.0, 0, false);
                            if (Math.Abs(a.charge.power - control.charge.power) > 1e-8)
                                return 621;
                        }
                        double remaining = a.charge.power;
                        a.Advance(7, 0, true);
                        if (remaining >= earned || remaining < .064 || a.force > remaining + .001 ||
                            a.force <= .06 || a.charge.power != 0 || a.began != 7)
                            return 622;
                        a.Transit(7.01);
                        a.Advance(7.02, 0, true);
                        if (a.began >= 0 || a.charge.power > 0 || a.Strike > 0)
                            return 623;
                        k.Activity();
                        if (k.Take() != 1 || k.TakeInk() != glints)
                            return 624;
                        if (!glints && skip == 8)
                            Console.WriteLine("5s typing, 2s correction, Enter: {0:F4}, {1:F4}, cast {2:F4}.",
                                              earned, remaining, a.force);
                    }
                }
            using (var p = new Practice())
            {
                // Compare at identical instants. An idle envelope keeps moving
                // between pulses, even with no change in the pulse count.
                var idle = new Charge();
                for (int i = 0; i < 6; i++)
                {
                    p.MoveLight(true, false, false);
                    idle.Advance(p.Run.Time, 1);
                }
                for (int i = 0; i < 18; i++)
                {
                    p.MoveLight(false, true, false);
                    idle.Advance(p.Run.Time, 0);
                    if (p.Level != idle.power || p.Run.Meter.beat != idle.beat)
                        throw new InvalidOperationException(
                            "Practice Backspace deviated from ordinary cooling");
                }
                p.MoveLight(false, false, true);
                if (p.Level != 0)
                    return 626;
            }
            return 0;
        }

        internal static int VerifyHandoff()
        {
            using (var a = new ChargeDisplay())
            {
                for (int i = 0; i < 2400; i++)
                    a.Advance(i / 60.0, i % 5 == 0 ? 1 : 0, false);
                double old = a.charge.phase;
                a.Advance(40, 0, true);
                if (a.began != 40 || a.force < .98 || a.carry != old || a.charge.power != 0)
                    return 341;
                a.Advance(40.03, 0, true);
                if (a.began != 40 || a.charge.power != 0)
                    return 342;
                for (int i = 0; i < 88; i++)
                    a.Advance(40.05 + i / 60.0, i % 5 == 0 ? 1 : 0, false);
                if (a.charge.power <= .05 || a.charge.power >= .4)
                    return 343;
                a.CancelRelease();
                if (!a.Busy || a.began >= 0)
                    return 344;
                a.Stop();
                if (a.Busy)
                    return 345;
            }
            return 0;
        }
    }
}

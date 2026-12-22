# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
from math import exp, sin, tau
from theme_sound import breath, enumerate_time, flecks, seconds, smooth


def voice(rng, n, i, side):
    if i < 7:
        hiss = i >= 5
        a = breath(rng, n, 720 if hiss else 347 + 31 * i, 2750 if hiss else 1730)
        flecks(rng, a, 3 if hiss else 6, 1100, 0.006, 0.9)
        return [
            v
            * smooth(t / (0.037 if hiss else 0.015))
            * exp(-t * (11 if hiss else 24))
            * (0.76 + 0.24 * sin(41 * t + i))
            for t, v in enumerate_time(a)
        ]
    if i < 10:
        freq = (106, 240, 466)[i - 7]
        smoke = breath(rng, n, freq, 1190 + 250 * side)
        flecks(rng, smoke, (8, 20, 39)[i - 7], 1540, 0.004, 1.5)
        return [
            (0.63 + 0.13 * sin(2.86 * t + i) + 0.12 * sin(8.04 * t + side))
            * (
                v
                + 0.41
                * sin(
                    tau * (65.5 + 33 * (i - 7)) * t + 0.09 * sin(17 * t) + side * 0.12
                )
            )
            for t, v in enumerate_time(smoke)
        ]
    if i == 10:
        a = breath(rng, n, 280, 1340)
        flecks(rng, a, 45, 2210, 0.009, 1.7)
        return [
            v * (smooth(t / 0.078) * exp(-t * 5.9) + 0.04 * exp(-t * 1.9))
            for t, v in enumerate_time(a)
        ]
    if i == 11:
        dust = breath(rng, n, 97, 640)
        return [
            0
            if t <= 0.073
            else smooth((t - 0.073) / 0.019)
            * exp(-(t - 0.073) * 5.6)
            * (
                v * 0.55
                + 1.28
                * sin(tau * (54 * t + 2.2 * (1 - exp(-16 * (t - 0.073)))) + side * 0.04)
                + 0.28 * sin(2 * tau * 59 * t)
            )
            for t, v in enumerate_time(dust)
        ]
    if i == 19:
        # The one deliberate metal hit belongs to Save.
        tones = [(310, 1, 9), (598, 0.53, 7), (985, 0.24, 11), (1711, 0.1, 14)]
        return [
            sum(
                level * sin(tau * f * (1 + side * 0.0008) * t) * exp(-t * d)
                for f, level, d in tones
            )
            for t in seconds(n)
        ]
    a = breath(rng, n, 237 + (i - 12) * 28, 1524)
    flecks(rng, a, 4, 1260, 0.008, 1.65)
    return [v * (0.88 + 0.12 * sin(39 * t + i)) for t, v in enumerate_time(a)]

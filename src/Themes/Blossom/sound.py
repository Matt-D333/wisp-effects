# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
from math import cos, exp, sin, tau
from theme_sound import breath, enumerate_time, flecks, smooth


def voice(rng, n, i, side):
    if i < 7:
        leaves = breath(rng, n, 970 + 53 * i, 2440)
        flecks(rng, leaves, 13, 1640, 0.009, 1.65)
        return [
            smooth(t / 0.021)
            * exp(-t * 19)
            * (0.6 + 0.3 * cos(72 * t + i))
            * (v + 0.47 * sin(tau * (694 + 27 * i) * t))
            for t, v in enumerate_time(leaves)
        ]
    if i < 10:
        a = breath(rng, n, 536 + 72 * i, 2570)
        flecks(rng, a, 29, 940, 0.021, 0.41)
        f = (196, 293.5, 392)[i - 7]
        return [
            (0.65 + 0.16 * sin(3 * t) + 0.12 * cos(11 * t + i))
            * (
                v * 0.79
                + (0.45 + 0.36 * sin(tau * 0.5 * t + i + 0.13 * side))
                * sin(tau * f * t + 0.16 * sin(4 * t))
                + 0.19 * cos(tau * (f * 1.5 + 0.25) * t + side * 0.26)
            )
            for t, v in enumerate_time(a)
        ]
    if i == 10:
        a = breath(rng, n, 557, 1570)
        return [
            (v + 0.37 * sin(tau * (776 * t + 1.11 * sin(13 * t))))
            * (
                exp(-(((t - 0.036) / 0.026) ** 2))
                + 0.3 * exp(-(((t - 0.116) / 0.075) ** 2))
                + 0.11 * exp(-(((t - 0.32) / 0.17) ** 2))
            )
            for t, v in enumerate_time(a)
        ]
    if i == 11:
        a = breath(rng, n, 652, 2580)
        flecks(rng, a, 78, 1430, 0.008, 1.2)
        return [
            smooth(t / 0.068)
            * exp(-t * 2.81)
            * (
                0.47 * sin(tau * 392 * t)
                + 0.41 * sin(tau * 294 * t + side * 0.21)
                + v * (0.4 + 0.29 * sin(24 * t) + 0.17 * sin(69 * t))
            )
            for t, v in enumerate_time(a)
        ]
    a = breath(rng, n, 782, 2100)
    flecks(rng, a, 18, 2384, 0.011, 1.41)
    return [
        v * (0.66 + 0.33 * cos(64 * t + i))
        + 0.28 * sin(tau * (349 + 22 * (i - 12)) * t)
        for t, v in enumerate_time(a)
    ]

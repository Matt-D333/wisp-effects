# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
from math import cos, exp, sin, tau
from theme_sound import RATE, band, breath, enumerate_time, flecks, smooth


def voice(rng, n, i, side):
    """A glass chord fans into octaves. Reflections drift in opposite stereo directions."""
    ear = 2 * side - 1
    if i < 7:
        hz = (523, 784, 659, 587, 880, 440, 392)[i]
        air = band(rng, n, hz * 1.8, 745)
        return [
            smooth(t / 0.016)
            * exp(-t * 28)
            * (
                sin(tau * hz * (t + 0.0026 * exp(-89 * t)) + ear * 0.07)
                + 0.28 * sin(tau * hz * 2.01 * t + ear * 0.32)
                + 0.44 * v
            )
            for t, v in enumerate_time(air)
        ]
    if i < 10:
        hz = (130.75, 196, 329.5)[i - 7]
        mist = breath(rng, n, 2 * hz, 3 * hz)
        return [
            (0.73 + 0.16 * cos(tau * t / 4 + i + ear * 0.53))
            * (
                sin(tau * hz * t + 0.23 * sin(2.7 * t + ear * 0.29))
                + (0.36 + 0.14 * sin(4.7 * t)) * sin(tau * (2 * hz + ear * 0.25) * t)
                + 0.15 * sin(tau * 4 * hz * t + sin(2.1 * t + ear))
                + 0.14 * v
            )
            for t, v in enumerate_time(mist)
        ]
    if i == 10:
        air = breath(rng, n, 547, 2080)
        flecks(rng, air, 32, 1570, 0.022, 1.8)
        return [
            smooth(t / 0.044)
            * exp(-4.4 * t)
            * (v + sin(tau * (523.25 * t + 1.4 * exp(-21 * t)) + 0.25 * ear))
            for t, v in enumerate_time(air)
        ]
    if i == 11:
        tints = (130.75, 261.5, 392, 523, 784, 1046)
        chord = [0.0] * n
        for j, hz in enumerate(tints):
            onset = int(RATE * (0.032 + j * 0.028 + 0.008 * side * (j % 2)))
            for k in range(onset, n):
                t = (k - onset) / RATE
                reflection = 0.13 * ear * sin(5 * t + j)
                bend = (1.22 if j == 0 else -0.29) * (1 - exp(-24 * t))
                chord[k] += (
                    smooth(t / 0.023)
                    * exp(-t * (3.4 + j * 0.21))
                    * (0.75**j)
                    * sin(tau * (hz * t + bend) + reflection)
                )
        return chord
    hz = (1046, 587, 659, 440, 523, 784, 330, 392, 294, 880)[i - 12]
    mist = band(rng, n, hz * 1.63, 476)
    arc = -1 if i in (15, 16, 18, 20) else 1
    return [
        sin(tau * hz * t + arc * 4.7 * exp(-21 * t))
        + 0.37 * sin(tau * hz * 1.5 * t + ear * sin(12 * t))
        + 0.28 * v
        for t, v in enumerate_time(mist)
    ]

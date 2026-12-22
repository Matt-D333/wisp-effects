# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).

"""Soft, synthetic rain. Droplets rise in pitch as air leaves a bubble."""

from math import exp, sin, tau
from theme_sound import band, breath, enumerate_time, smooth


def ripple(rng, count, n, frequency):
    samples = [0.0] * n
    for _ in range(count):
        start = rng.randrange(n)
        loudness = .3 + .7 * rng.random()
        pitch = frequency * (.88 + rng.random() * .64)
        for j in range(min(2500, n - start)):
            t = j / 24000
            angle = tau * pitch * (t + .7 * t * t)
            samples[start + j] += sin(angle) * smooth(t / .007) * exp(-44 * t) * loudness
    return samples


def voice(rng, n, i, side):
    if i < 7:
        # Erase is reversed and softened by the shared envelope.
        pitch = (523, 587, 659, 784, 880, 494, 392)[i]
        air = band(rng, n, 1290, 870)
        return [
            (.34 * v + sin(tau * pitch * (t + .42 * t * t)) + .16 * sin(tau * 2.02 * pitch * t))
            * smooth(t / .011) * exp(-25 * t)
            for t, v in enumerate_time(air)
        ]
    if i < 10:
        wind = breath(rng, n, 320 + 55 * (i - 7), 1710)
        rain = ripple(rng, 70 + 35 * (i - 7), n, 730 + 230 * (i - 7))
        return [
            v * (.2 + .06 * sin(4.1 * t + i + .3 * side)) + rain[j]
            for j, (t, v) in enumerate(enumerate_time(wind))
        ]
    if i == 10:
        spray = breath(rng, n, 640, 2390)
        rain = ripple(rng, 118, n, 1480)
        return [
            (.35 * v + rain[j]) * smooth(t / .045) * exp(-4.2 * t)
            for j, (t, v) in enumerate(enumerate_time(spray))
        ]
    if i == 11:
        tide = band(rng, n, 205, 185)
        return [
            (.71 * v + sin(tau * (147 * t - 9 * t * t))) * smooth(t / .084) * exp(-3.5 * t)
            for t, v in enumerate_time(tide)
        ]
    spray = breath(rng, n, 940, 2510)
    drops = ripple(rng, 20, n, 465 + (i % 5) * 117)
    return [.23 * v + drops[j] for j, v in enumerate(spray)]

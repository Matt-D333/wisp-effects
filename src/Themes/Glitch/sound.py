# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
from math import cos, exp, sin, tau
from theme_sound import band, enumerate_time, seconds, smooth


def voice(rng, n, i, side):
    if i < 7:
        pitch = (694, 779, 582, 871, 519, 437, 343)[i]
        sheen = band(rng, n, 1240, 780)
        return [
            (sin(tau * pitch * t + 0.75 * sin(42 * t)) + v * 0.26)
            * smooth(t / 0.012)
            * exp(-t * 33)
            for t, v in enumerate_time(sheen)
        ]
    if i < 10:
        pitch = (130.75, 196, 294)[i - 7]
        cycles = (1.75, 2.25, 3.25)[i - 7]
        floor = band(rng, n, 411, 226)
        return [
            (0.23 + 0.77 * (0.5 + 0.5 * cos(tau * cycles * t + 0.19 * side + i)) ** 5)
            * (
                sin(tau * pitch * t + 0.17 * sin(tau * 0.75 * t) + side * 0.11)
                + 0.29 * sin(tau * (pitch * 2 + 0.5) * t)
                + v * 0.19
            )
            for t, v in enumerate_time(floor)
        ]
    if i == 10:
        a = band(rng, n, 951, 355)
        return [
            (0.55 * v + sin(tau * (331 * t + 1.1 * sin(33 * t))))
            * (
                exp(-(((t - 0.029) / 0.016) ** 2))
                + 0.67 * exp(-(((t - 0.093) / 0.025) ** 2))
                + 0.12 * exp(-(((t - 0.26) / 0.085) ** 2))
            )
            for t, v in enumerate_time(a)
        ]
    if i == 11:
        return [
            smooth((t - 0.09) / 0.05)
            * exp(-t * 3.85)
            * (
                sin(tau * 130.75 * t)
                + 0.68 * sin(tau * 261.5 * t + side * 0.09)
                + 0.29 * sin(tau * 392.25 * t)
            )
            for t in seconds(n)
        ]
    pitch = (890, 668, 421, 587, 736, 882, 622, 523, 339, 705)[i - 12]
    a = band(rng, n, 1440, 550)
    return [
        (0.18 * v + sin(tau * (pitch * t - 0.09 * cos(100 * t))))
        * (0.3 + 0.7 * (0.5 + 0.5 * cos(93 * t)) ** 3)
        for t, v in enumerate_time(a)
    ]

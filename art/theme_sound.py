#!/usr/bin/env python3
# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Synthesize 24-second stereo banks from first principles.

The instruments are deliberately dry near the key and diffuse in the margins.
Only deterministic PCM travels to the executable. No samples, plugins or online
services are required. Copyright 2026 @Matt-D333.
"""

import random
import sys
import wave
from array import array
from hashlib import sha256
from math import cos, exp, sin, sqrt, tau
from pathlib import Path

RATE = 24000
OUT = Path(__file__).resolve().parents[1] / ".build" / "assets"
NAMES = ("Warlord", "Glitch", "Blossom", "Kaleidoscope")
LENGTHS = [6000] * 5 + [9000] * 2 + [96000] * 3 + [48000] * 2 + [14400] * 10
# Peak-constrained RMS targets before the real-time voice gain. The two release
# layers are wind/detail and body respectively, so short bursts still have shape.
LEVELS = (
    0.018,
    0.016,
    0.019,
    0.017,
    0.018,
    0.012,
    0.012,
    0.042,
    0.033,
    0.026,
    0.015,
    0.018,
)
CUES = (0.011, 0.010, 0.010, 0.009, 0.010, 0.012, 0.010, 0.014, 0.009, 0.010)


def smooth(x):
    v = max(0.0, min(1.0, x))
    return v * v * (3 - 2 * v)


def band(rng, count, freq, bandwidth):
    """A damped two-pole resonator driven by independent air turbulence."""
    pole = exp(-3.141592653589793 * bandwidth / RATE)
    a = 2 * pole * cos(tau * freq / RATE)
    b = pole * pole
    uniform = rng.random
    prev = last = 0.0
    values = []
    for _ in range(count):
        y = a * prev - b * last + uniform() - 0.5
        last, prev = prev, y
        values.append(y)
    rms = sqrt(sum(v * v for v in values) / count)
    return [v / rms for v in values]


def breath(rng, count, low, high):
    warm = band(rng, count, low, low * 0.69)
    air = band(rng, count, high, high * 0.41)
    return [a + 0.35 * b for a, b in zip(warm, air)]


def flecks(rng, signal, count, pitch, decay, level):
    """Small irregular contacts between embers or leaves."""
    for _ in range(count):
        t0 = rng.randrange(len(signal))
        omega = tau * pitch * (0.7 + rng.random() * 0.87) / RATE
        life = decay * (0.33 + rng.random() * 1.3)
        gain = (0.22 + 0.78 * rng.random()) * level
        for k in range(min(len(signal) - t0, int(life * RATE * 6))):
            signal[t0 + k] += (
                gain * sin(omega * k) * exp(-k / (life * RATE)) * min(1, k / 27)
            )


def forge(rng, n, i, side):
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


def signal(rng, n, i, side):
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


def garden(rng, n, i, side):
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


def prism(rng, n, i, side):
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


def seconds(n):
    return (k / RATE for k in range(n))


def enumerate_time(signal):
    return ((k / RATE, v) for k, v in enumerate(signal))


def instrument(theme, i, side):
    rng = random.Random(16753 + theme * 131 + side * 103 + i)
    loop = 7 <= i < 10
    n = LENGTHS[i]
    extra = RATE // 3 if loop else 0
    pcm = (forge, signal, garden, prism)[theme](rng, n + extra, i, side)
    if loop:
        # Fold an extra third of a second across the join. The final sample
        # and the first sample are neighbours in the same continuous signal.
        for j in range(extra):
            k = smooth(j / extra) * tau / 4
            pcm[j] = cos(k) * pcm[n + j] + sin(k) * pcm[j]
        return pcm[:n]
    if i >= 12:
        pcm = [
            v
            * smooth(t / (0.008 if i in (12, 19) else 0.043))
            * exp(-t * (13 if i in (12, 19) else 8))
            for t, v in enumerate_time(pcm)
        ]
    if i in (5, 6, 16, 18):
        pcm.reverse()
        # Pull the reversed event towards the action, leaving a soft tail.
        offset = int(n * (0.47 if i in (5, 6) else 0.31))
        pcm = pcm[offset:] + [0.0] * offset
    tail = 0.03 if i < 7 else 0.24 if i < 12 else 0.12
    return [
        v * smooth(j / (0.005 * RATE)) * smooth((n - 1 - j) / (RATE * tail))
        for j, v in enumerate(pcm)
    ]


def render(theme):
    frames = array("h")
    for i, n in enumerate(LENGTHS):
        pair = [instrument(theme, i, side) for side in range(2)]
        rms = sqrt(sum(v * v for channel in pair for v in channel) / (2 * n))
        peak = max(abs(v) for channel in pair for v in channel)
        target = LEVELS[i] if i < 12 else CUES[i - 12]
        gain = 32767 * min(0.54 / peak, target / rms)
        samples = array("h", [0]) * (2 * n)
        for channel in range(2):
            samples[channel::2] = array("h", (round(v * gain) for v in pair[channel]))
        frames.extend(samples)
    if sys.byteorder != "little":
        frames.byteswap()
    if len(frames) != 2 * RATE * 24:
        raise ValueError("Unexpected bank length")
    return frames.tobytes()


def main():
    OUT.mkdir(exist_ok=True, parents=True)
    for i, name in enumerate(NAMES):
        target = OUT / (name + ".wav")
        with wave.open(str(target), "wb") as out:
            out.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
            out.writeframes(render(i))
        print(name, sha256(target.read_bytes()).hexdigest(), flush=True)


if __name__ == "__main__":
    main()

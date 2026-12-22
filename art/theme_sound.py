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
from runpy import run_path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
from theme_catalog import catalog  # noqa: E402

RATE = 24000
OUT = Path(__file__).resolve().parents[1] / ".build" / "assets"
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


def seconds(n):
    return (k / RATE for k in range(n))


def enumerate_time(signal):
    return ((k / RATE, v) for k, v in enumerate(signal))


def instrument(voice, seed, i, side):
    rng = random.Random(seed + side * 103 + i)
    loop = 7 <= i < 10
    n = LENGTHS[i]
    extra = RATE // 3 if loop else 0
    pcm = voice(rng, n + extra, i, side)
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


def render(voice, seed):
    frames = array("h")
    for i, n in enumerate(LENGTHS):
        pair = [instrument(voice, seed, i, side) for side in range(2)]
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


def build_bank(design, target):
    # Build tool only. The application gets PCM samples, never a Python module.
    source = run_path(str(design.folder / "sound.py"))
    if "bank" in source:
        data = source["bank"]()
        target.write_bytes(data)
    else:
        data = render(source["voice"], design.seed)
        with wave.open(str(target), "wb") as out:
            out.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
            out.writeframes(data)
    print(design.key, sha256(target.read_bytes()).hexdigest(), flush=True)


def main():
    OUT.mkdir(exist_ok=True, parents=True)
    for design in catalog():
        build_bank(design, OUT / (design.key + ".wav"))


if __name__ == "__main__":
    main()

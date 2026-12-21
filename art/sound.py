#!/usr/bin/env python3
"""Render Magic's original stereo instruments offline using only the standard library.

Copyright 2026 @Matt-D333. SPDX-License-Identifier: GPL-3.0-only.
The WAV is a sample bank. See docs/SOUND.md for the layout and gain structure.
"""

from __future__ import annotations

import argparse
import math
import random
import struct
import sys
import wave
from array import array
from base64 import b64decode, b64encode
from hashlib import sha256
from io import BytesIO
from math import cos, exp, sin, sqrt, tau
from pathlib import Path

RATE = 24000
BANK = Path(__file__).resolve().parent.parent / "docs" / "media" / "magic.js"
PREFIX = '// Generated with art/sound.py --render. GPL-3.0-only, @Matt-D333.\nconst magicBank = "'
SUFFIX = '";\n'
SECONDS = 60


def ease(x):
    x = min(1, max(0, x))
    return x * x * (3 - 2 * x)


def band(rng, n, hz, width):
    # Resonant air with finite, controllable bandwidth. Settle before the cut.
    r = exp(-math.pi * width / RATE)
    a = 2 * r * cos(tau * hz / RATE)
    b = r * r
    x = y = 0.0
    out = []
    for i in range(n + 2000):
        z = rng.random() - 0.5 + a * x - b * y
        if i >= 2000:
            out.append(z - y)
        y, x = x, z
    f = sqrt(n / sum(v * v for v in out))
    return [v * f for v in out]


def mist(rng, n, bands):
    x = [0.0] * n
    for f, w, g in bands:
        y = band(rng, n, f, w)
        x = [a + b * g for a, b in zip(x, y)]
    return x


def hall(x, stretch, wet):
    # Decorrelate early returns and diffuse the shared late field.
    y = x[:]
    for duration, feedback in [
        (0.0131, 0.55),
        (0.0197, 0.57),
        (0.0331, 0.45),
        (0.0483, 0.41),
    ]:
        lag = int(duration * stretch * RATE) | 1
        z = [-feedback * p for p in y]
        for i in range(lag, len(y)):
            z[i] += y[i - lag] + feedback * z[i - lag]
        y = z
    return [a + wet * b for a, b in zip(x, y)]


def breath(which, rng, index, side, reverse):
    n = 9000 if reverse else 6000
    tint = (0.83, 1.18, 0.95, 0.77, 1.07, 0.92, 1.10)[index]
    hz = (523.25 if which == "A" else 392.0) * (0.87 if reverse else 1)
    bands = [
        (hz * tint, 165, 0.56),
        (hz * 2.98 * tint, 470, 0.40),
        (hz * 5.7, 1100, 0.115),
    ]
    if which == "B":
        bands = [
            (hz, 58, 0.5),
            (hz * 1.5, 73, 0.38),
            (hz * 3, 136, 0.34),
            (hz * 5, 900, 0.19),
        ]
    air = mist(rng, n, bands)
    root = [1, 1.5, 2, 1.125, 1.5, 1, 1.5][index] * hz
    x = []
    for i in range(n):
        t = i / RATE
        a = i / n
        if reverse:
            env = ease(a / 0.67) * ease((1 - a) / 0.47)
            tone = sin(tau * root * t * (1.064 - 0.068 * a) + 0.37 * side)
        else:
            env = (
                ease(t / (0.046 + 0.006 * (index % 3)))
                * exp(-9 * t)
                * ease((1 - a) / 0.50)
            )
            tone = sin(tau * root * t * (0.997 + 0.004 * a) + 0.25 * side)
        x.append(env * (air[i] + (0.08 if which == "A" else 0.28) * tone))
    return hall(x, 1 + 0.15 * side, 0.44)


def veil(which, rng, index, side):
    # Build a seamless four-second band of air, then add periodic orbiting partials.
    n = 4 * RATE
    overlap = RATE // 2
    hz = ((261.6256, 523.251, 1046.5) if which == "A" else (196, 392, 784))[index]
    air = mist(
        rng,
        n + overlap,
        [
            (hz, 50, 0.48),
            (hz * 1.5, 84, 0.28),
            (hz * 2, 180, 0.21),
            (1230 + index * 590, 950, 0.10),
        ],
    )
    for i in range(overlap):
        u = ease(i / overlap) * math.pi / 2
        air[i] = air[n + i] * cos(u) + air[i] * sin(u)
    x = air[:n]
    level = 0.27 if which == "A" else 0.55
    parts = [(0.5, 0.48), (1, 0.75), (1.5, 0.67), (2, 0.26), (2.25, 0.16)]
    if index == 2:
        parts = [(1, 0.62), (1.25, 0.37), (1.5, 0.56), (2, 0.17), (3, 0.11)]
    for j, (ratio, gain) in enumerate(parts):
        cycles = round(4 * ratio * hz)
        p = 1.24 * j + 2.7 * index
        detune = side * (0.13 + 0.08 * j)
        for i in range(n):
            theta = tau * i / n
            tone = sin(
                cycles * theta + p + detune + 0.42 * sin(theta * (1 + j % 2) + p)
            )
            x[i] += (
                tone
                * gain
                * level
                * (1 + 0.29 * sin((1 + j % 3) * theta + p + side * 0.3))
            )
    return x


def release(which, rng, heavy, side):
    # Shared airy impulse, pitched body, widening halo, soft subs. No hard clicks.
    n = 2 * RATE
    base = 130.8128 if which == "A" else 98.0
    bands = (
        [(180, 140, 0.66), (445, 350, 0.32), (1110, 800, 0.23)]
        if heavy
        else [
            (615, 320, 0.34),
            (1440, 640, 0.37),
            (3050, 1200, 0.18),
            (5010, 1900, 0.055),
        ]
    )
    air = mist(rng, n, bands)
    x = []
    for i in range(n):
        t = i / RATE
        env = ease(t / (0.028 if heavy else 0.014))
        if heavy:
            hz = base * (0.5 if which == "A" else 0.75)
            phase = tau * (hz * t + 4.2 * (1 - exp(-t * 34)))
            core = (
                sin(phase) + 0.46 * sin(2 * phase + 0.3) + 0.22 * sin(3 * phase)
            ) * exp(-6.7 * t)
            x.append(env * (core + 0.45 * air[i] * exp(-7.4 * t)))
        else:
            bloom = (
                0.54 * sin(tau * (base * 2 * t + 2.2 * (1 - exp(-t * 25))))
                + 0.22 * sin(tau * base * 3 * t)
            ) * exp(-6.4 * t)
            x.append(
                env * (bloom + air[i] * (0.43 * exp(-t * 22) + 0.28 * exp(-t * 4.8)))
            )
    if not heavy:
        rng2 = random.Random(7100 + (which == "B"))
        for j, r in enumerate([2, 3, 4, 6, 8, 9, 12, 4, 6, 8, 12, 9, 15, 16]):
            start = (j / 14) ** 1.6 * 0.62 + 0.025 * rng2.random()
            p = rng2.random() * tau
            drift = 1 + rng2.uniform(-0.002, 0.002)
            pan = rng2.uniform(-0.42, 0.42)
            amp = (
                (0.082 if j < 7 else 0.027)
                * (1 + side * pan)
                * (0.88 if which == "A" else 1.25)
            )
            for i in range(int(start * RATE) + 1, n):
                t = i / RATE - start
                x[i] += (
                    amp
                    * ease(t / (0.06 if j < 6 else 0.15))
                    * exp(-t * (2.9 + j % 3 * 0.63))
                    * sin(tau * base * r * drift * t + p + side * 0.13)
                )
    return hall(x, 1 + 0.11 * side, 0.34 if heavy else 0.87)


# Mist is designed for listening alongside music. The light appears almost
# immediately, blurs gradually and leaves no repeating pitched note. The
# corresponding dust uses a shorter inward sweep with a longer diffuse tail.
def filament(rng, index, side):
    reverse = index >= 5
    n = 9000 if reverse else 6000
    root = (820, 980, 885, 1030, 940, 755, 890)[index]
    air = mist(
        rng,
        n,
        [
            (root, 245, 0.34),
            (root * 1.73, 315, 0.38),
            (2760, 710, 0.16),
            (3860, 1080, 0.052),
        ],
    )
    dust = mist(rng, n, [(675, 188, 0.44), (1210, 204, 0.37), (2270, 520, 0.11)])
    x = []
    for i in range(n):
        t = i / RATE
        if reverse:
            u = ease(t / 0.16)
            amp = ease(t / 0.025) * exp(-13 * t) * 0.28 + ease(t / 0.14) * exp(
                -16 * max(0, t - 0.112)
            )
            freq = root * 1.93
            phase = tau * freq * (t + 0.094 * (1 - exp(-4 * t)))
            thread = air[i] * (1 - u) + dust[i] * u
        else:
            u = ease(t / 0.079)
            amp = ease(t / 0.016) * exp(-14 * t)
            freq = root * 1.72
            phase = tau * freq * (t - 0.025 * (1 - exp(-9 * t)))
            thread = dust[i] * (1 - u) + air[i] * u
        # A few reflected points of light. Each is very short and slightly
        # off the pitch of its neighbours so a paragraph never plays a tune.
        faint = 0.074 * sin(phase + side * 0.13) + 0.029 * sin(
            1.47 * phase + 0.8 + side * 0.31
        )
        x.append(amp * (thread + faint))
    return hall(x, 1 + side * 0.135, 0.52)


def current(rng, index, side):
    # Overlap-add to a periodic bed of filtered air. No organ-like drone.
    n = 4 * RATE
    overlap = RATE // 2
    root = (423, 859, 1610)[index]
    air = mist(
        rng,
        n + overlap,
        [
            (root, 0.35 * root, 0.55),
            (root * 1.5, 0.19 * root, 0.34),
            (root * 2.07, 0.104 * root, 0.10),
            (3210, 890, 0.065),
        ],
    )
    for i in range(overlap):
        u = ease(i / overlap) * math.pi / 2
        air[i] = air[n + i] * cos(u) + air[i] * sin(u)
    x = []
    for i in range(n):
        a = i * tau / n
        lift = 1 + 0.086 * cos(a + side * 0.33) + 0.059 * sin(3 * a + index * 1.7)
        # Harmonic flecks only become audible at the very top of the arc.
        glow = (
            0.041
            * sin(4 * root * a + 0.27 * sin(2 * a) + 0.22 * side)
            * (0.5 + 0.5 * sin(a + index * 2)) ** 3
        )
        x.append(lift * air[i] + glow)
    return x


def unravel(rng, heavy, side):
    # Air expanding across the edges of the screen, followed by very faint
    # streaks at different depths. Keep the low end clear for music.
    n = 2 * RATE
    bands = (
        [(245, 155, 0.16), (421, 204, 0.43), (692, 330, 0.34), (1290, 540, 0.09)]
        if heavy
        else [
            (918, 412, 0.25),
            (1570, 510, 0.37),
            (2430, 695, 0.22),
            (4310, 1010, 0.036),
        ]
    )
    air = mist(rng, n, bands)
    x = []
    for i in range(n):
        t = i / RATE
        inrush = ease(t / 0.044) * exp(-7.8 * t)
        flourish = ease(t / 0.112) * exp(-5.8 * max(0, t - 0.093))
        glow = ease(t / 0.25) * exp(-3.8 * max(0, t - 0.24))
        env = (
            0.51 * inrush + 0.63 * flourish + 0.09 * glow
            if heavy
            else 0.68 * inrush + 0.36 * flourish + 0.18 * glow
        )
        x.append(env * air[i])
    for j in range(4 if heavy else 11):
        begin = 0.035 + j * (0.036 if heavy else 0.049) + 0.014 * sin(j + side * 0.15)
        hz = (
            (308, 465, 610, 929)[j % 4]
            if heavy
            else (1174.7, 1760, 2349.3, 1975.5, 2936.7)[j % 5]
        )
        pan = 0.76 + side * 0.16 * cos(j * 4.1)
        for i in range(int(begin * RATE) + 1, n):
            t = i / RATE - begin
            curve = tau * hz * (t + 0.0025 * sin(9 * t + j))
            halo = ease(t / 0.061) * exp(-6.2 * t)
            x[i] += pan * halo * (0.047 if heavy else 0.045) * sin(curve + side * 0.31)
    return hall(x, 1 + side * 0.118, 0.87)


def texture(which):
    out = array("h")
    for slot in range(12):
        lr = []
        for side in (-1, 1):
            rng = random.Random(8707 + slot * 31 + side + (which == "B") * 153)
            if which == "M":
                if slot < 7:
                    x = filament(rng, slot, side)
                elif slot < 10:
                    x = current(rng, slot - 7, side)
                else:
                    x = unravel(rng, slot == 11, side)
            elif slot < 7:
                x = breath(which, rng, slot, side, slot >= 5)
            elif slot < 10:
                x = veil(which, rng, slot - 7, side)
            else:
                x = release(which, rng, slot == 11, side)
            if not 7 <= slot < 10:
                tail = RATE * (0.035 if slot < 7 else 0.33)
                x = [
                    v * ease((len(x) - i - 1) / tail) * ease(i / (0.006 * RATE))
                    for i, v in enumerate(x)
                ]
            lr.append(x)
        rms = sqrt(sum(v * v for x in lr for v in x) / (2 * len(x)))
        peak = max(abs(v) for x in lr for v in x)
        gain = min(
            0.86 / peak,
            (
                [
                    0.025,
                    0.023,
                    0.029,
                    0.024,
                    0.027,
                    0.024,
                    0.023,
                    0.067,
                    0.061,
                    0.051,
                    0.041,
                    0.089,
                ][slot]
            )
            / rms,
        )
        if which == "M":
            gain = min(
                0.57 / peak,
                (
                    [
                        0.018,
                        0.016,
                        0.019,
                        0.017,
                        0.018,
                        0.0125,
                        0.012,
                        0.042,
                        0.033,
                        0.026,
                        0.016,
                        0.019,
                    ][slot]
                )
                / rms,
            )
        for a, b in zip(*lr):
            out.append(round(a * gain * 32767))
            out.append(round(b * gain * 32767))
    assert len(out) == 18 * 2 * RATE
    if which == "B":
        for i in range(RATE * 2 * 14, len(out)):
            out[i] = round(out[i] * 0.846)
    if sys.byteorder != "little":
        out.byteswap()
    return out.tobytes()


# Ten soft, short accents share one small tail bank. Use a slower envelope
# for frequently repeated gestures. No glockenspiel click on every scroll.
def gesture(index, side):
    n = round(RATE * 0.6)
    rng = random.Random(8117 + index * 29 + side)
    hz, width, delay, bend, gain = (
        (784, 168, 0.028, 0.024, 0.10),  # fingertip
        (1046.5, 315, 0.067, -0.26, 0.04),  # passing current
        (523.25, 97, 0.165, 0.09, 0.13),  # silk
        (1174.66, 83, 0.092, 0.011, 0.23),  # margin
        (587.33, 103, 0.21, 0.33, 0.12),  # gather
        (784, 126, 0.047, -0.084, 0.15),  # scatter
        (660, 210, 0.21, -0.196, 0.13),  # rewind
        (1046.5, 103, 0.044, 0.001, 0.52),  # seal
        (392, 119, 0.135, 0.19, 0.09),  # rift
        (440, 96, 0.142, -0.13, 0.11),  # portal
    )[index]
    x = mist(
        rng,
        n,
        [(hz, width, 0.52), (hz * 1.5, width * 1.3, 0.30), (hz * 2.6, width * 2, 0.09)],
    )
    for i in range(n):
        t = i / RATE
        env = ease(t / delay) * exp(-max(0, t - delay) * (0.0 if index == 4 else 7.4))
        if index in (4, 6):
            env *= ease((0.42 - t) / 0.18)
        q = tau * hz * (t + bend * t * t)
        shine = sin(q + 0.2 * side) + 0.53 * sin(1.5 * q + 0.35 * side)
        if index == 7:
            shine += 0.58 * sin(0.75 * q + 0.29 * side) * ease((t - 0.04) / 0.072)
        x[i] = env * (0.39 * x[i] + gain * shine)
    y = hall(x, 1 + side * 0.17, 0.69)
    return [v * ease((n - i - 1) / (RATE * 0.14)) for i, v in enumerate(y)]


def render():
    accents = array("h")
    for index in range(10):
        lr = [gesture(index, s) for s in (-1, 1)]
        peak = max(abs(a) for x in lr for a in x)
        target = (0.145, 0.118, 0.122, 0.165, 0.17, 0.17, 0.16, 0.20, 0.15, 0.16)[index]
        for a, b in zip(*lr):
            accents.extend(
                (round(a * 32767 * target / peak), round(b * 32767 * target / peak))
            )
    if sys.byteorder != "little":
        accents.byteswap()
    return texture("A") + texture("B") + texture("M") + accents.tobytes()


def encode(raw):
    data = BytesIO()
    with wave.open(data, "wb") as stream:
        stream.setparams((2, 2, RATE, 0, "NONE", "uncompressed"))
        stream.writeframes(raw)
    return PREFIX + b64encode(data.getvalue()).decode("ascii") + SUFFIX


def read_bank(path=BANK):
    # Only a data literal is accepted. Build tools never execute browser code.
    source = path.read_text(encoding="ascii")
    if not (source.startswith(PREFIX) and source.endswith(SUFFIX)):
        raise ValueError("Unexpected sample wrapper")
    blob = b64decode(source[len(PREFIX) : -len(SUFFIX)], validate=True)
    if len(blob) != RATE * SECONDS * 4 + 44:
        raise ValueError("Unexpected Magic sample bank size")
    with wave.open(BytesIO(blob), "rb") as wav:
        if wav.getparams()[:3] != (2, 2, RATE) or wav.getnframes() != SECONDS * RATE:
            raise ValueError("Invalid Magic bank")
        data = wav.readframes(wav.getnframes())
        if len(data) != SECONDS * RATE * 4:
            raise ValueError("Truncated sample bank")
        starts = [
            i + q
            for i in (0, 18, 36)
            for q in (0, 0.25, 0.5, 0.75, 1, 1.25, 1.625, 2, 6, 10, 14, 16)
        ]
        for start in starts + [54 + n * 0.6 for n in range(10)]:
            n = round(start * RATE) * 4
            if max(abs(x) for x in struct.unpack_from("<hh", data, n)) > 30000:
                raise ValueError("Unexpected attack")
    return blob


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--render", action="store_true")
    args = cli.parse_args()
    if args.render:
        BANK.write_text(encode(render()), encoding="ascii", newline="\n")
    print("Magic stereo bank", sha256(read_bank()).hexdigest())

# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).

"""Frost, a fire, a brass bell, music-box teeth, toy wood and falling snow in one small warm room.

Letters are breaths of frost, never notes: five pitches typed in any order would make a tune nobody wrote.
Only the charge, Save and Enter may ring. A struck thing is a sum of its own vibrating modes, whose pitches
are not whole multiples and which each die at their own speed. Every hammer is felt, so nothing starts hard.
Pitches are D major pentatonic in whole-number ratios above 73.5 Hz.

To change a sound, change a word in CHOICE.
"""

import random
import wave
from array import array
from io import BytesIO
from math import cos, exp, log10, pi, sin, sqrt, tan, tau
from sys import byteorder

from theme_sound import LENGTHS, RATE, smooth

CHOICE = {"letter": "keepsakes", "bed": "hearth", "release": "snowbell"}
SEED = 4882
A3, B3, D4, E4, FS4, A4, B4 = 220.5, 245.0, 294.0, 330.75, 367.5, 441.0, 490.0
D5, E5, FS5, A5, B5, D6, E6, FS6 = 588.0, 661.5, 735.0, 882.0, 980.0, 1176.0, 1323.0, 1470.0

# (pitch ratio, level, life) for each mode. A bar free at both ends, a tooth held at one end, a glass
# cup, a small handbell with one mode tuned to a twelfth, a glass lamp no bigger than a pea, and a block of toy wood.
BAR = ((1, 1, 1), (2.756, 0.5, 0.4), (5.404, 0.2, 0.15))
TOOTH = ((1, 1, 1), (6.267, 0.4, 0.25), (17.55, 0.1, 0.1))
GLASS = ((1, 1, 1), (2.32, 0.6, 0.6), (4.25, 0.12, 0.3), (6.63, 0.12, 0.2))
BELL = ((0.5, 0.3, 1.2), (1, 1, 1), (2, 0.7, 0.8), (3, 0.6, 0.7), (4.15, 0.3, 0.5), (5.39, 0.35, 0.4), (8.1, 0.12, 0.2))
LAMP = ((1, 1, 1), (2.32, 0.3, 0.4), (6.63, 1.7, 0.5))
WOOD = ((1, 1, 1), (1.52, 0.7, 0.8), (2.756, 0.4, 0.5), (5.404, 0.1, 0.3))


# ------------------------------------------------------------- things that ring


def seat(pan):
    """Equal-power gains for a place between the left (-1) and the right (1)."""
    a = (pan + 1) * pi / 4
    return cos(a) * sqrt(2), sin(a) * sqrt(2)


def ring(out, at, hz, gain, life, rise, phase=0.0):
    """One mode: a sine that falls to 37% in `life` seconds, with a rounded start."""
    start, w, r = int(at * RATE), tau * hz / RATE, exp(-1 / (life * RATE))
    c, d = 2 * r * cos(w), r * r
    a, b = sin(phase), sin(phase - w) / r
    soft = max(1, int(rise * RATE))
    for i in range(start, min(len(out), start + int(RATE * (7 * life + rise)))):
        k = i - start
        out[i] += gain * a * smooth(k / soft) if k < soft else gain * a
        a, b = c * a - d * b, a


def strike(out, at, hz, gain, body, life, rise, felt=0.001, pan=0.0, split=0.0):
    """A felt hammer meets a body. Felt stays in contact for `felt` seconds, so modes that turn faster than
    that are woken less. No bell or glass is perfectly round: `split` gives each mode a weaker twin at a
    slightly higher pitch, on the other side of the rim, which is why a real one shimmers."""
    for ratio, level, fade in body:
        f = hz * ratio
        if f < 10000:
            level *= gain * (1 + 2 * hz * felt) / (1 + 2 * f * felt)
            for x, g, turn in zip(out, seat(pan), (0.0, 1.6)):
                ring(x, at, f, level * g, life * fade, rise / ratio**0.3)
                if split:
                    ring(x, at, f * (1 + split), 0.35 * level * g, life * fade, rise / ratio**0.3, turn)


def grains(out, rng, count, when, low, high, life, gain, rise=0.004, wrap=False):
    """Many tiny contacts: ice on ice, or little bells shaken together. `when` turns 0..1 into seconds."""
    for j in range(count):
        at, hz = when((j + rng.random()) / count), low * (high / low) ** rng.random()
        level, span = gain * rng.uniform(0.25, 1), life * rng.uniform(0.5, 1.5)
        fleck(out, at, hz, level, span, rise, rng.uniform(-0.8, 0.8), wrap)


def fleck(out, at, hz, gain, life, rise, pan, wrap):
    """One small ring. In a loop, whatever is still sounding at the end carries on at the start."""
    one = [0.0] * int(RATE * (6 * life + rise))
    ring(one, 0, hz, gain, life, rise)
    n, start = len(out[0]), int(at * RATE)
    for x, side in zip(out, seat(pan)):
        for k, v in enumerate(one if wrap else one[: n - start], start):
            x[k % n] += v * side


def shimmer(out, rng, count, notes, gain, life=0.20):
    """A music box heard through a wall: teeth brushed so softly and so often that none stands out."""
    for j in range(count):
        at, hz = 4 * (j + rng.random()) / count, notes[(j + rng.randrange(2)) % len(notes)]
        for ratio, level, fade in TOOTH[:2]:
            level *= gain * rng.uniform(0.6, 1)
            fleck(out, at, hz * ratio, level, life * fade, 0.05, rng.uniform(-0.7, 0.7), True)


# ------------------------------------------------------------- things that breathe


def band(x, hz, q):
    """A band-pass with unit gain at its centre. `hz` may be a function of seconds."""
    s1 = s2 = 0.0
    out = []
    for i in range(0, len(x), 32):
        if i == 0 or callable(hz):
            g = tan(pi * (hz(i / RATE) if callable(hz) else hz) / RATE)
            a = 1 / (1 + g * (g + 1 / q))
        for v in x[i : i + 32]:
            b = (s1 + g * (v - s2)) * a
            low = s2 + g * b
            s1, s2 = 2 * b - s1, 2 * low - s2
            out.append(b / q)
    return out


def settle(sound, step, amount):
    """Even out a loop, block by block and the same in every channel. One loud moment that comes back
    every four seconds becomes a rhythm."""
    n = len(sound[0])
    count = n // step
    power = [sum(v * v for x in sound for v in x[k * step : (k + 1) * step]) for k in range(count)]
    calm = [((power[k - 1] + 2 * power[k] + power[(k + 1) % count]) / 4) ** -amount for k in range(count)]
    gain = []
    for k in range(count):  # straight lines between the middles of the blocks
        a, b = calm[k], calm[(k + 1) % count]
        gain.extend(a + (b - a) * j / step for j in range(step))
    gain = gain[-(step // 2) :] + gain[: -(step // 2)]
    return [[v * g for v, g in zip(x, gain)] for x in sound]


def air(rng, n, hz, q, loop=False):
    """Moving air at RMS 1, filtered twice so that little of it reaches 2 to 5 kHz."""
    x = [rng.random() - 0.5 for _ in range(n)]
    lead = 6000 if loop else 0
    x = band(band(x[-lead:] + x if loop else x, hz, q), hz, q)[lead:]
    if loop:
        x = settle([x], 480, 0.4)[0]
    f = sqrt(n / sum(v * v for v in x))
    return [v * f for v in x]


def lay(out, x, gain, level=None, pan=0.0):
    """Mix one stream of sound into the pair. `level` is a function of seconds."""
    for y, g in zip(out, seat(pan)):
        for i in range(0, min(len(x), len(y)), 24):
            a = g * gain * (level(i / RATE) if level else 1)
            step = (g * gain * level((i + 24) / RATE) - a) / 24 if level else 0
            for k, v in enumerate(x[i : i + 24]):
                y[i + k] += v * (a + step * k)


def breath(out, rng, hz, q, gain, level=None, loop=False, shared=0.6):
    """Air around the listener: part of it common to both ears, so nothing is lost in mono."""
    n = len(out[0])
    lay(out, air(rng, n, hz, q, loop), gain * sqrt(shared), level)
    for pan in (-1, 1):
        lay(out, air(rng, n, hz, q, loop), gain * sqrt((1 - shared) / 2), level, pan)


def wander(rng, depth, low, high):
    """A slow, uneven swell that repeats exactly every four seconds."""
    parts = [(k, rng.random() * tau, 1 / k**0.4) for k in range(low, high + 1)]
    total = sqrt(sum(g * g for _, _, g in parts) / 2)
    return lambda t: max(0.0, 1 + depth / total * sum(g * sin(k * tau * t / 4 + p) for k, p, g in parts))


def puff(rise, hold, fall):
    """Swell, hold and fade, with no corner anywhere."""
    return lambda t: smooth(t / rise) * exp(-max(0.0, t - hold) / fall)


def tone(out, rng, hz, gain, sway):
    """Glass stroked with a wet finger: almost a pure tone, unsteady because the finger sticks and slips."""
    n = len(out[0])
    common, own = wander(rng, sway, 1, 5), [wander(rng, sway, 1, 4) for _ in out]
    p, q = rng.random() * tau, rng.random() * tau
    w = tau * hz / RATE
    for x, mine, side in zip(out, own, (0.0, 0.7)):
        for i in range(0, n, 48):
            a, b = gain * common(i / RATE), gain * 0.3 * mine(i / RATE)
            da, db = (gain * common((i + 48) / RATE) - a) / 48, (gain * 0.3 * mine((i + 48) / RATE) - b) / 48
            for k in range(48):
                x[i + k] += (a + da * k) * sin(w * (i + k) + p) + (b + db * k) * sin(w * (i + k) + q + side)


# ------------------------------------------------------------- the room


def reflections():
    """First and second bounces in a room 4.4 by 3.6 by 2.4 metres, from a left and a right place.

    Every wall returns three quarters of what it gets. Gains are relative to the direct sound."""
    size, ear = (4.4, 3.6, 2.4), (2.2, 1.1, 1.2)
    found = []
    for place, x in enumerate((1.55, 2.85)):
        source = (x, 2.7, 0.9)
        straight = sqrt(sum((a - b) ** 2 for a, b in zip(source, ear)))
        for nx, ny, nz in ((a, b, c) for a in range(-2, 3) for b in range(-2, 3) for c in range(-2, 3)):
            order = abs(nx) + abs(ny) + abs(nz)
            if not 1 <= order <= 2:
                continue
            spot = [m * s + (p if m % 2 == 0 else s - p) for m, s, p in zip((nx, ny, nz), size, source)]
            away = sqrt(sum((a - b) ** 2 for a, b in zip(spot, ear)))
            gain = straight / away * 0.75**order
            sides = seat((spot[0] - ear[0]) / away)
            found.append((place, order, int((away - straight) / 343 * RATE), [gain * g for g in sides]))
    return found


BOUNCES = reflections()


def room(dry, near=1.0, far=0.5, life=0.42):
    """Put a pair into the shared room: direct sound, walls, then a short soft tail."""
    n = len(dry[0])
    out = [[near * v for v in x] for x in dry]
    dull = [list(dry)]
    for _ in range(2):  # curtains and carpet take the highs at every bounce
        layer = []
        for x in dull[-1]:
            y, held = [], 0.0
            for v in x:
                held += 0.55 * (v - held)
                y.append(held)
            layer.append(y)
        dull.append(layer)
    for place, order, lag, sides in BOUNCES:
        x = dull[order][place]
        for ear, g in enumerate(sides):
            g *= 0.55 * far
            out[ear][lag:] = [a + g * b for a, b in zip(out[ear][lag:], x)]
    lags = (617, 709, 797, 887, 1013, 1129, 1249, 1373)
    fall = [10 ** (-3 * lag / (life * RATE)) for lag in lags]
    lines, held = [[0.0] * lag for lag in lags], [0.0] * 8
    for t in range(0, n, lags[0]):
        m = min(lags[0], n - t)
        heads = []
        for j, line in enumerate(lines):
            y, part = held[j], []
            for v in line[t : t + m]:
                y += 0.5 * (v - y)
                part.append(y)
            held[j] = y
            heads.append(part)
        mean = [sum(row) / 4 for row in zip(*heads)]
        for j, line in enumerate(lines):
            g = fall[j]
            line.extend([v + g * (h - s) for v, h, s in zip(dull[1][j & 1][t : t + m], heads[j], mean)])
        for ear in (0, 1):
            a, b, c, d = (heads[k] for k in ((0, 3, 4, 7), (1, 2, 5, 6))[ear])
            for k in range(m):
                out[ear][t + k] += 0.3 * far * (a[k] - b[k] + c[k] - d[k])
    return out


# ------------------------------------------------------------- letters and erases


def touches(*marks):
    """Several small touches as one level: each is (seconds, strength, rise, fall)."""
    return lambda t: sum(g * smooth((t - at) / rise) * exp(-max(0.0, t - at - rise) / fall) for at, g, rise, fall in marks)


def letter_keepsakes(rng, i, out):
    """The five small things a letter leaves under the line. Each has its own shape in time: two touches, a
    scatter, one round touch and a brush, a growth in steps, and a flutter. None of them is a note."""
    if i == 0:  # the cap of a lamp settling on its wire
        breath(out, rng, 780, 1.1, 1, touches((0, 1, 0.036, 0.014), (0.064, 0.6, 0.018, 0.024)), shared=0.4)
        for at, gain in ((0.0, 1.2), (0.064, 0.7)):
            strike(out, at, A5, gain, LAMP, 0.018, 0.026, 0.0010)
    elif i == 1:  # a pinch of gold let go over paper: nine grains, thinning out
        when, strength = (0, 17, 31, 50, 66, 89, 113, 146, 176), (0.75, 1, 0.7, 0.85, 0.5, 0.6, 0.36, 0.3, 0.16)
        breath(out, rng, 930, 1.3, 1, touches(*((ms / 1000, g, 0.007, 0.0045) for ms, g in zip(when, strength))))
    elif i == 2:  # a berry rolling against its leaf
        breath(out, rng, 440, 2.4, 1.1, touches((0, 1, 0.036, 0.016)))
        breath(out, rng, lambda t: 980 - 1100 * t, 1.6, 0.75, touches((0.050, 1, 0.034, 0.030)))
    elif i == 3:  # frost growing six arms, each a little further out
        steps = touches(*((0.013 * k, 0.35 + 0.13 * k, 0.012, 0.010 + 0.007 * k) for k in range(6)))
        breath(out, rng, lambda t: 520 + 380 * smooth(t / 0.09), 1.05, 1, steps, shared=0.4)
        grains(out, rng, 9, lambda u: 0.01 + 0.10 * u, 5500, 8500, 0.005, 0.10)
    else:  # a wick catching: a quick soft puff that flutters and thins
        flutter, swell = wander(rng, 0.55, 90, 210), puff(0.026, 0.03, 0.060)
        breath(out, rng, 420, 1.2, 0.7, lambda t: swell(t) * flutter(t))
        breath(out, rng, 790, 2.0, 0.8, lambda t: swell(t) * flutter(t))
    return room(out, 1, 0.40, 0.3)


def letter_frost(rng, i, out):
    """A crystal forming: five breaths of frost, three with the trace of one music-box tooth inside. Each
    has a soft start and a tail as long as its slot, so that quick typing flows instead of pattering."""
    swell = puff(0.068, 0.06, 0.15)
    if i == 0:  # frost climbing the glass
        breath(out, rng, lambda t: 500 + 700 * smooth(t / 0.17), 1.2, 1, swell)
    elif i == 1:  # warm breath on the pane
        breath(out, rng, 440, 0.9, 1, swell)
    elif i == 2:  # a crystal's two edges
        breath(out, rng, 560, 1.8, 0.8, swell)
        breath(out, rng, 1300, 2.0, 0.55, puff(0.08, 0.09, 0.11))
    elif i == 3:  # powder settling
        breath(out, rng, lambda t: 430 + 900 * exp(-t / 0.07), 1.2, 1, swell)
        grains(out, rng, 16, lambda u: 0.03 + 0.18 * u, 5500, 8500, 0.006, 0.10)
    else:  # a small lamp warming
        breath(out, rng, 820, 1.2, 0.9, puff(0.080, 0.07, 0.14))
        breath(out, rng, 350, 1.6, 0.45, swell)
    if i in (0, 2, 4):
        strike(out, 0.010, A5, 2.2, TOOTH, 0.070, 0.070, 0.0006, (-0.4, 0, 0.5, 0, 0.1)[i])
    return room(out, 1, 0.65)


def letter_wool(rng, i, out):
    """A mitten brushing painted wood. Lower and warmer than frost, with no pitch at all."""
    first, last, q = ((620, 380, 1.3), (360, 560, 1.4), (470, 470, 0.8), (800, 620, 1.6), (420, 330, 1.6))[i]
    fine, swell = wander(rng, 0.20, 120, 300), puff(0.082, 0.07, 0.15)
    breath(out, rng, lambda t: first + (last - first) * smooth(t / 0.18), q, 1, lambda t: swell(t) * fine(t))
    return room(out, 1, 0.65)


def letter_musicbox(rng, i, out):
    """For comparison only: five clear teeth. In any order they make a wandering tune. They are only D and A,
    because one more note of the scale is enough for a random order to spell the start of a carol."""
    hz = (A5, D5, D6, A4, D4)[i]
    strike(out, 0, hz, 1, TOOTH, 0.060 * (D5 / hz) ** 0.4, 0.040, 0.0002, (-0.4, 0.3, 0.1, -0.2, 0.45)[i])
    strike(out, 0, FS4, 0.25, WOOD, 0.018, 0.018, 0.001)
    return room(out, 1, 0.55)


def erase(rng, i, out):
    """Breath, never a note. A crystal blown to powder, then a candle put out."""
    if i == 0:
        fine, swell = wander(rng, 0.25, 110, 260), puff(0.11, 0.11, 0.07)
        breath(out, rng, lambda t: 430 + 620 * exp(-t / 0.10), 1.1, 1, lambda t: swell(t) * fine(t))
        grains(out, rng, 16, lambda u: 0.05 + 0.20 * u, 5600, 8600, 0.005, 0.06)
    else:
        breath(out, rng, lambda t: 360 + 420 * exp(-t / 0.07), 1.0, 1, puff(0.10, 0.11, 0.055))
        breath(out, rng, 1250, 1.6, 0.2, puff(0.12, 0.11, 0.05))
        breath(out, rng, 6800, 1.5, 0.05, puff(0.17, 0.17, 0.06))
    return room(out, 1, 0.5)


# ------------------------------------------------------------- the charge


def gap(sound, *centres):
    """Press a hollow about two thirds of an octave wide into a sound, so that a letter can be heard through it."""
    for hz in centres:
        sound = [[v - 0.7 * u for v, u in zip(x, band(x, hz, 2.2))] for x in sound]
    return sound


def bed_hearth(rng, k, out):
    """A fire across the room, then breath over the rims of glasses, then a music box behind a wall."""
    if k == 0:
        for hz, q, gain in ((170, 0.9, 0.40), (300, 0.9, 0.75), (500, 1.1, 0.70), (780, 1.2, 0.22)):
            gust, flicker = wander(rng, 0.10, 1, 7), wander(rng, 0.10, 11, 38)
            breath(out, rng, hz, q, gain, lambda t, g=gust, f=flicker: g(t) * f(t), True)
        tone(out, rng, A3, 0.34, 0.10)
    elif k == 1:
        breath(out, rng, 560, 0.9, 0.55, wander(rng, 0.10, 1, 7), True)
        for hz in (D4, A4):
            breath(out, rng, hz, 6, 0.50, wander(rng, 0.10, 1, 7), True)
            tone(out, rng, hz, 0.62, 0.10)
    else:
        breath(out, rng, 1000, 1.3, 0.60, wander(rng, 0.10, 1, 7), True)
        shimmer(out, rng, 84, (FS5, D6, A5), 1.6)
        grains(out, rng, 620, lambda u: 4 * u, 5400, 8800, 0.030, 0.06, 0.008, True)


def bed_lamps(rng, k, out):
    """Lamps warming one behind another: brushed teeth on E, F sharp and B, with only a little air."""
    air_hz, notes, count = ((420, (B4, E4, FS4), 120), (640, (E5, B4, FS5), 100), (1100, (B5, E6, FS6), 92))[k]
    breath(out, rng, air_hz, 1.0, (0.95, 0.75, 0.62)[k], wander(rng, 0.10, 1, 7), True)
    shimmer(out, rng, count, notes, 0.52, 0.24)


def bed_window(rng, k, out):
    """Wind and dry snow at the window. Air only, moving up and down, with no note and no chord."""
    centre, q = ((430, 1.6), (720, 2.2), (1150, 2.4))[k]
    for share, spread in ((1.0, 1.0), (0.5, 1.45), (0.5, 0.7)):
        move, gust = wander(rng, 0.14, 1, 9), wander(rng, 0.10, 2, 11)
        breath(out, rng, lambda t, s=spread, m=move: centre * s * m(t), q, share, gust, True, 0.5)
    if k == 2:
        grains(out, rng, 420, lambda u: 4 * u, 5600, 9000, 0.008, 0.12, 0.004, True)


# ------------------------------------------------------------- Enter

# Most Enters come after a short reply, when the mixer plays the light layer almost alone. So the light
# layer is a whole event: an arrival, some warmth and then falling snow. The second layer is what a full
# garland adds, and it has a shape of its own, so that a full Enter is not a small one turned up.


def snow(out, rng, gain, first, last, rise, fall):
    """Snow leaving a branch: a soft rush that drops in pitch as it lands, uneven like loose powder. It
    starts in the middle under the star and arrives at the sides a moment later."""
    for shared, share, late in ((0.85, 0.75, 0.0), (0.1, 1.0, 0.07)):
        fine, swell = wander(rng, 0.25, 60, 160), puff(rise + late, 0.8 * rise + late, fall)
        breath(out, rng, lambda t: last + (first - last) * exp(-t / 0.35), 1.0, gain * share,
               lambda t, f=fine, s=swell: s(t) * f(t), shared=shared)
    breath(out, rng, 7000, 1.6, 0.14 * gain, puff(rise + 0.05, rise + 0.05, fall * 0.8), shared=0.4)


# When each lamp lets go, its pitch and its place: out from the star, down both sides and back to the middle.
# They only fall in pitch, two or fewer to a note and never evenly, so they are a scatter and not a tune.
LAMPS = ((0.060, FS6, 0.1), (0.100, FS6, -0.5), (0.113, D6, 0.55), (0.158, D6, 0.85), (0.171, B5, -0.8),
         (0.214, B5, -0.7), (0.243, A5, 0.6), (0.262, A5, 0.3), (0.301, FS5, -0.15))


def gust(out, rng, gain):
    """Wind with snow in it, crossing the bottom of the screen from right to left. It is fullest 0.4 seconds
    after Enter, when the picture is, and then the last flakes take a second to settle on the left."""
    for hz, q, share, late in ((700, 1.1, 1.0, 0.0), (460, 1.2, 0.8, 0.02), (1050, 1.3, 0.5, -0.02)):
        x = air(rng, len(out[0]), lambda t, f=hz: f * (0.75 + 0.35 * exp(-(((t - 0.38) / 0.25) ** 2))), q)
        fine = wander(rng, 0.15, 50, 150)
        for ear, y in enumerate(out):
            def level(t, late=late, fine=fine, ear=ear):
                after = max(0.0, t - 0.41 - late)
                swell = smooth((t - 0.26 - late) / 0.16) * (0.55 * exp(-after / 0.10) + 0.45 * exp(-after / 1.1))
                return swell * fine(t) * seat(1 - 2 * smooth((t - 0.20 - late) / 0.38))[ear]
            lay([y], x, gain * share, level)


def release_snowbell(rng, full, out):
    """One brass bell under a felt clapper, and the snow it shakes loose. One touch, then a long fall.

    A full garland adds three things, timed to the picture: a wooden sill under the bell, lamps letting go
    down both sides and back to the middle, and then a gust that carries the snow across."""
    if full:
        strike(out, 0, A3, 0.25, WOOD, 0.080, 0.040, 0.0010)
        strike(out, 0.010, D4, 0.25, WOOD, 0.075, 0.040, 0.0010)
        for at, hz, pan in LAMPS:
            strike(out, at, hz, 0.72 - 1.5 * at, LAMP, 0.07, 0.025, 0.0001, pan, 0.003)
        gust(out, rng, 0.9)
        return room(out, 1, 0.7, 0.6)
    # The small garland gives in the middle, its lengths swing down, and they slip off at both ends by 0.55 seconds.
    slip = lambda t: smooth((t - 0.22) / 0.20) * smooth((0.66 - t) / 0.16)
    strike(out, 0, D4, 1.25, BELL, 0.25, 0.048, 0.0003, 0.0, 0.0016)
    breath(out, rng, lambda t: 340 + 160 * exp(-t / 0.08), 1.0, 0.62, puff(0.055, 0.045, 0.06))
    breath(out, rng, lambda t: 380 + 460 * exp(-((t / 0.19) ** 2)), 1.1, 0.55, puff(0.14, 0.18, 0.12), shared=0.4)
    breath(out, rng, lambda t: 560 + 900 * max(0, t - 0.25), 1.2, 0.15, slip, shared=0.05)
    breath(out, rng, 7000, 1.6, 0.04, puff(0.18, 0.16, 0.10), shared=0.4)  # one pinch of snow
    return room(out, 0.9, 0.5, 0.4)


def release_starlight(rng, full, out):
    """Celesta bars on E, A and B, brushed together and then scattering outwards. Brighter than the bell."""
    if full:
        strike(out, 0, B3, 1.1, WOOD, 0.08, 0.040, 0.0010)
        strike(out, 0.012, E4, 1.2, WOOD, 0.07, 0.040, 0.0010)
        bars, first, spread, level = (E6, B5, E5, FS6, B4, E6, A5, E5, B5, B4), 0.10, 0.62, 0.42
    else:
        for hz, pan in ((E4, 0.0), (B4, -0.3), (A4, 0.3)):
            strike(out, 0, hz, 0.60, BAR, 0.22, 0.036, 0.0008, pan, 0.0014)
        bars, first, spread, level = (E5, B4, A5, E5, B4, E5), 0.14, 0.26, 0.17
    for j, hz in enumerate(bars):
        at = first + spread * (j + 0.6 * rng.random()) / len(bars)
        side = (-1) ** j * min(0.9, 0.2 + 0.09 * j)
        strike(out, at, hz, level * (1 - 0.05 * j), BAR, 0.24, 0.045, 0.0008, side, 0.0014)
    breath(out, rng, 390, 1.0, 0.62, puff(0.052, 0.042, 0.11))
    snow(out, rng, 0.26, 900, 440, 0.17, 0.44 if full else 0.20)
    return room(out, 0.9, 0.85, 0.8 if full else 0.5)


def release_avalanche(rng, full, out):
    """No bell and no chord: a loaded branch lets go. A soft fall, then a second and wider one behind it."""
    breath(out, rng, lambda t: (300 if full else 320) + 220 * exp(-t / 0.09), 1.1, 1.0, puff(0.052, 0.042, 0.12))
    snow(out, rng, 0.36, 700, 350, 0.18, 0.44 if full else 0.20)
    if full:
        fine, late = wander(rng, 0.3, 50, 150), puff(0.22, 0.2, 0.34)
        breath(out, rng, lambda t: 520 + 900 * exp(-t / 0.4), 1.1, 0.75,
               lambda t: late(t - 0.16) * fine(t) if t > 0.16 else 0.0, shared=0.1)
    grains(out, rng, 90 if full else 50, lambda u: 0.05 + (0.9 if full else 0.45) * u**1.4, 5500, 8800, 0.010, 0.05)
    return room(out, 0.9, 0.7, 0.6 if full else 0.4)


# ------------------------------------------------------------- the rest


def cue(rng, i, out):
    """Ten small rewards. They differ first in how they move: one touch, three strokes, a slow roll, an even line,
    two folds, an opening, a rising spiral, a comb, a string drawn past, and a breath that goes in and comes out."""
    far, sparks = 0.55, None
    if i == 0:  # click: some small thing set down on pine. Six ornaments share it, so it names none of them
        needles, swell = wander(rng, 0.3, 130, 330), puff(0.060, 0.04, 0.05)
        breath(out, rng, lambda t: 520 + 380 * exp(-t / 0.05), 1.1, 0.5, lambda t: swell(t) * needles(t))
        strike(out, 0, A4, 0.90, WOOD, 0.050, 0.045, 0.0010)
    elif i == 1:  # scroll: snow brushed off a sleeve in three strokes, each lower and further away
        for at, hz, gain in ((0, 1180, 1), (0.125, 860, 0.66), (0.265, 640, 0.42)):
            fine, stroke = wander(rng, 0.3, 100, 260), touches((at, gain, 0.104, 0.026))
            breath(out, rng, hz, 1.3, 0.5, lambda t, f=fine, s=stroke: s(t) * f(t))
    elif i == 2:  # drag: red satin following the hand. It rolls over slowly: bright side, dull back, bright side
        for hz, pan, middles in ((880, 0.35, (0.15, 0.45)), (430, -0.35, (0.30,))):
            roll = lambda t, m=middles: sum(smooth(1 - abs(t - k) / 0.14) * (1.1 - 0.8 * k) for k in m)
            breath(out, rng, hz, 1.3, 0.32, roll)
            lay(out, air(rng, len(out[0]), hz, 1.3), 0.38, roll, pan)
    elif i == 3:  # selection: a fine gold thread drawn through paper, even all the way, and then it stops
        catch, line = wander(rng, 0.35, 200, 480), lambda t: smooth(t / 0.075) * smooth((0.33 - t) / 0.07)
        breath(out, rng, lambda t: 760 + 1500 * t, 2.0, 0.5, lambda t: line(t) * catch(t))
    elif i == 4:  # copy: paper folded twice round something wooden
        for at, hz, fall in ((0.0, 760, 0.035), (0.13, 560, 0.06)):
            swell, crinkle = puff(0.045, 0.04, fall), wander(rng, 0.25, 140, 320)
            breath(out, rng, hz, 1.0, 0.5, lambda t, a=at, s=swell, c=crinkle: s(t - a) * c(t) if t > a else 0.0)
        strike(out, 0.14, D4, 0.45, WOOD, 0.045, 0.030, 0.0010)
    elif i == 5:  # paste: the bow pulled loose, the paper opening, a little light let out
        crinkle, swell = wander(rng, 0.4, 110, 280), puff(0.07, 0.07, 0.09)
        breath(out, rng, lambda t: 480 + 1100 * smooth(t / 0.28), 1.2, 0.5, lambda t: swell(t) * crinkle(t))
        brush(out, 0.10, (A4, D5, A5), 0.16, 0.10)
    elif i == 6:  # undo: loose snow lifted off the ground, circling faster and closer until it is one crystal
        lift, turn = lambda t: smooth(t / 0.38) * smooth((0.47 - t) / 0.09), lambda t: tau * (2.2 * t + 8 * t * t)
        x = air(rng, len(out[0]), lambda t: 430 + 1700 * t, 1.5)
        for ear, side in enumerate(out):
            place = lambda t, e=ear: seat((1 - t / 0.7) * cos(turn(t)))[e]
            lay([side], x, 0.5, lambda t, p=place: lift(t) * (0.62 + 0.38 * sin(turn(t))) * p(t))
        breath(out, rng, 430, 1.2, 0.12, lambda t: smooth(t / 0.15) * smooth((0.35 - t) / 0.2))
        sparks = 26, lambda u: 0.08 + 0.32 * u, 5500, 8800, 0.006, 0.06, 0.004
    elif i == 7:  # save: a thumb drawn once across the comb of the music box
        brush(out, 0.0, (D5, A4, A5, E5, D6), 0.5, 0.17)
        breath(out, rng, 640, 1.1, 0.24, puff(0.07, 0.07, 0.12))
        far = 0.8
    elif i == 8:  # switch apps: a garland of small bells drawn past, muffled by pine
        breath(out, rng, lambda t: 560 + 900 * t, 1.2, 0.34, puff(0.10, 0.13, 0.08))
        sparks = 70, lambda u: 0.02 + 0.26 * u, 5400, 8800, 0.030, 0.10, 0.012
    else:  # cross displays: one warm breath goes into a wreath on the left and comes out of its twin on the right
        for at, first, last, pan in ((0, 900, 480, -0.75), (0.25, 480, 980, 0.75)):
            swell = lambda t, a=at: smooth((t - a) / 0.19) * smooth((a + 0.30 - t) / 0.12)
            pitch = lambda t, a=at, f=first, g=last: f + (g - f) * smooth((t - a) / 0.22)
            lay(out, air(rng, len(out[0]), pitch, 1.5), 0.5, swell, pan)
        breath(out, rng, 520, 1.4, 0.10, puff(0.20, 0.24, 0.05))
        strike(out, 0.28, A4, 0.16, GLASS, 0.10, 0.08, 0.0012, 0.5, 0.004)
        far = 0.7
    out = [dull(x, 2600) for x in out]
    if sparks:  # ice and tiny bells, as faint as before the cues were raised
        count, when, low, high, life, gain, rise = sparks
        grains(out, rng, count, when, low, high, life, 0.4 * gain, rise)
    return room(out, 1, far, 0.5)


def dull(x, hz):
    """Cloth over a sound: twelve decibels less for every octave above `hz`."""
    a = b = 0.0
    step, out = 1 - exp(-tau * hz / RATE), []
    for v in x:
        a += step * (v - a)
        b += step * (a - b)
        out.append(b)
    return out


def brush(out, at, notes, gain, life):
    """Several teeth of the comb in one soft sweep, close enough to be heard as a single thing."""
    for j, hz in enumerate(notes):
        strike(out, at + 0.012 * j, hz, gain * (D5 / hz) ** 0.5, TOOTH, life, 0.045, 0.0006, 0.35 * (-1) ** j, 0.002)


# ------------------------------------------------------------- the bank

# What each cue should reach in the Mist mix at full volume, in LUFS over its loudest tenth of a second
# (letters and erases) or 0.4 seconds, and what the mixer multiplies it by on the way.
HEARD = [-60.0] * 5 + [-56.5] * 2 + [-49.5, -51.0, -53.5, -36.7, -40.1]
HEARD += [-49.7, -50.3, -50.6, -47.4, -47.4, -47.2, -47.2, -45.2, -48.6, -47.3]
MIXER = [0.071 * 0.75 * 0.9] * 5 + [0.099 * 0.9] * 2 + [0.68 * 0.9 * g for g in (0.103, 0.085, 0.067)]
MIXER += [0.22 * 0.9, 0.178 * 0.9] + [0.53 * 0.32 * 0.85] * 10


def loudness(out, seconds):
    """The loudest stretch of a pair in LUFS: the BS.1770 weighting, designed for 24 kHz."""
    total = [0.0] * len(out[0])
    for x in out:
        a1 = a2 = b1 = b2 = 0.0
        for i, v in enumerate(x):
            y = 1.4879 * v + a1
            a1 = 1.390235 * y - 2.246205 * v + a2
            a2 = 0.904909 * v - 0.536838 * y
            z = y + b1
            b1 = 1.980144 * z - 2 * y + b2
            b2 = y - 0.980243 * z
            total[i] += z * z
    n = int(seconds * RATE)
    run = best = sum(total[:n])
    for i in range(n, len(total)):
        run += total[i] - total[i - n]
        best = max(best, run)
    return 10 * log10(best / n) - 0.691


def finish(out, slot):
    """Remove any rumble, close both ends in silence and set the level."""
    n = LENGTHS[slot]
    if not 7 <= slot < 10:
        fade = RATE * (0.09 if slot < 7 else 0.6 if slot < 12 else 0.16)
        for x in out:
            low = 0.0
            for i, v in enumerate(x):  # one-pole high-pass at 45 Hz
                low += 0.0117 * (v - low)
                x[i] = (v - low) * smooth(i / 96) * smooth((n - 1 - i) / fade)
    want = HEARD[slot] - 20 * log10(MIXER[slot])
    peak = max(abs(v) for x in out for v in x)
    gain = min(0.5 / peak, 10 ** ((want - loudness(out, 0.1 if slot < 7 else 0.4)) / 20))
    return [[v * gain for v in x] for x in out]


def render(slot, letter, bed, release):
    rng = random.Random(SEED * 1009 + slot * 31)
    n = LENGTHS[slot]
    out = [[0.0] * n, [0.0] * n]
    if slot < 5:
        out = globals()["letter_" + letter](rng, slot, out)
    elif slot < 7:
        out = erase(rng, slot - 5, out)
    elif slot < 10:
        globals()["bed_" + bed](rng, slot - 7, out)
        lead = 12000  # half a second of the loop's own end, so its echoes already fill the start
        out = [x[-lead:] + x for x in out]
        out = settle([x[lead:] for x in room(gap(out, 720, 860) if slot < 9 else out, 1, 0.4)], 4800, 0.4)
    elif slot < 12:
        out = globals()["release_" + release](rng, slot == 11, out)
    else:
        out = cue(rng, slot - 12, out)
    return finish(out, slot)


def pack(slots):
    frames = array("h", (round(v * 32767) for out in slots for both in zip(*out) for v in both))
    if byteorder != "little":
        frames.byteswap()
    data = BytesIO()
    with wave.open(data, "wb") as f:
        f.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
        f.writeframes(frames.tobytes())
    return data.getvalue()


def bank(**choice):
    return pack(render(slot, **{**CHOICE, **choice}) for slot in range(22))

#!/usr/bin/env python3
# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Local proof only. No desktop capture or input. Decode Wisp's own indexed art."""

import struct
import sys
from array import array
from io import BytesIO
from itertools import pairwise
from pathlib import Path

f = BytesIO(Path("lumen.wfx").read_bytes())


def ints(n):
    return struct.unpack("<" + "i" * n, f.read(4 * n))


magic, count = ints(2)
assert magic == 0x32584657 and count == 13
film = []
for k in range(count):
    w, h, n, p = ints(4)
    colors = f.read(4 * p)
    pal = [tuple(colors[j : j + 4]) for j in range(0, len(colors), 4)]
    frames = []
    for t in range(n):
        x, y, dx, dy, size = ints(5)
        frames.append((x, y, dx, dy, f.tell(), size))
        f.seek(size, 1)
    film.append((w, h, pal, frames))
assert not f.read(1)


def decode(k, t):
    w, h, pal, frames = film[k]
    x, y, dx, dy, addr, size = frames[round(t * (len(frames) - 1))]
    f.seek(addr)
    data = array("H", f.read(size))
    i = 0
    for j in range(dy):
        offset, n = data[i : i + 2]
        assert offset + n <= dx and i + 2 + n <= len(data)
        i += 2
        for v, idx in enumerate(data[i : i + n]):
            if idx:
                yield x + offset + v - w // 2, y + j - h // 2, pal[idx]
        i += n
    assert i * 2 == size


def display(file, cols, rows, cw, ch, samples):
    w = cols * cw
    h = rows * ch
    data = bytearray()
    for j in range(h):
        data += (
            bytes([245, 244, 240] if j // ch == rows - 1 and rows > 1 else [13, 10, 28])
            * w
        )
    for i, (k, t) in enumerate(samples):
        offx = (i % cols) * cw + cw // 2
        offy = (i // cols) * ch + ch // 2
        for x, y, (b, g, r, a) in decode(k, t):
            if -cw // 2 <= x < cw // 2 and -ch // 2 <= y < ch // 2:
                loc = 3 * (offx + x + w * (offy + y))
                for c, z in enumerate((r, g, b)):
                    data[loc + c] = z + (data[loc + c] * (255 - a) + 127) // 255
    Path(file + ".ppm").write_bytes(f"P6\n{w} {h}\n255\n".encode() + data)


def verify():
    # Decode the shipped pixels. Each channel should propagate vertically
    # in the selected direction. A clear gap keeps the actual target readable.
    film_index = 4
    frames = len(film[film_index][3])
    for direction in (-1, 1):
        positions = {side: [] for side in (-1, 1)}
        for step in range(frames):
            counts = {-1: [0, 0], 1: [0, 0]}
            live = 0
            for x, y, (_, _, _, alpha) in decode(film_index, step / (frames - 1)):
                if abs(x + 0.5) < 4:
                    assert alpha < 48, ("glare over the pointer", step, x, y, alpha)
                if alpha < 95:
                    continue
                assert abs(x + 0.5) < 42
                mass, moment = counts[-1 if x < 0 else 1]
                weight = alpha * alpha
                counts[-1 if x < 0 else 1] = (
                    mass + weight,
                    moment + weight * direction * y,
                )
                live += 1
            if step in (0, frames - 1):
                assert live == 0
            if 6 <= step <= 30:
                assert live >= 10, ("gap in bolt", step, live)
            for side, (mass, moment) in counts.items():
                if mass > 0 and (6 if side < 0 else 12) <= step <= (
                    27 if side < 0 else 33
                ):
                    positions[side].append(moment / mass)
        for side, lane in positions.items():
            travel = direction * (lane[-1] - lane[0])
            assert len(lane) >= 21 and travel >= 75
            assert min(direction * (b - a) for a, b in pairwise(lane)) > -3
            print(
                f"Scroll {direction:+} channel {side:+} travels {travel:.1f} px in {len(lane)} frames"
            )


if __name__ == "__main__":
    if "render" in sys.argv:
        display(
            "wisps",
            6,
            4,
            120,
            120,
            [(k, t) for t in [0.2, 0.4, 0.67, 0.47] for k in range(7, 13)],
        )
        display("vertical", 4, 1, 126, 244, [(4, t) for t in [0.21, 0.4, 0.52, 0.67]])
    if "verify" in sys.argv:
        verify()

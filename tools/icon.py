# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Render the tray star from the same four-point motif as the Spellbook. No bitmap dependencies."""

import struct
import zlib
from math import atan2, cos, exp, hypot, pi
from pathlib import Path


def star(x, y, weight, reach):
    # Pinch the sides of a diamond into four fine prongs.
    return abs(x) + abs(y) + weight * abs(x * y) <= reach


def sample(x, y, size):
    radius = hypot(x, y)
    if radius > 0.98:
        return 0, 0, 0, 0
    fine = size >= 32
    glow = exp(-6 * radius * radius)
    u, v = (x + y) * 0.7071, (y - x) * 0.7071
    shade = 0.5 + 0.5 * cos(2 * atan2(y, x) + 1.3)
    ink = (19 + glow * 96, 14 + glow * 51, 46 + glow * 154)
    if radius > 0.88:
        ink = (34 + 22 * shade, 28 + 11 * shade, 62 + 27 * shade)
    if 0.80 - (0.05 if not fine else 0) < radius < 0.86 and abs(x * y) > 0.080:
        ink = (128 + 120 * shade, 109 + 94 * shade, 234 - 87 * shade)
    if fine and 0.61 < radius < 0.63:
        ink = (102, 83, 144)
    if star(u, v, 14 if fine else 8, 0.68):
        ink = (174, 147, 255)
    if fine and radius > 0.66:
        phase = atan2(y, x) * 4 / pi
        if (
            hypot(phase - round(phase), (radius - 0.83) * 1.1) < 0.055
            and round(phase) % 2
        ):
            ink = (255, 238, 177)
    if star(x * 1.12, y, 6 if fine else 4, 0.97):
        ink = (255, 202 - 52 * y, 119 - 63 * y)
        if star(x * 1.12, y, 12, 0.69):
            ink = (249, 251, 255) if not fine or y <= abs(x) else (210, 199, 253)
        if fine and star(x, y, 8, 0.34):
            ink = (255, 255, 250)
    return *ink, 255


def block(tag, value):
    return (
        struct.pack(">I", len(value))
        + tag
        + value
        + struct.pack(">I", zlib.crc32(tag + value))
    )


def png(size):
    steps = 6 if size < 48 else 3 if size < 128 else 2
    offsets = [(i + 0.5) / steps for i in range(steps)]
    pixels = bytearray()
    for y in range(size):
        pixels.append(0)
        for x in range(size):
            rgba = [
                sample(2 * (x + dx) / size - 1, 2 * (y + dy) / size - 1, size)
                for dx in offsets
                for dy in offsets
            ]
            on = [p for p in rgba if p[3]]
            if not on:
                pixels.extend(b"\0" * 4)
                continue
            pixels.extend(
                min(255, round(sum(p[c] for p in on) / len(on))) for c in range(3)
            )
            pixels.append(round(255 * len(on) / len(rgba)))
    header = struct.pack(">2I5B", size, size, 8, 6, 0, 0, 0)
    return (
        b"\x89PNG\r\n\x1a\n"
        + block(b"IHDR", header)
        + block(b"IDAT", zlib.compress(pixels, 9))
        + block(b"IEND", b"")
    )


def render(target: Path):
    sizes = (16, 20, 24, 32, 40, 48, 64, 128, 256)
    directory = bytearray(struct.pack("<HHH", 0, 1, len(sizes)))
    data = bytearray()
    for size in sizes:
        picture = png(size)
        offset = 6 + 16 * len(sizes) + len(data)
        directory.extend(
            struct.pack(
                "<4B2H2I", size % 256, size % 256, 0, 0, 1, 32, len(picture), offset
            )
        )
        data.extend(picture)
    target.write_bytes(directory + data)


if __name__ == "__main__":
    render(Path("Wisp.ico"))

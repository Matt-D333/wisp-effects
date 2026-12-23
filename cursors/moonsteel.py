#!/usr/bin/env python3
# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Moonsteel. Rebuild the Windows cursors from original vector artwork.
Python 3.10+, librsvg 2 and GdkPixbuf. No fonts, web requests or runtime DLLs.
Run the generator in an empty build folder, never over a live cursor.
"""

from __future__ import annotations

import argparse
import ctypes as C
import struct
import zlib
from math import cos, sin, tau
from pathlib import Path

SIZES = (64, 56, 48, 40, 32)
ROLES = (
    "Arrow",
    "Help",
    "AppStarting",
    "Wait",
    "Crosshair",
    "IBeam",
    "NWPen",
    "No",
    "SizeNS",
    "SizeWE",
    "SizeNWSE",
    "SizeNESW",
    "SizeAll",
    "UpArrow",
    "Hand",
    "Pin",
    "Person",
)
CYCLES = {"Arrow": 108, "Hand": 84, "Wait": 54, "AppStarting": 60}
TIPS = {
    "Arrow": (0, 0),
    "Help": (0, 0),
    "AppStarting": (0, 0),
    "Hand": (21, 3),
    "UpArrow": (32, 2),
    "NWPen": (3, 61),
    "Pin": (32, 60),
    "Person": (32, 24),
}


def bind(lib, name, result, *args):
    fn = getattr(lib, name)
    fn.argtypes, fn.restype = args, result
    return fn


svg = C.CDLL("librsvg-2.so.2")
pixels = C.CDLL("libgdk_pixbuf-2.0.so.0")
ptr, number = C.c_void_p, C.c_int
open_vector = bind(svg, "rsvg_handle_new_from_data", ptr, C.c_char_p, C.c_size_t, ptr)
pixbuf = bind(svg, "rsvg_handle_get_pixbuf", ptr, ptr)
downsample = bind(pixels, "gdk_pixbuf_scale_simple", ptr, ptr, number, number, number)
data_at = bind(pixels, "gdk_pixbuf_get_pixels", ptr, ptr)
stride = bind(pixels, "gdk_pixbuf_get_rowstride", number, ptr)
channels = bind(pixels, "gdk_pixbuf_get_n_channels", number, ptr)
drop = bind(svg, "g_object_unref", None, ptr)


def render(source, sizes=SIZES):
    raw = source.encode()
    handle = open_vector(raw, len(raw), None)
    if not handle:
        raise ValueError("Malformed vector")
    image = pixbuf(handle)
    drop(handle)
    if not image:
        raise RuntimeError("Cannot rasterise artwork")
    try:
        for n in sizes:
            scale = downsample(image, n, n, 3)
            if not scale:
                raise MemoryError("Cursor downsample")
            try:
                assert channels(scale) == 4 and stride(scale) == n * 4
                yield n, C.string_at(data_at(scale), n * n * 4)
            finally:
                drop(scale)
    finally:
        drop(image)


def pack(pattern, *args):
    return struct.pack("<" + pattern, *args)


def hotspot(role, n):
    x, y = TIPS.get(role, (32, 32))
    return int(x * n / 64), int(y * n / 64)


def dib(n, rgba):
    # Win32 alpha cursors use straight BGRA and a bottom-up, DWORD-aligned
    # monochrome AND plane. Transparent pixels pass through on old compositors.
    stride = ((n + 31) // 32) * 4
    mask = bytearray(stride * n)
    colour = bytearray()
    for j in range(n):
        y = n - 1 - j
        row = bytearray(rgba[y * 4 * n : (y + 1) * 4 * n])
        row[::4], row[2::4] = row[2::4], row[::4]
        for x, a in enumerate(row[3::4]):
            if a == 0:
                mask[j * stride + x // 8] |= 128 >> (x % 8)
                row[4 * x : 4 * x + 3] = b"\0\0\0"
        colour.extend(row)
    return (
        pack("IiiHHIIiiII", 40, n, 2 * n, 1, 32, 0, len(colour) + len(mask), 0, 0, 0, 0)
        + colour
        + mask
    )


def cursor(role, images):
    header = bytearray(pack("HHH", 0, 2, len(SIZES)))
    body = bytearray()
    for n in SIZES:
        bits = dib(n, images[n])
        hot = hotspot(role, n)
        header.extend(
            pack(
                "BBBBHHII", n, n, 0, 0, *hot, len(bits), 6 + 16 * len(SIZES) + len(body)
            )
        )
        body.extend(bits)
    return header + body


def block(tag, data):
    return tag + pack("I", len(data)) + data + b"\0" * (len(data) % 2)


def ani(frames):
    n = len(frames)
    hdr = pack("9I", 36, n, n, 0, 0, 32, 1, 2, 1)
    return block(
        b"RIFF",
        b"ACON"
        + block(b"anih", hdr)
        + block(b"LIST", b"fram" + b"".join(block(b"icon", frame) for frame in frames)),
    )


def png(w, h, data):
    def chunk(tag, content):
        return (
            struct.pack(">I", len(content))
            + tag
            + content
            + struct.pack(">I", zlib.crc32(tag + content))
        )

    assert len(data) == w * h * 4
    scan = b"".join(b"\0" + data[y * w * 4 : (y + 1) * w * 4] for y in range(h))
    return (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">2I5B", w, h, 8, 6, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(scan, 9))
        + chunk(b"IEND", b"")
    )


INK = "#130d26"
EDGE = "#241735"
WHITE = "#fffdef"
GILT = "#ffdc91"
PALE = "#e6e8ff"
AQUA = "#93eaff"
IRIS = "#ad7cff"
PURPLE = "#602bc1"
GOLD = "url(#gold)"
STEEL = "url(#steel)"
TWILIGHT = "url(#night)"
STONE = "url(#gem)"


def gradient(name, colors, vertical=False):
    axis = 'x2="0" y2="100%"' if vertical else 'x1="0" x2="100%" y1="25%" y2="75%"'
    steps = "".join(
        f'<stop offset="{i / (len(colors) - 1):.3f}" stop-color="{c}"/>'
        for i, c in enumerate(colors)
    )
    return f'<linearGradient id="{name}" {axis}>{steps}</linearGradient>'


def flare(name, rgb):
    return (
        f'<radialGradient id="{name}"><stop stop-color="#fffdea"/>'
        f'<stop offset=".15" stop-color="{rgb}"/><stop offset=".4" stop-color="{rgb}" stop-opacity=".43"/>'
        f'<stop offset="1" stop-color="{rgb}" stop-opacity="0"/></radialGradient>'
    )


DEFS = "".join(
    [
        gradient("gold", ["#a46637", "#fff1b4", "#f0b164", "#fff5c7", "#aa6042"]),
        gradient("steel", ["#94b8ea", "#ffffff", "#ccd8f6", "#8d93d8", "#eae7ff"]),
        gradient("night", ["#382565", "#6746af", "#b89eff", "#5934a3", "#261a49"]),
        gradient("gem", ["#f4faff", "#95eaff", "#ab87ff", "#6928de", "#260f63"], True),
        gradient("ray", ["#aa96fa", "#785adc", "#bc82ff", "#cffaff"], True),
        gradient("slate", ["#7e8ec5", "#565382", "#353055", "#17102d"], True),
        gradient("garnet", ["#f9da9a", "#fc9c76", "#c55472", "#a83777"]),
        flare("violet", "#9544ff"),
        flare("frost", "#92dfff"),
        flare("fire", "#ffba57"),
    ]
)


def path(d, fill="none", stroke="none", width=1, a=1):
    return (
        f'<path d="{d}" fill="{fill}" stroke="{stroke}" stroke-width="{width:.3f}" '
        f'opacity="{a:.3f}"/>'
    )


def line(d, colour, width=1, a=1):
    return path(d, "none", colour, width, a)


def circle(x, y, r, colour, a=1, stroke="none", width=0):
    return (
        f'<circle cx="{x:.3f}" cy="{y:.3f}" r="{r:.3f}" fill="{colour}" '
        f'opacity="{a:.3f}" stroke="{stroke}" stroke-width="{width:.3f}"/>'
    )


def halo(x, y, r, a=1, tint="violet"):
    return circle(x, y, r, f"url(#{tint})", a)


def group(effect, tr):
    return f'<g transform="{tr}">{effect}</g>'


def place(effect, x, y, s=1, angle=0):
    return group(
        effect, f"translate({x:.3f} {y:.3f}) rotate({angle:.3f}) scale({s:.4f})"
    )


def glitter(x, y, r, a=1, tint="violet", angle=0):
    if a < 0.011 or r < 0.08:
        return ""
    body = (
        halo(0, 0, 9, 0.61 * a, tint)
        + path(
            "M0-6 Q.5-.82 4.9-.2 Q.53.35 .1 6 Q-.42.6-5.1.1 Q-.5-.52 0-6Z",
            WHITE,
            "none",
            1,
            a,
        )
        + circle(0, 0, 1.13, WHITE, a)
    )
    return place(body, x, y, r / 5, angle)


def jewel(x, y, r):
    shape = (
        path("M0-7 5.4-.4 0 7 -5.4-.4Z", GOLD, INK, 1.4)
        + path("M0-5.1 3.9-.4 0 5.2 -3.9-.4Z", STONE)
        + path("M0-5.1 -1 .4 -3.9-.4Z", WHITE)
        + path("M0-5.1 3.9-.4 -1 .4Z", AQUA)
        + path("M-1 .4 3.9-.4 0 5.2Z", PURPLE)
        + circle(-0.55, -0.45, 1, WHITE)
    )
    return place(shape, x, y, r / 7)


def wand(t):
    """A fixed ivory point and a crystal suspended in a pair of gilt leaves."""
    theta = t * tau
    pulse = 0.5 + 0.5 * cos(theta)
    # Work down the axis of the wand. The ink edge and both faces of the
    # taper are stationary, including the first few pixels at every DPI.
    stem = "M0-1.4Q1.5 8 2.35 29L1.77 35H-1.77L-2.35 29Q-1.6 10 0-1.4Z"
    a = path(stem, INK, INK, 3.05) + path(stem, STEEL)
    a += path("M0 1.4Q.9 12 1.81 29L-.06 30Z", WHITE)
    a += path("M0 5L-.04 29H-1.8Z", "#897dc9")
    a += path("M0 12L.7 31H-.7Z", PURPLE)
    a += line("M0 2L1.5 25", WHITE, 0.79)
    for h in (24, 29, 33):
        band = f"M-2.45 {h}.7 Q.3 {h + 1}.8 2.45 {h - 1}.7"
        a += line(band, INK, 2.46) + line(band, GOLD, 1.46)
    a += path("M-1.9 30L1.8 29.2L1.6 36H-1.6Z", TWILIGHT, INK, 1.06)
    a += line("M-1.75 34L1.7 32.6", GILT, 0.93)
    # A small open cup. The two gold curves sit behind the stone, and the
    # lower tip reads as a compass point at a distance.
    cup = (
        "M0 30Q1.3 34 5.5 35.8Q3.2 36.2 2.45 35.8"
        "C9.55 41.6 5 46.5 0 51.6C-5 46.5-9.55 41.6-2.45 35.8"
        "Q-3.7 36.2-5.5 35.8Q-1.75 34.3 0 30Z"
    )
    a += path(cup, INK, INK, 2.7) + path(cup, TWILIGHT, GOLD, 1.51)
    a += path("M-4.9 37Q-1 40 0 48Q1 41 4.9 37L0 49Z", GOLD)
    a += path("M0 30L2.7 34L0 33.1 -2.7 34Z", WHITE)
    a += halo(0, 41.9, 12 + 1.6 * pulse, 0.61 + pulse * 0.3)
    a += jewel(0, 41.6, 5.7)
    a += glitter(-0.6, 40.5, 1.35 + 2.4 * pulse, 0.92, "frost", 9)
    a += circle(0, 49.8, 0.95, WHITE)

    # One silk winding up the shaft, with a bead of light that dies before
    # the point. Move on a closed cycle so there is no reset frame.
    def curl(z):
        return 4.65 * sin(z * 6.75 - 0.5) * sin(z * 2.69 + 0.12), 36.3 - 25.2 * z

    for j in range(22):
        u = j / 22
        x0, y0 = curl(u)
        x1, y1 = curl((j + 1) / 22)
        if 0.31 < u < 0.55:
            continue
        s = f"M{x0:.2f} {y0:.2f}L{x1:.2f} {y1:.2f}"
        k = (0.28 + 0.72 * sin(3.14 * u)) * (0.7 + 0.3 * cos(theta - tau * u))
        a += line(s, PURPLE, 2.6, 0.72 * k)
        a += line(s, IRIS if j < 13 else AQUA, 1.12, k)
    for u in (t, (t + 0.5) % 1):
        x, y = curl(u)
        k = sin(0.5 * tau * u) ** 2
        a += glitter(x, y, 1.1 + 1.6 * k, k, "frost", -9)
    a += glitter(8.2, 34 + 1.1 * cos(theta), 2.05, pulse**2, "fire")
    a += glitter(-7.1, 29 - 2.1 * sin(theta), 1.75, (1 - pulse) ** 2)
    return group(a, "rotate(-33)")


def orbit(t):
    a = ""
    for k in range(3):
        trail = ""
        colour = [GILT, IRIS, AQUA][k]
        for i, (x, w) in enumerate([(0, 4.45), (1, 2.25)]):
            trail += line(
                "M-4.3-16.95 A17.55 17.55 0 0 1 16.3-6.5", INK if not i else colour, w
            )
        trail += path("M-4.9-16.8Q-17-14.3-17.9-2.2 Q-14-14-3-15.2Z", colour)
        trail += circle(15.95, -6.8, 3.4, colour, 1, INK, 1.35)
        trail += glitter(15.8, -6.55, 4, 0.91, "fire" if not k else "violet")
        a += group(trail, f"rotate({t * 360 + 120 * k:.3f})")
    a += (
        halo(0, 0, 18, 0.85)
        + jewel(0, 0, 9.6)
        + glitter(-0.25, -0.7, 3 + 0.81 * sin(t * tau), 0.92, "frost")
    )
    return a


def gauntlet(t):
    z = sin(t * tau)
    contour = (
        "M17.5 4Q20.7-.8 24.4 4L25.65 24.3Q29.8 20 33.7 24.25"
        "Q38.4 21.3 42 25.7Q46.2 24.3 48.4 28L49.4 35.1"
        "Q49.8 41 43 47.3L44 52.3 25 54 23.2 47Q20.1 45.2 16.7 39.55"
        "L10.2 32.8 Q9.6 28.2 14.2 28.8L18.7 32.2Z"
    )
    a = path(contour, INK, INK, 3.1) + path(contour, "url(#slate)", PALE, 1.24)
    a += path("M17.8 5Q20.4 .9 24 4.6 L24.45 14 18.31 14Z", STEEL)
    a += line("M19.45 4.2 19.8 29.8", WHITE, 1.8)
    a += line("M23.8 8 24.7 29.6", IRIS, 1.53)
    a += path("M17.7 12.6 24.8 12.2 24.9 15.6 17.8 16Z", GOLD, INK, 1.35)
    a += path("M18 21.5 25.1 20.8 25.2 23 18.05 23.7Z", STEEL, INK, 1.02)
    a += path("M11 31 Q13.75 29 16.05 32 L24 39 21 42.5Z", STEEL, INK, 1.8)
    for i in range(3):
        finger = path("M0 2Q2-1.9 7 .93 L7.6 9.35 4 12 .65 10Z", STEEL, INK, 1.45)
        finger += path("M4 .4 6.45 1.56 6.8 8.87 4.3 10.7Z", "#8472b5")
        finger += line("M.5 6.6 7.4 6.1", GILT, 1.7)
        a += place(finger, 25.45 + i * 7.94, 23.1 + i * 1.3, 1 - i * 0.056)
    a += path("M22.6 35.8Q31 40.3 46.7 36.7L43 44 34 49 26 44Z", TWILIGHT, INK, 1.43)
    a += path("M24.3 45 43.7 44.5 46 53 23.8 54Z", GOLD, INK, 2.42)
    a += path("M25.6 47 42.4 46.4 43 51.2 25 51.8Z", TWILIGHT)
    a += line("M24.5 39.8 33.8 44.7 44.4 40.3", GILT, 1.4)
    a += jewel(34, 44, 7.35) + halo(34, 44, 10, 0.43 + 0.27 * z)
    a += glitter(33.45, 43.1, 3.9 + 1.4 * z, 0.93, "frost")
    a += line(f"M29 19 Q37 {19 - z * 4:.1f} 37.6 9", IRIS, 0.86, 0.7)
    a += glitter(37.5 + 0.7 * z, 10.2 + 1.7 * z, 3.12 + z, 0.8)
    return a


def axis(role):
    # Alternating gold shoulders and silver points stay legible on either
    # background. The four directional silhouettes share one design.
    angle = {"SizeNS": 0, "SizeWE": 90, "SizeNWSE": -45, "SizeNESW": 45, "SizeAll": 0}[
        role
    ]
    tip = "M0-26.45 L7-14 1.9-16 1.8-6.72 0-4 -1.85-6.72 -2-16 -7-14Z"
    spear = path(tip, INK, INK, 3.32) + path(tip, STEEL)
    spear += path("M0-26.45 7-14 0-18Z", TWILIGHT)
    spear += path("M-6.1-14.5 0-26.45 0-18Z", WHITE)
    spear += line("M-4.35-11.8 0-10 4.35-11.8", INK, 3.95) + line(
        "M-4.35-11.8 0-10 4.35-11.8", GILT, 1.65
    )
    points = 4 if role == "SizeAll" else 2
    a = "".join(
        group(spear, f"rotate({angle + 360 * k / points:.3f})") for k in range(points)
    )
    a += jewel(0, 0, 6.05) + halo(0, 0, 6, 0.43)
    return place(a, 32, 32, 1.04 if role in ("SizeNESW", "SizeNWSE") else 1)


def tools(role, t):
    if role == "Arrow":
        return wand(t)
    if role == "Hand":
        return gauntlet(t)
    if role == "Wait":
        return place(orbit(t), 32, 32, 1.0)
    if role == "AppStarting":
        return group(wand(t), "scale(.89)") + place(orbit(t), 44.8, 15.7, 0.59)
    if role == "Help":
        a = circle(0, 0, 12, INK, 1, INK, 2.7) + circle(
            0, 0, 11, "url(#slate)", 1, GILT, 1.75
        )
        a += line("M-4.3-3.7C-4.2-10 6-8.8 4.4-2.95 Q4-.71 .5 .94L.1 2.15", WHITE, 2.6)
        a += circle(0, 6.1, 1.59, AQUA)
        return group(wand(0.12), "scale(.9)") + place(a, 44.4, 15.5, 1.04)
    if role.startswith("Size"):
        return axis(role)
    if role == "IBeam":
        bars = "M23.3 9 Q30.8 8.8 32 13 Q33.5 8.9 40.7 9 M23.3 55Q30.8 55.2 32 51Q33.5 55.1 40.7 55"
        a = line("M32 12V52", INK, 5.25) + line(bars, INK, 4.87)
        a += line("M32 12V52", WHITE, 2.05) + line(bars, GILT, 1.95)
        a += jewel(32, 10.6, 3.7) + jewel(32, 53.4, 3.7)
        a += glitter(40.7, 9, 2.1, 0.87) + glitter(23.25, 55, 1.95, 0.8)
        return a
    if role == "Crosshair":
        a = ""
        for i in range(4):
            d = "M0-25V-6"
            p = "M5-16A16.76 16.76 0 0 1 16-5"
            b = line(p, INK, 3.9) + line(p, "#c5cfff", 1.68)
            b += line(d, INK, 4.3) + line(d, WHITE, 1.85)
            b += path("M0-26 -2.62-21 0-18.86 2.62-21Z", GOLD, INK, 1.05)
            a += group(b, f"rotate({90 * i})")
        return place(a + circle(0, 0, 1.8, AQUA, 1, INK, 1.7), 32, 32)
    if role == "NWPen":
        a = path(
            "M13.1 44 Q15.9 19 51.7 8.3 Q52.8 21.5 37.9 30 L44.8 28 Q32 42 16.9 45Z",
            TWILIGHT,
            INK,
            3.44,
        )
        a += path("M16 41 Q18 23 49.7 10 Q54 14 35 29 L43 28Q34 36 24 37Z", STEEL)
        a += path("M17 42 Q30 23 51 9 L33 29 41.2 28 28 35 34 35Z", TWILIGHT)
        a += line("M15 45 Q24 26 49 11 M27 29 29 20 M37 20 38 15", WHITE, 1.2)
        a += path("M2.25 61.4 8.34 45 15 42 20 47 16.35 52.9Z", GOLD, INK, 2.61)
        a += line("M11.5 50.6 3.1 60.6", INK, 1.34) + jewel(15.7, 44.9, 5.4)
        return a + glitter(20, 18, 3.37, 0.92) + glitter(39, 38, 2.18, 0.95, "fire")
    if role == "No":
        ring = "M12 32 A20 20 0 1 0 52 32 A20 20 0 1 0 12 32 M18.1 17.5 46.1 46.5"
        a = line(ring, INK, 8.2) + line(ring, "url(#garnet)", 4.4)
        a += line("M13.4 24 A20 20 0 0 1 44 15.6 M22 20 46.7 44.75", WHITE, 1.17)
        a += jewel(32, 52, 5.12) + glitter(33, 12, 3.5, 1, "fire")
        return a
    if role == "UpArrow":
        a = path(
            "M32 1.83 44.1 24.7 35.4 21 35 48.9 32 54.25 29 49 28.4 21 19.9 24.7Z",
            STEEL,
            INK,
            3.3,
        )
        a += path("M32 5 41.2 21.6 32 17.6Z", TWILIGHT)
        a += path("M22 21.9 32 5 32 17.6Z", WHITE)
        a += line("M32.3 20V49", PURPLE, 1.4)
        a += line("M23.4 34Q31 31 40.6 34", INK, 4.85) + line(
            "M23.4 34Q31 31 40.6 34", GILT, 2.37
        )
        return a + jewel(32, 33, 5.52) + glitter(32, 33, 2.3, 0.73)
    if role == "Pin":
        d = "M32 60.1 Q14 39 14 25.1 A18.1 18.1 0 1 1 50 25.1 Q50 39 32 60.1Z"
        a = path(d, INK, INK, 4.15) + path(d, "url(#slate)", GILT, 1.52)
        a += path("M32 59 26 40 32 44 40 40Z", TWILIGHT)
        a += circle(32, 25.6, 12.92, INK, 1, PALE, 1.4)
        return (
            a
            + jewel(32, 25.6, 8.5)
            + halo(32, 25.6, 12, 0.5)
            + glitter(31, 24, 4, 0.85, "frost")
        )
    if role == "Person":
        head = "M32 6Q50 17 42 30Q54 38 53 48L32 55 11 48Q11 38 22 30Q14 17 32 6Z"
        a = path(head, "url(#slate)", INK, 3.2) + path(head, "none", PALE, 1.25)
        a += path("M32 12Q50 25 32 36Q14 24.9 32 12Z", INK, GOLD, 1.75)
        a += line("M26.4 23.2 29.9 24.3 M37.45 23.2 34 24.3", AQUA, 1.49)
        a += path("M15 46 20 35 32 44 44 35 49 46 32 50Z", TWILIGHT)
        a += line("M15 41 25.8 43 32 47 38.2 43 49 41", GILT, 1.72)
        return a + jewel(32, 45, 6.13) + glitter(32, 23.8, 2, 0.71)
    raise ValueError(role)


def art(role, t):
    design = tools(role, t)
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" width="384" height="384" '
        f'viewBox="0 0 64 64" stroke-linejoin="round" stroke-linecap="round">'
        f"<defs>{DEFS}</defs>{design}</svg>"
    )


def make(dest, roles, artist=art, prefix=""):
    dest.mkdir(parents=True, exist_ok=True)
    for role in roles:
        frames = []
        count = CYCLES.get(role, 1)
        for index in range(count):
            images = dict(render(artist(role, index / count)))
            frames.append(cursor(role, images))
        path = dest / (prefix + role + (".ani" if count > 1 else ".cur"))
        path.write_bytes(ani(frames) if count > 1 else frames[0])
        print(role, count, "frames", path.stat().st_size, "bytes")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dest", type=Path)
    parser.add_argument("roles", nargs="*")
    opts = parser.parse_args()
    if opts.dest.exists() and any(opts.dest.iterdir()):
        parser.error(
            "Choose a clean output directory to keep the original files intact."
        )
    if any(r not in ROLES for r in opts.roles):
        parser.error("Choose valid cursor roles.")
    make(opts.dest, opts.roles or ROLES)

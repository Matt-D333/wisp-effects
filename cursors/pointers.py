#!/usr/bin/env python3
# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Build two complete sets and five optional Normal Select designs."""

import argparse
from pathlib import Path

import moonsteel
import wildfire
from moonsteel import circle, gradient, group, line, path


def document(n, art):
    # Draw a master for each size. Align lines with the destination grid
    # before sampling the vector at ten times the final pixel density.
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{n*10}" height="{n*10}" '
        f'viewBox="0 0 {n} {n}" stroke-linejoin="round" stroke-linecap="round">'
        + art + "</svg>"
    )


def nib(n, parts, degrees, x=1, y=1):
    # The drawing runs down the local Y axis from the tip at the origin.
    return group("".join(parts), f"scale({n/64}) rotate({-degrees}) scale({x} {y})")


def star(x, y, radius, hue):
    flare = circle(0, 0, 7, f"url(#{hue})", .77)
    glint = path(
        "M0 -4 Q.25 -.25 3.4 0 Q.25 .25 0 4 Q-.25 .25 -3.4 0 Q-.25 -.25 0 -4Z",
        "#fffff3",
    )
    return group(flare + glint, f"translate({x} {y}) rotate(24) scale({radius/4})")


def sword(n):
    """Ember veins in dark steel, with a winged bronze guard."""
    black, pale = "#180f19", "#fff6ba"
    defs = (
        gradient("steel", ["#7d93a4", "#100e1b", "#100711", "#1d1932", "#39192b"], True)
        + gradient("bevel", ["#ecfafe", "#cbd4e2", "#9ca4ba", "#dfdbed"], True)
        + gradient("melt", ["#f76112", "#ff3911", "#ffb417", "#ff6415", "#f03705"], True)
        + gradient("gilt", ["#f09566", "#ffe3a6", "#ff8f36", "#be410f", "#793226"], True)
        + gradient("wire", ["#b56236", "#ffdda6", "#fff9cb", "#ee7c35", "#68202c"])
        + moonsteel.flare("ember", "#ff5b14")
    )
    blade = "M0 -.5 L2.42 10 2.75 30.8 1.85 34 H-1.85 L-2.75 30.8 -2.42 10Z"
    guard = (
        "M-11.88 28.65 L-5.9 33 -3.9 32 -2.7 30.5 0 31.5 2.7 30.5 "
        "3.9 32 5.9 33 11.88 28.65 10 34.5 6.6 36.1 0 38.8 -6.6 36.1 -10 34.5Z"
    )
    grip = "M-1.85 35 H1.85 L1.55 46.7 2.9 49 .1 53 -2.9 49 -1.55 46.7Z"
    seam = 1.29 if n <= 40 else .91
    parts = [
        f"<defs>{defs}</defs>",
        path(blade, black, black, 2.72), path(blade, "url(#steel)"),
        path("M0 0 L2.42 10 2.6 29 1.52 30 .77 13Z", "#13101c"),
        path("M0 0 L-2.42 10 -2.75 30.8 -1.56 26.25 -1.47 9.7Z", "url(#bevel)"),
        line("M.09 .7 L-2.25 9.21 -2.5 24", "#e3f4ff", 1.12),
        line("M.12 .6 L2.32 9 2.8 25", "#ffcf86", .82),
        path("M-.3 3.89 L.2 11.8 1.96 15.33 .51 18.5 .67 21.4 2.05 23.33 "
             ".36 28.34 -1.12 30 -.88 25.98 .43 23.35 -1.67 17.95 -.48 15.77Z", "#141321"),
        line("M-.22 6.39 L.31 12.9 1.41 15.8 -.69 18.29 1.39 23.65 .18 28.61", "#ff2f02", seam * 1.44),
        line("M.17 8.62 L.43 13.64 1.39 15.68 M-.64 18.58 L.96 23.08 "
             "M.44 27.3 L.29 28.71", "#ffb934", seam * .75),
        line("M.27 15.12 L2.27 13.98 M-1.47 17.7 L-.69 18.3 M.64 21.37 L1.7 19.84 "
             "M.74 24 L-1.22 25.9", "#ff7610", .72),
        line("M-.14 11.86 L-1.03 11 M1.35 15.39 L2.77 17.15 M-.78 18.2 L-1.15 20.68", "#e74709", .52),
        path("M-3.35 26.5 L0 30 3.35 26.5 2.1 35 H-2.1Z", black),
        line("M-2.7 27.8 L0 31 2.7 27.8", "#f79442", 1.23),
        path("M-1.88 28 L0 29.1 2.66 27.7 0 30.22Z", "url(#melt)"),
        path("M-2.6 28.07 L-1.4 26.44 -1.2 29.44ZM2.6 28.07 L1.3 26.44 1.2 29.44Z", "#ad4223"),
        line("M-2.15 15.3 L-1.84 20.47 M-1.55 12.7 L-1.64 10.71", "#ffffff", .87),
        path(grip, "#292739", black, 2.91),
        line("M-1.15 37.6 L-1.15 46.65", "#f38147", 1.08),
        path("M0 45.8 L3.1 49.3 .08 53 -3.1 49.3Z", "url(#gilt)", black, 1.25),
        path("M0 47.35 L1.85 49.35 0 51.55 -1.5 49Z", pale),
        path(guard, black, black, 2.62), path(guard, "url(#gilt)"),
        path("M0 29.22 L4.15 33.6 1.65 38.2 0 40.15 -1.65 38.2 -4.15 33.6Z", black),
        path("M0 30.1 L3.15 34.2 0 38.64 -3.15 34.2Z", "#ff570c"),
        path("M0 30.9 L1.62 34.04 0 36.9 -1.76 34.04Z", "#fffacd"),
        star(-.3, 33.55, 3.37, "ember"),
    ]
    for flip in (1, -1):
        wing = path("M2.97 34 L5.66 34.7 11.66 29.09 9.42 34.1 1.24 37.34Z", "#52191b")
        wing += line("M2.6 36.7 L8.61 34.8 11.57 30.1", "#ffab41", .88)
        wing += path("M5.7 33.43 L11.72 28.8 8.4 33.3 3.1 33.68Z", "#ffdf8d")
        parts.append(group(wing, f"scale({flip} 1)"))
    for y in (40.1, 43.4, 46.7):
        parts.append(line(f"M-1.7 {y} l3.4 -1.28", "url(#wire)", 1.52))
    return nib(n, parts, 33)


def reticle(n):
    """Phosphor sight. Only the outer corners slip out of register."""
    # Work in final pixels. Half a pixel off turns one crisp line into two dim ones.
    ink, jade, mint, ice = "#041820", "#00e887", "#51ff89", "#28ebfe"
    near, shoulder, end, outer, cut, width = {
        32: (4, 6, 9, 7, 2, 1.00),
        40: (5, 8, 12, 8, 2, 1.06),
        48: (6, 10, 15, 10, 3, 1.22),
        56: (7, 11, 17, 12, 4, 1.62),
        64: (8, 13, 20, 14, 5, 1.94),
    }[n]
    k, c = n / 32, n // 2 + .5
    inner, split, tip = near - .5, shoulder + .5, end + .5
    # Thin waist at the break keeps the smallest split visible on white.
    tick = f"M0 -{inner} V-{split} M0 -{split+1} V-{tip}"
    axes = line(tick, ink, width + 1.84)
    axes += line(f"M0 -{split} V-{split+1}", ink, 1.6 if n == 32 else width + 1.8)
    axes += line(f"M0 -{inner} V-{split}", "#ddfff6", width)

    parts = [f'<g transform="translate({c} {c})" stroke-linecap="butt">']
    for quarter in range(4):
        even = quarter % 2 == 0
        p = outer + (1 if not even and n >= 48 else 0)
        arm = p - cut
        start = max(near, arm - 1) - .5
        offset = round(2 * k)
        corner = f"M{start} -{p} H{arm} L{p} -{arm} V-{start}"
        flash = f"M{arm+.7} -{p-.7} L{p} -{arm}"
        base = line(corner, ink, width + 1.72 * k**.35)
        top = axes + line(f"M0 -{split+1} V-{tip}", mint if even else ice, width)
        top += line(corner, mint if even else jade, width)
        top += line(flash, "#b8ffb5", .78 * width)
        if even or n >= 48:
            notch = (f"M{p+offset} -{arm+.5} v{round(2.5*k)}" if even else
                     f"M{arm-.5} -{p-offset} h{round(k)}")
            base += line(notch, ink, width + 1.72 * k**.35)
            top += line(notch, ice if even else "#b47aff", width)
        parts.append(group(base + top, f"rotate({quarter * 90})"))

    # A one-pixel live centre at 100%, framed on paper as well as on charcoal.
    r = .54 + .40 * (k - 1)
    for d, color in ((r + .94, ink), (r, "#53ff95")):
        parts.append(path(f"M{-d} {-d} h{2*d} v{2*d} h{-2*d}Z", color))
    parts.append("</g>")
    return "".join(parts)


def quill(n):
    """Notched cherry petal, pale-gold stem and a slit pen point."""
    ink = "#38192b"
    defs = (
        gradient("peach", ["#912b48", "#ff866e", "#ffc193", "#fff8da"], True)
        + gradient("petal", ["#a72561", "#ed5486", "#ff9abb", "#ffe3ec"], True)
        + gradient("silk", ["#ff7d8e", "#ffa8bb", "#fff1ed", "#ffcadf"], True)
        + gradient("leaf", ["#215047", "#65a072", "#b9ed93", "#fff4c0"])
        + gradient("gold", ["#ffa166", "#ffe79e", "#fff9e8", "#a14130", "#ffbc74"])
        + moonsteel.flare("heart", "#ffd672")
    )
    # A pen slit keeps the eye on the origin. Widen it slightly for 100%.
    point = ("M0 -.95 C.7 4.82 1.0 7.05 3.44 11 L1.53 14.3 1.53 23 "
             "H-1.53 L-1.53 14.3 -3.32 11 Q-1.23 6.46 0 -.95Z")
    parts = [
        f"<defs>{defs}</defs>",
        path(point, ink, ink, 3.11), path(point, "url(#gold)"),
        path("M0 -.25 L-.95 12 -3.32 11Q-1.1 7.3 0 -.25Z", "#fff5d2"),
        path("M0 .3 L3.12 11 1.16 12.34Z", "#ffcf84"),
        line("M0 3.62 V9.84", ink, 1.22 if n <= 40 else .94),
        line("M-.07 .63 Q-1.09 7.4 -2.76 10.46", "#fffbe7", 1.46 if n <= 40 else 1.07),
        circle(0, 9.78, 1.27, ink),
        path("M-2.36 11.85 L0 13.04 2.36 11.85 1.31 14.7H-1.3Z", "#6e2843"),
        line("M-1.55 15H1.55 M-1.5 17H1.5", "#fff5cf", 1.23),
    ]

    # Outer petal curls back into a fork. A warm shadow marks the tiny notch.
    petal = (
        "M-.64 22 C-.36 30 -10.7 35 -9.83 43.61 C-9.45 48.66 -3.8 54.16 1.5 53.75 "
        "Q4.45 53.48 4.2 48.28 Q8.19 50.61 9.65 45.58 C12.7 36.44 4.75 32.5 -.64 22Z"
    )
    parts += [
        path(petal, "#391629", "#391629", 2.93), path(petal, "url(#petal)"),
        path("M-.5 24 C-1.9 34.1 7.6 39.4 4.2 48.28 Q8.19 50.61 9.65 45.58 "
             "Q8.18 36.05 2.54 31.16Z", "url(#peach)"),
        path("M.3 24.3 C7.98 37 13 40.3 5.76 48.1 C7.7 41.4 5.41 39.56 .3 24.3Z", "#cd3868"),
        path("M-9.83 43.61 Q-7 36.46 -3.44 33 Q-6.77 46.6 2.45 53.55 "
             "Q-8.85 53.93 -9.83 43.61Z", "url(#silk)"),
        path("M-6.03 37.7 Q-4.5 48.57 .96 48.81 Q-1.7 42.7 -1.77 36.3Z", "#ff9fb0"),
        path("M-5 39 Q.6 35.49 -2.42 30.47 Q-.99 38.96 -5 39Z", "#ffdec6"),
        path("M-7.5 46 Q-5.42 50 -.58 50.68 Q-4.97 51.03 -7.5 46Z", "#ffd3aa"),
        line("M-4 52 Q-12.42 45.55 -6.3 36.8 M-6.79 44.74 Q-7.31 41.49 -4.29 36.05", "#fffbea", .95),
        line("M-3.31 46 Q-5.85 41.65 -3.17 38 M-1.58 46.42 Q-4.1 42.38 .94 36.5", "#ffe8ea", 1.03),
        line("M1.5 53.42 Q4.05 53.1 4.2 48.28 Q8.07 50.3 9.65 45.58", "#fff4d6", 1.21),
        line("M6.17 45.1 Q7.5 39 3.7 37.04 M6.21 35.55 Q9.3 39.32 8.8 42.48", "#ffded7", 1.02),
        line("M-.5 23.86 C-2.3 32.54 6.36 39.7 4.2 48.28", "#a62a59", 2.44),
        line("M-1 23 C-3.3 34.05 5.77 40.9 3.42 47.8", "#fff5c3", 1.17),
        line("M.98 33.67 Q2.79 34.57 5.6 38.91 M-.15 28.6 Q4.74 33.04 6.15 36.75", "#ffdedd", 1.30),
    ]

    leaf = "M0 25 Q-1 18 -8.4 17.2 Q-9 24 -2.8 27.1 L.6 27.4Z"
    parts += [
        path("M.3 28 Q.27 16.9 7.13 16.2 Q10.4 23.8 .3 28Z", "url(#leaf)", "#391629", 2.18),
        line("M.8 26 Q3.42 21 6.35 17.81", "#fff7d3", 1.2),
        path(leaf, "url(#leaf)", "#301f23", 2.27),
        path("M-8 18 Q-3.23 23 0 25.75 Q-8 24 -8 18Z", "#4a8051"),
        line("M-7 18.6Q-4.5 22.55 -1.17 24.43", "#f4ffd2", 1.25),
        circle(0, 22.8, 3.4, "#f19557", 1, "#59172b", 1.56),
        circle(0, 22.7, 2.09, "#fff491"),
        star(-.68, 22.05, 2.72, "heart"),
    ]

    return nib(n, parts, 32.75, .756, .955)


def prism(n):
    """Aqua glass twisting over the edges of an impossible woven loop."""
    ink = "#0c0b2c"
    defs = (
        gradient("tide", ["#fcfff9", "#63fcf4", "#00e5d7", "#0d61b6"], True)
        + gradient("amber", ["#fff497", "#ffad10", "#ff5132", "#f114b9"], True)
        + gradient("amethyst", ["#4030d1", "#9351ff", "#ff81fd", "#6723f6"], True)
        + gradient("crown", ["#275780", "#311586", "#04063a"], True)
        + gradient("ribbon", ["#efffff", "#00fcd0", "#24caff", "#6237ec", "#fc84e8"], True)
        + moonsteel.flare("glow", "#25fff5")
    )
    tip = "M0 -1.1 Q.85 9 4.35 17 L2.05 25 1 30 -1.65 30 -3.6 18Z"
    # Open the eye of the loop at low DPI. One glass edge here is only a pixel wide.
    opening = 1.02 if n <= 40 else 1.15
    band = (
        "M-.65 24 C2.9 29.8 9.5 31.5 9.55 38 Q10.5 46.8 5.6 51 "
        "Q-.2 48 -8.2 46 Q-8.5 38.35 -7 33Z "
        "M-1.35 29.8 L-7.3 40.9 7.3 43.9Z"
    )
    parts = [
        f"<defs>{defs}</defs>",
        path(tip, ink, ink, 3.08), path(tip, "url(#crown)"),
        path("M0 .25 L.16 14 -1.65 25 -3.6 18Z", "url(#tide)"),
        path("M0 0 Q.85 9 4.35 17 L.3 21.8Z", "url(#amethyst)"),
        path("M0 .65 L-.2 11 -1.3 16 -.3 22 .93 12Z", "#f5ffff"),
        line("M.07 .68 L-3.32 18 -1.8 23.8", "#a7ffff", 1.15),
        path("M3.25 14 Q5.3 19 .05 26.8 L-3.1 29.2 Q1.4 22.2 3.25 14Z", "url(#amber)"),
        line("M3.7 16 L.25 23.8 -1.2 26.7", "#fff5b1", .83),
        f'<path d="{band}" fill="{ink}" stroke="{ink}" stroke-width="3.52" fill-rule="evenodd"/>',
        path("M-8.2 46 Q-8.5 38.35 -7 33 L-.65 24 Q.7 26 1.9 30 "
             "L-5.78 40.23 -3.1 44Z", "url(#ribbon)"),
        path("M-8.2 46 L-5.78 40.23 Q.2 42.92 6.4 41.16 L5.6 51Q-.2 48 -8.2 46Z", "url(#amber)"),
        path("M-.65 24 C2.9 29.8 9.5 31.5 9.55 38 Q10.5 46.8 5.6 51 "
             "Q5.8 39 -.8 31.75 L-4.32 38.14Z", "url(#amethyst)"),
        path("M1.23 29 Q9.9 35 5.23 43.2 Q4.9 35.31 .15 33.2Z", "#5621d8"),
        path("M8.85 36 L5.8 46.5 9 42Z", "#927aff"),
        path("M-8.2 46 Q-6 40 -5.78 40.23 L1.8 43 -4.1 43.82Z", "#fff098"),
        line("M-8.2 45.75 Q-8.4 39 -7 33 L-.65 24 1 28.3 -5.78 40.23", "#4efffa", 1.52),
        line("M-.65 24 C2.9 29.8 9.5 31.5 9.55 38 Q10.5 46.8 5.6 51", "#ffc1ff", 1.42),
        line("M5.6 51 Q5.8 39 -.8 31.75 L-5.78 40.23 Q.9 43 4.15 41.8", "#f4faff", opening),
        line("M-8.2 46 Q-.2 48 5.6 51", "#ffb76a", 1.1),
        path("M-6.66 33 L-.64 25.64 .2 28.46 -6.62 40.95Z", "#2e37d6", a=.58),
        path("M-6.77 34.17 L-4.95 30.92 -6.37 37.81Z", "#a1ffff"),
        path("M-7.44 45.57 L-4 43.82 1.82 43 4.56 49.84Z", "#ff6c22", a=.69),
        path("M-4.31 46.34 L1.86 43.16 -.34 46.2Z", "#fff7a6", a=.88),
        path("M1.89 43.14 L4.17 42.08 5.6 50.36Z", "#ff666a"),
        path("M3.78 29 Q8.1 32 9.17 38.08 L5.51 33.78Z", "#ffa6ff", a=.83),
        line("M-1.29 25.6 L-6.48 34.89 M5.64 49.34 L7.09 40.82", "#73f5f5", .64),
        star(-5.45, 32.25, 3.45, "glow"),
    ]
    return nib(n, parts, 33, .855, .978)


# Hotspot, reflected light, shadow and detail gain at 32 px.
PENS = {
    "Warlord": ("b86f49", "dddfea", "77504a", .60),
    "Blossom": ("b17275", "ffebc0", "835649", .41),
    "Kaleidoscope": ("18899c", "a6ecff", "3d459e", .45),
}


def finish(key, n, rgba):
    """Hint the pen points and restore slim facets lost to downsampling."""
    out = bytearray(rgba)
    for i in range(0, len(out), 4):
        a = rgba[i + 3]
        if a <= 3:
            # Drop resampling dust, including inside the tiny eye of the prism.
            out[i:i+4] = bytes(4)
            continue
        if key == "Glitch":
            continue  # Keep the sight in exact register with the grid.
        x = (i // 4) % n
        adj = []
        if x:
            adj.append(i - 4)
        if x + 1 < n:
            adj.append(i + 4)
        if i >= 4 * n:
            adj.append(i - 4 * n)
        if i + 4 * n < len(out):
            adj.append(i + 4 * n)
        # Weight by alpha so invisible pixels never add a dark fringe.
        weight = sum(rgba[j+3] for j in adj)
        if weight:
            gain = PENS[key][3] * (32 / n) * (a / 255)
            for c in range(3):
                mid = sum(rgba[j+c] * rgba[j+3] for j in adj) / weight
                p = rgba[i+c]
                out[i+c] = max(0, min(255, round(p + (p - mid) * gain)))
            out[i+3] = min(255, a + int((255 - a) * gain * .49))

    # A literal single-pixel point, with a small glint behind it on the left.
    if key in PENS:
        point, light, shade, _ = PENS[key]
        out[:4] = bytes.fromhex(point + "ff")
        out[4*n:4*n+4] = bytes.fromhex(light + "ff")
        out[4*n+4:4*n+8] = bytes.fromhex(shade + "ff")
    return bytes(out)


DRAW = {"Magic": None, "Warlord": sword, "Glitch": reticle, "Blossom": quill, "Kaleidoscope": prism}


def selection_role(key):
    return "Crosshair" if key == "Glitch" else "Arrow"


def vector(key, n):
    if key == "Magic":
        return moonsteel.art("Arrow", 0)
    return document(n, DRAW[key](n))


def pointer(key):
    if key == "Magic":
        images = dict(moonsteel.render(vector(key, 64)))
    else:
        images = {}
        for n in moonsteel.SIZES:
            (_, pixels), = moonsteel.render(vector(key, n), [n])
            images[n] = finish(key, n, pixels)
    return moonsteel.cursor(selection_role(key), images)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dest", type=Path)
    output = parser.parse_args().dest
    if output.is_symlink() or (output.exists() and (not output.is_dir() or any(output.iterdir()))):
        parser.error("Choose a new or empty directory.")
    moonsteel.make(output, moonsteel.ROLES)
    moonsteel.make(output, moonsteel.ROLES, wildfire.art, "Wildfire-")
    for theme in DRAW:
        with (output / f"{theme}.cur").open("xb") as stream:
            stream.write(pointer(theme))

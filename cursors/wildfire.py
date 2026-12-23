# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Wildfire. Keep the working edge still while the embers breathe behind it."""

from math import cos, sin, tau

from moonsteel import (
    circle, flare, gradient, group, halo, line, path, place,
)

SOOT = "#1b1018"
HOT, LIT, RED = "#ff7621", "#fff3be", "#ed2909"
GILT, LAVA, ROCK = "url(#gilt)", "url(#lava)", "url(#rock)"
DEFS = "".join([
    gradient("gilt", ["#e26a1c", "#fff9bc", "#ff9f39", "#fff2a1", "#ff6220"]),
    gradient("lava", ["#fffcec", "#ffc23b", "#ff6a14", "#ff2b0d", "#971123"], True),
    gradient("rock", ["#170f17", "#512027", "#28131d", "#70231d", "#1c111a"]),
    gradient("fire", ["#fa2400", "#ff7f00", "#ffe35d", "#fff8cd"], True),
    flare("heat", "#ff5a06"), flare("spark", "#ffb217"),
])


def rim(d, fill=ROCK, light=GILT, edge=4):
    return path(d, fill, SOOT, edge) + line(d, light, edge * .41)


def spark(x, y, r, alpha=1):
    return halo(x, y, r * 3, alpha * .68, "heat") + path(
        f"M{x-r:.2f} {y:.2f}l{r*1.2:.2f} {-2*r:.2f} {r*.8:.2f} {2*r:.2f} "
        f"{-r*1.4:.2f} {r*1.6:.2f}Z", LIT, HOT, r * .55, alpha
    )


def flame(t):
    # The two curling edges move out of phase. Both start at the same wick.
    a, b = sin(t), sin(2 * t + 1.2)
    tip = 4 * a + b
    d = (
        f"M0 0C-9 -3 {-10+a:.2f} -9 -6 {-15-b:.2f}Q-7 -10 -4 -10"
        f"C{-1+a:.2f} -16 {tip-6:.2f} -18 {tip:.2f} {-24+b:.2f}"
        f"C{tip-3:.2f} -17 5 -15 3 -8Q6 -10 {6+b:.2f} -14C8 -6 7 -3 0 0Z"
    )
    inner = f"M0 0Q-5 -4 -2 -9C-2 -5 {3+a:.2f} -11 {a:.2f} -15Q8 -4 0 0Z"
    return (
        halo(0, -6, 12, .8, "heat") + path(d, "url(#fire)", RED, .86)
        + path(inner, LIT) + line(f"M-5 -5Q-4 -3 0 -2Q{6+b:.2f} -5 4 -8", "#ffffff", .9)
    )


def shard(t):
    # A thin shard with a warm bevel. Never animate the first three raster rows.
    bow = 2 * sin(t)
    return (
        place(flame(t), 19, 25, .92, 146)
        + line(f"M18 22Q{29+bow:.2f} 25 30 33Q32 38 37 39", RED, 1.65, .77)
        + line(f"M18 22Q{28+bow:.2f} 25 30 33", LIT, .9)
        + rim("M0 0L21 15L17 17L23 26L18 25L16 29L12 20L8 24Z", ROCK, GILT, 3.6)
        + path("M1 2L15 15 12 15 16 22 9 16 9 19Z", LIT)
        + path("M3 4L19 15 16 15 21 24 13 16 15 15Z", LAVA)
        + line("M9 19L12 16 16 24 17 20 20 23", HOT, 1.2)
        + halo(16, 17, 4.5, .84 + .12 * sin(t * 2), "spark")
        + spark(17 + cos(t), 34 - sin(t) * 2, .95, .7 - .25 * sin(t))
        + spark(32 + 1.7 * cos(t), 26 + 2 * sin(t), 1, .6 + .35 * sin(t))
    )


def dart(t):
    # Leave room for the outer sparks at the busiest point of the loop.
    return group(shard(t), "scale(.96)")


def vortex(t):
    # Three cusps and a single bright ember make the direction legible at 32px.
    curl = rim("M-20 0C-21 -15 -4 -25 10 -16Q0 -19 -5 -11Q-14 -9 -20 0Z", LAVA, GILT, 2.9)
    curl += line("M-19 4C-15 -9 -5 -7 -1 -10", RED, 2)
    spin = "".join(group(curl, f"rotate({120 * k})") for k in range(3))
    spin += spark(-9, -15, 2.3) + spark(-15, 1, 1.2) + spark(23, -7, 1.4)
    return (
        halo(0, 0, 24, .7, "heat")
        + group(spin, f"rotate({360*t/tau:.3f})")
        + place(flame(t), 0, 7, .65)
    )


def hand(t):
    glove = "M17 27V7C17 1 25 1 25 7V21C26 15 32 17 32 22C34 17 39 20 39 25C42 21 47 24 47 29V39L43 51L23 52L9 32Q9 24 17 30Z"
    return (
        rim(glove, ROCK, LIT, 4.4) + line("M20 7V26M27 24V30M34 25V31M41 27V33", HOT, 2)
        + path("M19 10V7Q21 3 23 7V14Z", LIT)
        + place(flame(t), 32, 49, .88)
        + rim("M21 47L32 51L44 47L42 55L31 59L23 55Z", LAVA, GILT, 3)
        + line("M23 51L31 55 42 51", SOOT, 2)
        + spark(50 + cos(t), 38 - 2 * sin(t), 1.12, .74 + .2 * cos(t))
    )


def lance():
    return (
        rim("M32 3L42 20 35 17 34 33H30L29 17 22 20Z", ROCK)
        + path("M32 5L33 28L30 15Z", LIT)
        + path("M32 8L38 17L33 14Z", HOT)
    )


def role_art(role, t):
    if role == "Arrow":
        return dart(t)
    if role == "Help":
        q = "M34 17C35 6 51 7 51 16C51 23 42 21 42 28"
        return (dart(0) + line(q, SOOT, 8) + line(q, GILT, 4)
                + circle(42, 37, 4, LIT, 1, SOOT, 2) + halo(42, 37, 8, .8, "heat"))
    if role == "AppStarting":
        return dart(0) + place(vortex(t), 43, 20, .74)
    if role == "Wait":
        return place(vortex(t), 32, 32, 1.13)
    if role == "Crosshair":
        spike = line("M32 7V23", SOOT, 5) + line("M32 7V23", LIT, 2)
        return (circle(32, 32, 16.5, "none", 1, SOOT, 4)
                + circle(32, 32, 16.5, "none", 1, HOT, 1.6)
                + "".join(group(spike, f"rotate({k * 90} 32 32)") for k in range(4))
                + circle(32, 32, 2.1, LIT, 1, SOOT, 1.6))
    if role == "IBeam":
        bars = "M23 7Q29 7 32 11Q35 7 41 7M32 10V54M23 57Q29 57 32 53Q35 57 41 57"
        return (line(bars, SOOT, 5) + line(bars, LIT, 1.55)
                + line("M24 7L32 11 40 7M24 57L32 53 40 57", HOT, 1.95))
    if role == "NWPen":
        return (rim("M3 61L10 44L43 11Q56 2 55 18L22 51Z")
                + line("M5 59L46 15", LIT, 2.3) + line("M13 44L20 51", HOT, 3.5)
                + place(flame(t), 43, 21, 1, 35))
    if role == "No":
        return (circle(32, 32, 20, "none", 1, SOOT, 10)
                + circle(32, 32, 20, "none", 1, LAVA, 6)
                + line("M17 17L47 47", SOOT, 10) + line("M17 17L47 47", LAVA, 6)
                + line("M17 15L49 47", LIT, 1.4))
    if role.startswith("Size") or role == "UpArrow":
        angles = {"SizeNS": 0, "SizeWE": 90, "SizeNWSE": -45, "SizeNESW": 45}
        spear = lance()
        if role == "UpArrow":
            return (line("M32 22V49", SOOT, 7) + line("M32 22V49", LIT, 2)
                    + place(flame(0), 32, 42, .82, 180) + spear)
        v = spear + group(spear, "rotate(180 32 32)")
        shafts = v + group(v, "rotate(90 32 32)") if role == "SizeAll" else v
        hub = rim("M32 26L38 32 32 38 26 32Z", LAVA, LIT, 3)
        return group(shafts + hub, f"rotate({angles.get(role, 0)} 32 32)")
    if role == "Hand":
        return hand(t)
    if role == "Pin":
        return (rim("M32 60Q12 35 12 24A20 20 0 1 1 52 24Q52 36 32 60Z")
                + place(flame(t), 32, 37, 1.13) + path("M32 56L27 44L37 44Z", LAVA))
    if role == "Person":
        return (rim("M7 53C8 25 56 25 57 53L32 58Z") + place(flame(t), 32, 54, .78)
                + circle(32, 18, 13, ROCK, 1, SOOT, 4)
                + circle(32, 18, 13, "none", 1, GILT, 2.3))
    raise ValueError(role)


def art(role, phase):
    body = role_art(role, phase * tau)
    return (
        '<svg xmlns="http://www.w3.org/2000/svg" width="384" height="384" '
        'viewBox="0 0 64 64" stroke-linejoin="round" stroke-linecap="round">'
        f"<defs>{DEFS}</defs>{body}</svg>"
    )

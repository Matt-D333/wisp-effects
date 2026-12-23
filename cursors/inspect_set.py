#!/usr/bin/env python3
# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Decode and test both cursor sets. Export a gallery from the actual files."""

from __future__ import annotations

import base64
import json
import struct
import sys
from pathlib import Path

import pointers
import wildfire
from moonsteel import CYCLES, ROLES, SIZES, art, hotspot, png


def parts(b):
    p = 0
    while p < len(b):
        k, n = struct.unpack_from("<4sI", b, p)
        p += 8
        assert p + n <= len(b)
        yield k, b[p : p + n]
        p += (n + 1) & ~1
    assert p == len(b)


def frames(path):
    raw = path.read_bytes()
    n = CYCLES.get(path.stem.removeprefix("Wildfire-"), 1)
    if n == 1:
        yield raw
        return
    assert raw[:4] == b"RIFF" and raw[8:12] == b"ACON"
    assert struct.unpack_from("<I", raw, 4)[0] + 8 == len(raw)
    meta = dict(parts(raw[12:]))
    assert struct.unpack("<9I", meta[b"anih"]) == (36, n, n, 0, 0, 32, 1, 2, 1)
    assert meta[b"LIST"][:4] == b"fram"
    for k, data in parts(meta[b"LIST"][4:]):
        assert k == b"icon"
        yield data


def uncur(role, frame):
    assert struct.unpack_from("<HHH", frame) == (0, 2, 5)
    offsets = 86
    result = {}
    for i, n in enumerate(SIZES):
        x, y, c, r, hx, hy, N, p = struct.unpack_from("<BBBBHHII", frame, 6 + 16 * i)
        assert (x, y, c, r) == (n, n, 0, 0)
        assert (hx, hy) == hotspot(role, n) and p == offsets
        assert struct.unpack_from("<IiiHHIIiiII", frame, p) == (
            40,
            n,
            2 * n,
            1,
            32,
            0,
            N - 40,
            0,
            0,
            0,
            0,
        )
        offsets += N
        stride = ((n + 31) // 32) * 4
        assert N == 40 + n * (4 * n + stride)
        b = frame[p + 40 : p + N]
        data = bytearray()
        for j in reversed(range(n)):
            row = bytearray(b[4 * n * j : 4 * n * (j + 1)])
            row[2::4], row[::4] = row[::4], row[2::4]
            data.extend(row)
            mask = b[n * n * 4 + j * stride : n * n * 4 + (j + 1) * stride]
            for q, alpha in enumerate(row[3::4]):
                assert bool(mask[q // 8] & (128 >> (q % 8))) == (alpha == 0)
            assert not any(mask[n // 8 :]), "nonzero mask padding"
        alpha = data[3::4]
        assert (
            len(data) == n * n * 4
            and max(alpha) > 202
            and 0.02 < sum(alpha) / (255 * n * n) < 0.49
        )
        if role in ("Arrow", "Help", "AppStarting", "Hand"):
            assert alpha[hy * n + hx] > 209, (role, n, hx, hy)
        if role == "Arrow":
            assert max(i // n for i, v in enumerate(alpha) if v > 84) < n * 0.73
            assert max(i % n for i, v in enumerate(alpha) if v > 84) < n * 0.64
        result[n] = bytes(data)
    assert offsets == len(frame)
    return result


def diff(a, b):
    # Motion check on premultiplied values so fully transparent pixels
    # contribute nothing to the score.
    def rgba(x):
        return [v if i % 4 == 3 else v * x[i | 3] // 255 for i, v in enumerate(x)]

    return sum(abs(x - y) for x, y in zip(rgba(a), rgba(b)))


def uri(w, h, rgba):
    return "data:image/png;base64," + base64.b64encode(png(w, h, rgba)).decode()


def uri_svg(doc):
    return "data:image/svg+xml;base64," + base64.b64encode(doc.encode()).decode()


def inspect(base, fire=False):
    prefix, artist = ("Wildfire-", wildfire.art) if fire else ("", art)
    out = []
    count = 0
    members = ROLES if fire else (*ROLES, *pointers.DRAW)
    for role in members:
        variant = role in pointers.DRAW
        shape = pointers.selection_role(role) if variant else role
        n = CYCLES.get(role, 1)
        p = base / (prefix + role + (".ani" if n > 1 else ".cur"))
        a = [uncur(shape, f) for f in frames(p)]
        if variant:
            if role == "Magic":
                assert p.read_bytes() == next(frames(base / "Arrow.ani")), "Aster must match frame one"
            for size, rgba in a[0].items():
                alpha = rgba[3::4]
                aim = size // 2 if role == "Glitch" else 0
                assert hotspot(shape, size) == (aim, aim)
                assert alpha[aim * size + aim] == 255, (role, size, "faint tip")
                assert sum(v > 128 for v in alpha) < .145 * size * size
                assert all(v or not any(rgba[i * 4 : i * 4 + 3]) for i, v in enumerate(alpha))
        assert len(a) == n
        count += n * len(SIZES)
        if n > 1:
            if role == "Arrow":
                for size in SIZES:
                    # Neon and silk can move. The first three rows of the
                    # actual pointer, including its contact pixel, must not.
                    tips = {frame[size][: 3 * size * 4] for frame in a}
                    assert len(tips) == 1, ("Unsteady tip", size)
                    for frame in a:
                        alpha = frame[size][3::4]
                        assert sum(v > 128 for v in alpha) < 0.145 * size * size
            assert len({frame[48] for frame in a}) >= n // 2
            motion = [diff(a[i - 1][48], a[i][48]) for i in range(n)]
            assert (
                motion[0] <= max(motion[1:]) * 1.6
                and max(motion) <= sum(motion) / len(motion) * 4
            ), (role, motion[0], max(motion))
            print(
                role,
                "frames",
                n,
                "wrap / max change",
                round(motion[0] / max(motion), 2),
                "peak / avg",
                round(max(motion) * n / sum(motion), 2),
            )
        out.append(
            {
                "role": role,
                "count": n,
                "hot": hotspot(shape, 32),
                "preview": uri(32, 32, a[0][32]),
                "file": p.name.replace("Wildfire-", "Wildfire/", 1),
                "collection": "wildfire" if fire else "themes" if variant else "roles",
                "slot": None if variant else ROLES.index(role),
                "crop": uri(64, 64 * n, b"".join(f[64] for f in a)),
                "detail": [
                    uri_svg(pointers.vector(role, 64) if variant else artist(role, k / n))
                    for k in range(n)
                ]
                if "--gallery" in sys.argv
                else [],
                "actual": uri(48, 48 * n, b"".join(f[48] for f in a)),
            }
        )
    print(
        len(ROLES),
        "roles and",
        len(members) - len(ROLES),
        "themed pointers at",
        len(SIZES),
        "native sizes",
        count,
        "raster frames, all masks and hotspots OK",
    )
    return out


if __name__ == "__main__":
    if not __debug__:
        sys.exit("Use Python without -O to check the cursor data.")
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(".")
    checked = inspect(folder) + inspect(folder, fire=True)
    if "--gallery" in sys.argv:
        source = Path(__file__).with_name("gallery.html.in").read_text(encoding="utf-8")
        (folder / "Moonsteel.html").write_text(
            source.replace("__IMAGES__", json.dumps(checked)), encoding="utf-8"
        )

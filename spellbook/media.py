# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Rebuild the curated web previews from the desktop renderer and sample banks."""

import base64
import json
import re
import subprocess
from pathlib import Path

JS_HEADER = "// Wisp by @Matt-D333. SPDX-License-Identifier: GPL-3.0-only\n"
ROOT = Path(__file__).resolve().parents[1]
BUILD = ROOT / ".build"
RENDER = BUILD / "WebRender.exe"
SITE = ROOT / "docs/play"
TEMP = BUILD / "renders"
FF = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-threads", "2", "-y"]
# Published addresses and filenames are permanent, even when the UI order changes.
# The early "hud" clip shows a pointer trail and keeps its original URL.
WEB_KEYS = {
    "Letters": "letters", "Selection": "selection", "Charge": "starfall",
    "PointerTrail": "hud", "Click": "click", "Drag": "drag", "Scroll": "lightning",
    "CrossDisplays": "portal", "CopyPaste": "transfer", "Undo": "rewind",
    "Save": "seal", "SwitchApps": "rift", "Taskbar": "taskbar",
}
SCENES = tuple(WEB_KEYS.values())


def browser_themes():
    """Only the brushes on the demo page have a corresponding browser experience."""
    page = (ROOT / "docs/index.html").read_text(encoding="utf-8")
    names = re.findall(r'<script defer src="play/themes/([a-z0-9]+)\.js"></script>', page)
    if not names or len(set(names)) != len(names):
        raise ValueError("Missing or duplicate browser themes")
    return names


def index():
    rows = iter(subprocess.check_output([RENDER, "list"]).decode("utf-8").splitlines())
    for row in rows:
        theme, title, motto, release, gains = row.split("\t")
        # Keep the colour controls, original hues and six recipes in sync
        # with Windows. Never export names from a user's preferences.
        line = next(rows)
        palette = None
        if line != "-":
            first, second, count = line.split("\t")
            choices = []
            for _ in range(int(count)):
                name, recipe = next(rows).split("\t")
                choices.append([name, *map(int, recipe.split("-"))])
            palette = dict(labels=[first, second], choices=choices)
        scenes = []
        missing = dict(WEB_KEYS)
        for _ in SCENES:
            action, i, count, name, title_text, trigger, note, width, height = next(rows).split("\t")
            if action not in missing:
                raise ValueError(f"Unexpected or repeated gallery action {action} in {theme}")
            key = missing.pop(action)
            scenes.append(dict(key=key, scene=int(i), frames=int(count), name=name,
                               caption=title_text, trigger=trigger, note=note,
                               width=int(width), height=int(height)))
        yield theme, dict(title=title, motto=motto, release=release, palette=palette,
                          gains=list(map(float, gains.split(","))), scenes=scenes)


def sound(name, source):
    # Original 24 kHz stereo PCM, split on exact sample boundaries. JS wrappers
    # allow local file use in browsers that reject fetch(file://...). No requests
    # happen until the sound button is used. One 2-second key bank is sufficient
    # for ordinary typing.
    target = SITE / "media" / name
    wav = BUILD / "assets" / (source + ".wav")
    parts = {"cues": (54 if name == "magic" else 18, 6)}
    for mix, start in [("veil-", 0), ("halo-", 18), ("mist-", 36)] if name == "magic" else [("", 0)]:
        parts[mix + "ink"] = (start, 2)
        parts[mix + "charge"] = (start + 2, 16)
    for part, (offset, length) in parts.items():
        cmd = FF + ["-ss", str(offset), "-t", str(length), "-i", str(wav),
                    "-map_metadata", "-1", "-c:a", "libopus", "-b:a", "96k",
                    "-flags:a", "+bitexact", "-fflags", "+bitexact", "-f", "ogg", "-"]
        ogg = subprocess.check_output(cmd)
        key = name + "/" + part
        payload = base64.b64encode(ogg).decode("ascii")
        (target / (part + ".js")).write_text(
            JS_HEADER + 'Wisp.bank("' + key + '","' + payload + '");\n',
            encoding="ascii", newline="\n",
        )


def clip(theme, item):
    name = theme.lower()
    dest = SITE / "media" / name / item["key"]
    png = TEMP / (name + "-" + item["key"] + ".png")
    args = [str(RENDER), "clip", theme, str(item["scene"]), str(png.relative_to(ROOT)).replace("/", "\\")]
    webm = TEMP / (png.stem + ".webm")
    cmd = FF + ["-f", "rawvideo", "-pixel_format", "bgra", "-video_size", f"{item['width']}x{item['height']}",
                "-framerate", "60", "-i", "-", "-an", "-map_metadata", "-1", "-pix_fmt", "yuv420p",
                "-c:v", "libvpx-vp9", "-threads", "3", "-row-mt", "1", "-speed", "4",
                "-b:v", "0", "-crf", "22", "-g", "60", "-fflags", "+bitexact", str(webm)]
    with subprocess.Popen(args, cwd=ROOT, stdout=subprocess.PIPE) as render:
        try:
            subprocess.run(cmd, stdin=render.stdout, check=True)
        finally:
            render.stdout.close()
    if render.returncode:
        raise RuntimeError("Renderer failed for " + png.stem)
    actual = subprocess.check_output(["ffprobe", "-v", "error", "-count_packets", "-select_streams", "v:0",
                                      "-show_entries", "stream=nb_read_packets", "-of", "csv=p=0", webm])
    if int(actual.strip()) != item["frames"]:
        raise RuntimeError("Frame count mismatch for " + png.stem)
    subprocess.run(FF + ["-i", str(png), "-c:v", "libwebp", "-quality", "92", "-compression_level", "6",
                         "-pix_fmt", "yuv420p", str(dest.with_suffix(".webp"))], check=True)
    print(png.stem, item["frames"], webm.stat().st_size, flush=True)
    webm.replace(dest.with_suffix(".webm"))


def browser_index(entries):
    # Windows artists can be previewed without authoring a browser brush,
    # a card or a set of movie files. Keep the order of the published demo.
    entries = {key.lower(): (key, entry) for key, entry in entries}
    requested = browser_themes()
    missing = set(requested) - entries.keys()
    if missing:
        raise ValueError("Missing Windows artwork for " + ", ".join(sorted(missing)))
    return {key: entries[key] for key in requested}


def export(theme=None, chapters=None, *, labels_only=False):
    TEMP.mkdir(parents=True, exist_ok=True)
    designs = browser_index(index())
    catalog = {name: entry for name, (_, entry) in designs.items()}
    if theme and theme not in catalog:
        raise ValueError("Unknown theme " + theme)
    if not catalog or any(sum(s["frames"] for s in t["scenes"]) != 1860 for t in catalog.values()):
        raise ValueError("Incomplete native gallery")
    (SITE / "catalog.js").write_text(
        JS_HEADER + "// Generated by tools/build.py refresh-labels or refresh-media.\n"
        "window.Wisp = { catalog: " + json.dumps(catalog, indent=2) + " };\n",
        encoding="utf-8", newline="\n",
    )
    if labels_only:
        return
    for name, (source, data) in designs.items():
        if theme and theme != name:
            continue
        (SITE / "media" / name).mkdir(parents=True, exist_ok=True)
        if not chapters:
            sound(name, source)
        for item in data["scenes"]:
            if not chapters or item["key"] in chapters:
                clip(source, item)

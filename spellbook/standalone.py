# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Turn the hosted Spellbook into a fully offline HTML file, with the same code and media."""

import base64
import hashlib
import json
import re
from pathlib import Path

from media import JS_HEADER

ROOT = Path(__file__).resolve().parents[1]
SITE = ROOT / "docs/play"
BRIDGE = """Wisp.embedded = path => {
  const asset = document.getElementById("asset-" + path);
  if (!asset) throw new Error("Missing embedded media");
  return asset.content.textContent;
};"""


def encode(data):
    return base64.b64encode(data).decode("ascii")


def audio_payload(path):
    key = path.relative_to(SITE / "media").with_suffix("").as_posix()
    match = re.fullmatch(
        re.escape(JS_HEADER) + r'Wisp\.bank\("([a-z/-]+)","([a-zA-Z0-9+/=]+)"\);\s*',
        path.read_text(encoding="ascii"),
    )
    if not match or match[1] != key:
        raise ValueError(f"Expected a generated sample in {key}")
    opus = base64.b64decode(match[2], validate=True)
    if not opus.startswith(b"OggS") or b"OpusHead" not in opus[:64]:
        raise ValueError(f"Expected Ogg Opus in {key}")
    return match[2]


def assets(catalog):
    # Verify exact names too. An unrelated extra item must never hide a missing one.
    imported = set()
    initial, movies = [], []
    # Read the wrapper as data. Never run any generator output as code here.
    for file in sorted((SITE / "media").glob("*/*")) + sorted((SITE / "images").glob("*-valley.webp")):
        key = file.relative_to(SITE).as_posix()
        imported.add(key)
        if not re.fullmatch(r"[a-z0-9/.-]+", key) or not file.stat().st_size or file.is_symlink():
            raise ValueError("Unexpected path " + key)
        if file.suffix == ".js":
            payload = audio_payload(file)
        elif file.suffix in (".webm", ".webp"):
            payload = encode(file.read_bytes())
        else:
            raise ValueError("Unexpected media " + key)
        target = movies if file.suffix == ".webm" else initial
        target.append('<template id="asset-' + key + '">' + payload + "</template>")
    expected = set()
    # assemble() checks the exact theme list and order against the browser scripts.
    if not catalog:
        raise ValueError("Invalid theme list")
    for theme, details in catalog.items():
        scenes = [scene["key"] for scene in details["scenes"]]
        if len(scenes) != 13 or len(set(scenes)) != 13:
            raise ValueError("Expected thirteen native scenes per theme")
        expected.add(f"images/{theme}-valley.webp")
        for scene in scenes:
            for ext in ("webm", "webp"):
                expected.add(f"media/{theme}/{scene}.{ext}")
        expected.add(f"media/{theme}/cues.js")
        for profile in (("mist-", "halo-", "veil-") if theme == "magic" else ("",)):
            for part in ("ink", "charge"):
                expected.add(f"media/{theme}/{profile}{part}.js")
    if imported != expected:
        raise ValueError("Unexpected or missing media " + ", ".join(sorted(imported ^ expected)))

    return "\n".join(initial), "\n".join(movies)


def inline(page):
    hashes = []

    def script(name):
        js = (SITE / name).read_text(encoding="utf-8")
        if name == "catalog.js":
            js += BRIDGE + "\n"
        if "</script" in js.lower():
            raise ValueError("Unescaped script close in " + name)
        hashes.append("'sha256-" + encode(hashlib.sha256(js.encode()).digest()) + "'")
        return "<script>" + js + "</script>"

    sources = re.findall(r'<script defer src="play/((?:themes/)?[a-z]+\.js)"></script>', page)
    page = re.sub(r'  <script defer src="play/(?:themes/)?[a-z]+\.js"></script>\n', "", page)
    app = "\n".join(script(name) for name in sources)
    page = page.replace("</body>", app + "\n</body>")
    catalog = (SITE / "catalog.js").read_text(encoding="utf-8")
    themes = json.loads(catalog.split("catalog: ", 1)[1].rsplit(" };", 1)[0])
    brushes = [f"themes/{name}.js" for name in themes]
    if sources != ["catalog.js", "ink.js", "surface.js", *brushes, "navigation.js", "charge.js", "sound.js", "gallery.js", "palettes.js", "colours.js", "app.js"]:
        raise ValueError("Unexpected script list")
    page = page.replace("script-src 'self';", "script-src " + " ".join(hashes) + ";")
    page = page.replace("style-src 'self' 'unsafe-inline'", "style-src 'unsafe-inline'")
    page = page.replace('<link rel="stylesheet" href="play/style.css">',
                        "<style>\n" + (SITE / "style.css").read_text(encoding="utf-8") + "</style>")
    page = re.sub(r'  <meta (?:property="og:|name="twitter:)[^\n]+\n', "", page)
    # Only the hosted page links to the Windows download and the project.
    page = page.replace('<header class="online">', '<header>')
    page = re.sub(r'        <div class="project-links" [^\n]+>\n(?:          <a [^\n]*</a>\n){2}        </div>\n', "", page)
    page = re.sub(r'    <a id="support" [^\n]*</a>\n', "", page)
    page = page.replace("img-src 'self' data:", "img-src data:").replace("media-src 'self' data: blob:", "media-src data:")
    def image(match):
        binary = (SITE / match[1]).read_bytes()
        mime = "image/jpeg" if match[2] == "jpg" else "image/webp"
        return f'src="data:{mime};base64,{encode(binary)}"'

    page = re.sub(r'src="play/(images/[a-z-]+\.(webp|jpg))"', image, page)
    # Posters and audio may be requested at startup. The much larger movies
    # can stream into the page after the editor is already usable.
    initial, movies = assets(themes)
    page = page.replace("<body>", "<body>\n" + initial)
    return page.replace(app, app + "\n" + movies)


def assemble(target):
    page = (ROOT / "docs/index.html").read_text(encoding="utf-8")
    html = inline(page)
    if re.search(r'<(?:a|script|link|video|img)\b[^>]*?(?:href|src)="(?!data:|#)', html):
        raise ValueError("External dependency remains")
    target.parent.mkdir(exist_ok=True, parents=True)
    target.write_bytes(html.encode("utf-8"))
    print(target.name, target.stat().st_size, hashlib.sha256(target.read_bytes()).hexdigest())

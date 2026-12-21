# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Build Wisp on WSL, or prepare the art on Linux and compile natively on Windows.

Run "python tools/build.py --help" for individual stages. Only the explicit
refresh-media target changes tracked assets. All other output is under .build.
"""

import os
import shutil
import subprocess
import sys
from argparse import ArgumentParser
from base64 import b64encode
from hashlib import sha256
from pathlib import Path
from tempfile import TemporaryDirectory

from icon import render
from package import privacy_note, record, require, source_files

ROOT = Path(__file__).resolve().parent.parent
BUILD = ROOT / ".build"
ASSETS = BUILD / "assets"
APP = BUILD / "app"
sys.path.insert(0, str(ROOT / "art"))
from sound import read_bank  # noqa: E402

CHECKS = BUILD / "tests"
CHAPTERS = {
    "transfer": 0,
    "rewind": 1,
    "seal": 2,
    "rift": 3,
    "lightning": 4,
    "portal": 5,
    "letters": 12,
    "click": 6,
    "hud": 7,
    "starfall": 10,
    "taskbar": 11,
    "drag": 13,
    "selection": 14,
}


def run(*args, cwd=ROOT, **kwargs):
    print("+", " ".join(map(str, args[:3])), flush=True)
    subprocess.run(args, cwd=cwd, check=True, **kwargs)


def cxx(name, source):
    extra = ["-fopenmp"] if name == "forge" else []
    run(
        "g++",
        "-std=c++17",
        "-O3",
        "-Wall",
        "-ffp-contract=off",
        *extra,
        source,
        "-o",
        BUILD / name,
    )


def art():
    run(sys.executable, "-B", ROOT / "art/sound.py")
    cxx("forge", "art/forge.cpp")
    cxx("continuity", "art/continuity.cpp")
    env = os.environ.copy()
    env.setdefault("OMP_NUM_THREADS", "4")
    run(BUILD / "forge", cwd=ASSETS, env=env)
    run(BUILD / "continuity", cwd=ASSETS)
    run(sys.executable, "-B", ROOT / "art/verify.py", "verify", cwd=ASSETS)
    render(ASSETS / "Wisp.ico")
    record(ROOT, BUILD, "art")
    book()


def book():
    source = (ROOT / "docs/index.html").read_text(encoding="utf-8")
    # A restricted offline copy can move with the EXE, independent of the web gallery.
    if source.count("'self' data:") != 2:
        raise ValueError("Check the Spellbook content policy")
    source = source.replace("'self' data:", "data:")
    for name in CHAPTERS:
        for ext, kind in (("webp", "image"), ("webm", "video")):
            url = f"media/{name}.{ext}"
            if source.count('"' + url + '"') != 1:
                raise ValueError(f"Missing or repeated gallery entry {url}")
            data = b64encode((ROOT / "docs" / url).read_bytes()).decode("ascii")
            source = source.replace(url, f"data:{kind}/{ext};base64,{data}")
    lettering = '<script src="letter-magic.js"></script>'
    script = (ROOT / "docs/letter-magic.js").read_text(encoding="utf-8")
    if source.count(lettering) != 1 or "</script" in script.lower():
        raise ValueError("Check the letter effect script")
    source = source.replace(lettering, f"<script>{script}</script>")
    loader = '<script src="media/magic.js"></script>'
    if source.count(loader) != 1:
        raise ValueError("Check the preview audio path")
    raw = read_bank()
    inline = (
        '<script>const magicBank = "' + b64encode(raw).decode("ascii") + '";</script>'
    )
    source = source.replace(loader, inline).replace("script-src 'self'", "script-src")
    (ASSETS / "Spellbook.html").write_text(source, encoding="utf-8", newline="\n")
    record(ROOT, BUILD, "book")


def cursors():
    # Generate into a new, empty folder. Never point the generator at a live scheme.
    with TemporaryDirectory(dir=BUILD) as tmp:
        run(sys.executable, "-B", "cursors/moonsteel.py", tmp)
        run(sys.executable, "-B", "cursors/inspect_set.py", tmp, "--gallery")
        out = ASSETS / "cursors"
        out.mkdir(exist_ok=True)
        for path in Path(tmp).iterdir():
            path.replace(out / path.name)
    record(ROOT, BUILD, "cursors")


def winpath(path):
    return str(path.relative_to(ROOT)).replace("/", "\\")


def compiler():
    if os.name == "nt":
        windows = Path(os.environ["SystemRoot"])
        native = windows
    else:
        windows = Path(os.environ.get("WISP_WINDOWS", "/mnt/c/Windows"))
        native = subprocess.check_output(
            ["wslpath", "-w", str(windows)], text=True
        ).strip()
    framework = "Microsoft.NET/Framework64/v4.0.30319"
    csc = windows / framework / "csc.exe"
    if not csc.is_file():
        raise SystemExit(
            "Windows x64 .NET Framework 4.8 compiler required. On WSL, clone on a Windows drive."
        )
    wpf = str(native) + "\\" + framework.replace("/", "\\") + "\\WPF"
    return csc, wpf


def compile_exe(out, entry, *, extra=(), windowed=False, cursor_test=False):
    csc, wpf = compiler()
    args = [
        "/nologo",
        "/codepage:65001",
        "/warn:4",
        "/warnaserror+",
        "/optimize+",
        "/platform:x64",
        "/target:" + ("winexe" if windowed else "exe"),
        "/main:" + entry,
        "/out:" + winpath(out),
        "/r:System.dll",
        "/r:System.Core.dll",
        "/r:System.Drawing.dll",
        "/win32manifest:src\\Wisp.manifest",
    ]
    files = []
    if not cursor_test:
        (ASSETS / "magic.wav").write_bytes(read_bank())
        args += [
            "/r:System.Windows.Forms.dll",
            "/win32icon:" + winpath(ASSETS / "Wisp.ico"),
            "/resource:" + winpath(ASSETS / "lumen.wfx") + ",Wisp.Everyday",
            "/resource:" + winpath(ASSETS / "magic.wav") + ",Wisp.Magic",
        ]
        for name in ("UIAutomationClient", "UIAutomationTypes", "WindowsBase"):
            args.append("/r:" + wpf + "\\" + name + ".dll")
        if entry == "WispDesktop.Checks":
            args.append("/r:" + wpf + "\\UIAutomationProvider.dll")
        files.extend(sorted((ROOT / "src").glob("*/*.cs")))
    files.extend(extra)
    run(csc, *args, *map(winpath, files))


def build():
    require(ROOT, BUILD, "art", "book")
    sources = source_files(ROOT)
    before = {k: sha256(v.read_bytes()).digest() for k, v in sources.items()}
    compile_exe(APP / "Wisp.exe", "WispDesktop.Program", windowed=True)
    shutil.copyfile(ASSETS / "Spellbook.html", APP / "Spellbook.html")
    if any(sha256(v.read_bytes()).digest() != before[k] for k, v in sources.items()):
        raise ValueError("Source changed during compilation. Build again.")
    require(ROOT, BUILD, "art", "book")
    record(ROOT, BUILD, "build")


def test(ci):
    compile_exe(
        CHECKS / "Checks.exe",
        "WispDesktop.Checks",
        extra=sorted((ROOT / "tests").glob("*.cs")),
    )
    run(CHECKS / "Checks.exe", *(["--ci"] if ci else []))
    if (ASSETS / "cursors").is_dir():
        compile_exe(
            CHECKS / "CheckCursors.exe",
            "InspectMoonsteel",
            extra=[ROOT / "cursors/Check-Windows.cs"],
            cursor_test=True,
        )
        run(
            CHECKS / "CheckCursors.exe",
            winpath(ASSETS / "cursors"),
            winpath(CHECKS / "Moonsteel.png"),
        )


def preview():
    folder = BUILD / "preview"
    folder.mkdir(exist_ok=True)
    copies = {
        "START HERE.html": ROOT / "tools/preview.html",
        "Wisp.png": ROOT / "docs/Wisp.png",
        "Next.txt": ROOT / "docs/ROADMAP.md",
        "Credit.txt": ROOT / "NOTICE",
        "LICENSE": ROOT / "LICENSE",
        "Moonsteel.html": ASSETS / "cursors/Moonsteel.html",
        "Spellbook.html": ASSETS / "Spellbook.html",
    }
    (folder / "Privacy.txt").write_text(
        privacy_note(ROOT / "PRIVACY.md"), encoding="utf-8", newline="\n"
    )
    for name, source in copies.items():
        shutil.copyfile(source, folder / name)


def gallery_tests():
    run("node", ROOT / "tests/checkbook.cjs", ASSETS / "Spellbook.html", cwd=CHECKS)
    if (ASSETS / "cursors").is_dir():
        (ASSETS / "proof").mkdir(exist_ok=True)
        run("node", ROOT / "cursors/check-gallery.cjs", cwd=ASSETS / "cursors")
        preview()
        run("node", ROOT / "tests/preview.cjs")


def media(chapters):
    # Capture sample data in private bitmaps. There is no screen capture.
    cxx("reels", "spellbook/reels.cpp")
    compile_exe(
        BUILD / "Reel.exe", "WispDesktop.Reel", extra=[ROOT / "spellbook/Reel.cs"]
    )
    ffmpeg = [
        "ffmpeg",
        "-nostdin",
        "-hide_banner",
        "-loglevel",
        "error",
        "-f",
        "rawvideo",
        "-pix_fmt",
        "bgra",
        "-s",
        "672x672",
    ]
    for name in chapters or CHAPTERS:
        clip = CHAPTERS[name]
        renderer = BUILD / ("reels" if clip in (0, 1, 2, 4, 5) else "Reel.exe")
        print("Rendering", name, flush=True)
        video, image = BUILD / (name + ".webm"), BUILD / (name + ".webp")
        with subprocess.Popen(
            [renderer, str(clip)], cwd=ASSETS, stdout=subprocess.PIPE
        ) as player:
            try:
                run(
                    *ffmpeg,
                    "-framerate",
                    "60",
                    "-i",
                    "pipe:0",
                    "-an",
                    "-threads",
                    "3",
                    "-c:v",
                    "libvpx-vp9",
                    "-pix_fmt",
                    "yuv420p",
                    "-row-mt",
                    "1",
                    "-deadline",
                    "good",
                    "-cpu-used",
                    "4",
                    "-crf",
                    "17",
                    "-b:v",
                    "0",
                    "-y",
                    video,
                    stdin=player.stdout,
                )
            finally:
                player.stdout.close()
            if player.wait():
                raise SystemExit("Preview renderer failed for " + name)
        still = ASSETS / f"still{clip}.bgra"
        run(
            *ffmpeg,
            "-i",
            still,
            "-frames:v",
            "1",
            "-c:v",
            "libwebp",
            "-lossless",
            "1",
            "-y",
            image,
        )
        for result in (video, image):
            result.replace(ROOT / "docs/media" / result.name)
        still.unlink()
    book()


def demo():
    """Produce an illustrative session without capturing any desktop pixels or input."""
    exe = BUILD / "Performance.exe"
    compile_exe(
        exe, "WispDesktop.Performance", extra=[ROOT / "spellbook/Performance.cs"]
    )
    with TemporaryDirectory(dir=CHECKS) as scratch:
        work = Path(scratch)
        movie, audio = work / "film.mp4", work / "performance.pcm"
        name = "Wisp in motion.mp4"
        ff = ["ffmpeg", "-nostdin", "-loglevel", "error"]
        with subprocess.Popen([exe], cwd=work, stdout=subprocess.PIPE) as renderer:
            try:
                run(
                    *ff,
                    "-f",
                    "rawvideo",
                    "-s",
                    "1280x720",
                    "-pix_fmt",
                    "bgra",
                    "-framerate",
                    "50",
                    "-i",
                    "pipe:0",
                    "-an",
                    "-c:v",
                    "libx264",
                    "-preset",
                    "veryfast",
                    "-threads",
                    "4",
                    "-pix_fmt",
                    "yuv420p",
                    "-crf",
                    "16",
                    movie,
                    stdin=renderer.stdout,
                )
            finally:
                renderer.stdout.close()
            if renderer.wait() or audio.stat().st_size != 20 * 24000 * 4:
                raise ValueError("Incomplete demo")
        run(
            *ff,
            "-i",
            movie,
            "-f",
            "s16le",
            "-ar",
            "24000",
            "-ac",
            "2",
            "-i",
            audio,
            "-c:v",
            "copy",
            "-c:a",
            "aac",
            "-b:a",
            "128k",
            "-map_metadata",
            "-1",
            "-movflags",
            "+faststart",
            work / name,
        )
        (work / name).replace(CHECKS / name)
        print(CHECKS / name)


def main():
    if not __debug__:
        raise SystemExit("Disable Python optimization so assertions run.")
    parser = ArgumentParser(description=__doc__)
    parser.add_argument(
        "step",
        choices=(
            "art",
            "book",
            "cursors",
            "build",
            "test",
            "galleries",
            "demo",
            "preview",
            "refresh-media",
            "pack",
            "all",
        ),
    )
    parser.add_argument(
        "--ci", action="store_true", help="Only exercise synthetic desktop fixtures."
    )
    parser.add_argument(
        "--chapters", nargs="+", choices=CHAPTERS, help="Only replace these previews."
    )
    args = parser.parse_args()
    if args.chapters and args.step != "refresh-media":
        parser.error("--chapters belongs to refresh-media")
    for dest in (ASSETS, APP, CHECKS):
        dest.mkdir(parents=True, exist_ok=True)
    if args.step in ("art", "all"):
        art()
    if args.step == "book":
        book()
    if args.step in ("cursors", "all"):
        cursors()
    if args.step in ("build", "all"):
        build()
    if args.step in ("test", "all"):
        test(args.ci)
    if args.step == "demo":
        demo()
    if args.step == "galleries":
        gallery_tests()
    if args.step == "refresh-media":
        media(args.chapters)
    if args.step in ("preview", "all"):
        preview()
    if args.step in ("pack", "all"):
        from package import pack

        pack(ROOT, BUILD)


if __name__ == "__main__":
    main()

# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Build Wisp on WSL, or prepare the art on Linux and compile natively on Windows.

Run "python tools/build.py --help" for individual stages. Only the explicit
refresh-labels and refresh-media targets change tracked assets. All other output is under .build.
"""

import os
import shutil
import subprocess
import sys
from argparse import ArgumentParser
from hashlib import sha256
from pathlib import Path
from tempfile import TemporaryDirectory

from icon import render
from theme_catalog import catalog, write_registry
from package import THEME_BANKS, art_groups, privacy_note, receipt_paths, record, require, source_files

ROOT = Path(__file__).resolve().parent.parent
BUILD = ROOT / ".build"
ASSETS = BUILD / "assets"
APP = BUILD / "app"
CHECKS = BUILD / "tests"
sys.path.insert(0, str(ROOT / "spellbook"))
sys.path.insert(0, str(ROOT / "art"))
from theme_sound import build_bank  # noqa: E402
from media import SCENES, browser_themes, export  # noqa: E402
from standalone import assemble  # noqa: E402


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


def visuals(assets):
    cxx("forge", "art/forge.cpp")
    cxx("continuity", "art/continuity.cpp")
    env = os.environ.copy()
    env.setdefault("OMP_NUM_THREADS", "4")
    run(BUILD / "forge", cwd=assets, env=env)
    run(BUILD / "continuity", cwd=assets)
    run(sys.executable, "-B", ROOT / "art/verify.py", "verify", cwd=assets)
    render(assets / "Wisp.ico")


def art():
    run(sys.executable, "-B", ROOT / "art/theme_sound.py")
    visuals(ASSETS)
    record(ROOT, BUILD, "art")
    book()


def book():
    assemble(ASSETS / "Spellbook.html")
    record(ROOT, BUILD, "book")


def cursors():
    # Generate into a new, empty folder. Never point the generator at a live scheme.
    with TemporaryDirectory(dir=BUILD) as tmp:
        run(sys.executable, "-B", "cursors/pointers.py", tmp)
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


def compile_exe(out, entry, *, extra=(), windowed=False, cursor_test=False, assets=ASSETS):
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
        registry = BUILD / "Themes.g.cs"
        designs = catalog()
        write_registry(registry, designs)
        files.append(registry)
        sources = source_files(ROOT)
        args += [
            "/r:System.Windows.Forms.dll",
            "/win32icon:" + winpath(assets / "Wisp.ico"),
            "/resource:" + winpath(assets / "lumen.wfx") + ",Wisp.Everyday",
            *(
                "/resource:" + winpath(assets / (theme + ".wav")) + ",Wisp." + theme
                for theme in THEME_BANKS
            ),
            *(
                "/resource:" + winpath(card) + ",Wisp.Cards." + design.key
                for design in designs if (card := design.card(sources)) is not None
            ),
        ]
        for name in ("UIAutomationClient", "UIAutomationTypes", "WindowsBase"):
            args.append("/r:" + wpf + "\\" + name + ".dll")
        if entry == "WispDesktop.Checks":
            args.append("/r:" + wpf + "\\UIAutomationProvider.dll")
        # Build only reviewed source entries, including the individual theme folders.
        files.extend(
            path for name, path in sources.items()
            if name.startswith("src/") and name.endswith(".cs")
        )
    files.extend(extra)
    run(csc, *args, *map(winpath, files))


def studio():
    """Recompile every design, reusing only verified artwork and audio."""
    out = BUILD / "studio"
    assets = out / "assets"
    assets.mkdir(parents=True, exist_ok=True)
    designs = {"audio-" + t.key: t for t in catalog()}
    pending = {}
    for group in art_groups():
        try:
            require(ROOT, out, group)
        except (ValueError, OSError):
            pending[group] = [p for p in receipt_paths(ROOT, out, group) if p.parent == assets]

    if pending:
        # Release assets may seed Studio. Studio never signs off a release step.
        try:
            require(ROOT, BUILD, "art")
            seed = True
        except (ValueError, OSError):
            seed = False
        with TemporaryDirectory(dir=out) as tmp:
            scratch = Path(tmp)
            for group, files in pending.items():
                if seed:
                    for path in files:
                        shutil.copyfile(ASSETS / path.name, scratch / path.name)
                elif group == "visuals":
                    visuals(scratch)
                else:
                    build_bank(designs[group], scratch / files[0].name)
                for path in files:
                    (scratch / path.name).replace(path)
                record(ROOT, out, group)
    print("Studio assets updated:", ", ".join(pending) or "none")
    compile_exe(out / "ThemeStudio.exe", "WispDesktop.ThemeStudio",
                extra=[ROOT / "tools/ThemeStudio.cs"], windowed=True, assets=assets)
    print("Practice only. Open .build/studio/ThemeStudio.exe")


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
    run(sys.executable, "-B", ROOT / "tests/theme_catalog_check.py")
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
        "Wisp.png": ROOT / "docs/showcase/Wisp.png",
        "Next.txt": ROOT / "docs/ROADMAP.md",
        "Credit.txt": ROOT / "NOTICE",
        "LICENSE": ROOT / "LICENSE",
        "Moonsteel.html": ASSETS / "cursors/Moonsteel.html",
        "Spellbook.html": ASSETS / "Spellbook.html",
    }
    for theme in browser_themes():
        name = theme + "-card.jpg"
        copies[name] = ROOT / "docs/play/images" / name
    (folder / "Privacy.txt").write_text(
        privacy_note(ROOT / "PRIVACY.md"), encoding="utf-8", newline="\n"
    )
    for name, source in copies.items():
        shutil.copyfile(source, folder / name)


def gallery_tests():
    run("node", ROOT / "tests/checkbook.cjs")
    if (ASSETS / "cursors").is_dir():
        (ASSETS / "proof").mkdir(exist_ok=True)
        run("node", ROOT / "cursors/check-gallery.cjs", cwd=ASSETS / "cursors")
        preview()
        run("node", ROOT / "tests/preview.cjs")


def render_previews():
    require(ROOT, BUILD, "art")
    compile_exe(
        BUILD / "WebRender.exe", "WispDesktop.WebRender", extra=[ROOT / "spellbook/WebRender.cs"]
    )
    run("node", ROOT / "tests/parity.cjs")


def demo():
    """Render one matched study per theme using only simulated input."""
    require(ROOT, BUILD, "art")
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
                    "1920x1080",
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
                    "fast",
                    "-threads",
                    "4",
                    "-pix_fmt",
                    "yuv420p",
                    "-crf",
                    "17",
                    movie,
                    stdin=renderer.stdout,
                )
            finally:
                renderer.stdout.close()
            if renderer.wait() or audio.stat().st_size != len(THEME_BANKS) * 6 * 24000 * 4:
                raise ValueError("Incomplete demo")
        # The film uses the quiet desktop mix. Apply one gain across all themes and leave headroom.
        peak = max(map(abs, memoryview(audio.read_bytes()).cast("h")))
        if not peak:
            raise ValueError("Empty soundtrack")
        gain = min(10, 19000 / peak)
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
            "-af",
            f"volume={gain}",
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
            "profile",
            "studio",
            "galleries",
            "demo",
            "preview",
            "compare",
            "refresh-labels",
            "refresh-media",
            "pack",
            "all",
        ),
    )
    parser.add_argument(
        "--ci", action="store_true", help="Only exercise synthetic desktop fixtures."
    )
    parser.add_argument(
        "--chapters", nargs="+", choices=SCENES, help="Only replace these previews."
    )
    parser.add_argument(
        "--theme", choices=browser_themes(), help="Refresh one theme."
    )
    args = parser.parse_args()
    if (args.chapters or args.theme) and args.step != "refresh-media":
        parser.error("--chapters and --theme belong to refresh-media")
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
    if args.step == "studio":
        studio()
    if args.step == "profile":
        tool = CHECKS / "FrameTimes.exe"
        compile_exe(
            tool, "WispDesktop.FrameTimes", extra=[ROOT / "tests/FrameTimes.cs"]
        )
        run(tool)
    if args.step == "demo":
        demo()
    if args.step == "galleries":
        gallery_tests()
    if args.step in ("compare", "refresh-labels", "refresh-media"):
        render_previews()
    if args.step == "refresh-labels":
        export(labels_only=True)
        book()
    if args.step == "refresh-media":
        export(args.theme, args.chapters)
        if not args.chapters:
            env = {**os.environ, "WISP_THEME": args.theme or ""}
            run("node", "spellbook/drawing.cjs", "plates", env=env)
        book()
    if args.step in ("preview", "all"):
        preview()
    if args.step in ("pack", "all"):
        from package import pack

        pack(ROOT, BUILD)


if __name__ == "__main__":
    main()

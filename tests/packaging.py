# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Verify stale inputs with a private throwaway tree and no real binaries."""

import os
import re
import sys
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZipFile

PROJECT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(PROJECT / "tools"))
from package import (  # noqa: E402
    CURSORS, THEME_BANKS, art_groups, pack, receipt_paths, record, require, source_files, version_of,
)


def reject(root, output, name, original):
    name.write_bytes(original + b"\nchanged\n")
    try:
        pack(root, output)
    except ValueError as problem:
        assert "Stale" in str(problem), problem
    else:
        raise AssertionError(f"Accepted stale file {name.name}")
    finally:
        name.write_bytes(original)


def check_sources(root):
    def refused():
        try:
            source_files(root)
        except ValueError:
            return
        raise AssertionError("Invalid source tree was accepted")

    new = root / "src/Extra.cs"
    new.write_bytes(b"// unlisted source")
    refused()
    new.unlink()
    file = root / "NOTICE"
    stored = file.rename(root / "moved.txt")
    refused()
    file.mkdir()
    refused()
    file.rmdir()
    if os.name != "nt":
        # A developer-mode permission can be needed to create links on Windows.
        file.symlink_to(stored)
        refused()
        file.unlink()
        original = root / "docs/play/images"
        saved = original.rename(root / "moved-images")
        original.symlink_to(saved, target_is_directory=True)
        stored.rename(file)
        refused()
        original.unlink()
        saved.rename(original)
    else:
        stored.rename(file)
    source_files(root)
    print("Manifest accepted only listed regular sources in their original folders.")


def check_studio(root, output):
    # Group receipts only authorize retries inside Studio. Packaging needs all of art.
    studio = output / "studio"
    assets = studio / "assets"
    assets.mkdir(parents=True)
    groups = art_groups()
    for group in groups:
        for file in receipt_paths(root, studio, group):
            if file.parent == assets:
                file.write_bytes(b"studio fixture")
        record(root, studio, group)
    require(root, studio, *groups)
    try:
        require(root, studio, "art")
    except ValueError:
        pass
    else:
        raise AssertionError("Studio receipts authorized a release")
    key = THEME_BANKS[-1]
    voice = {"audio-" + key}
    altered = [
        (root / "src/Themes" / key / "sound.py", voice),
        (assets / (key + ".wav"), voice),
        (root / "art/theme_sound.py", set(groups) - {"visuals"}),
        (assets / "lumen.wfx", {"visuals"}),
        (root / "tools/icon.py", {"visuals"}),
        (root / "src/Themes" / key / "Design.cs", set()),
    ]
    for path, wanted in altered:
        original = path.read_bytes()
        try:
            path.write_bytes(original + b"\n")
            stale = set()
            for group in groups:
                try:
                    require(root, studio, group)
                except ValueError:
                    stale.add(group)
            assert stale == wanted, (path, stale, wanted)
        finally:
            path.write_bytes(original)
    require(root, output, "art")
    print("Studio isolated per-theme edits, shared sources and damaged outputs.")


def check_version_labels(source, version):
    """The same preview version must appear in Windows and both portable guides."""
    labels = {
        "src/App/Program.cs": [
            f'[assembly:AssemblyVersion("{version}.0")]',
            f'[assembly:AssemblyFileVersion("{version}.0")]',
        ],
        "src/Wisp.manifest": [f'<assemblyIdentity version="{version}.0"'],
        "docs/index.html": [f'<meta name="version" content="{version}">'],
        "docs/START HERE.txt": [f"{version} preview"],
        "tools/preview.html": [f"Wisp {version} preview"],
    }
    for name, expected in labels.items():
        body = source[name].read_text(encoding="utf-8")
        for label in expected:
            if label not in body:
                raise ValueError(f"{name}: expected the release version {version}")
    print(f"Windows, browser and guide versions match {version}.")


def check(root):
    output = root / ".build"
    for name, file in source_files(PROJECT).items():
        dest = root / name
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_bytes(file.read_bytes())
    check_sources(root)
    source = source_files(root)
    version = version_of(source)
    check_version_labels(source, version)
    for name in [
        "app/Wisp.exe",
        "app/Spellbook.html",
        "assets/Spellbook.html",
        "assets/Wisp.ico",
        "assets/lumen.wfx",
        *("assets/" + name + ".wav" for name in THEME_BANKS),
        *("assets/cursors/" + c for c in (*CURSORS, "Moonsteel.html")),
    ]:
        path = output / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(f'MZ test fixture. <meta name="version" content="{version}">'.encode())
    for stage in ("art", "book", "cursors", "build"):
        record(root, output, stage)
    check_studio(root, output)
    print("Disposable fixtures only. The following checksums do not identify release downloads.")
    pack(root, output)
    folder = output / "dist"
    with ZipFile(folder / f"Wisp-{version}-win-x64.zip") as z:
        note = z.read("Wisp/PRIVACY.md").decode()
        assert "](src/" not in note and "src/Input/Keyboard.cs" in note
        references = re.findall(r"`(src/[^`]+)`", note)
        original = source["PRIVACY.md"].read_text(encoding="utf-8")
        assert references == re.findall(r"\]\((src/[^)]+)\)", original)
        with ZipFile(folder / f"Wisp-{version}-source.zip") as files:
            for ref in references:
                assert files.read(f"Wisp-{version}/{ref}") == source[ref].read_bytes()
        print(
            f"Verified {len(references)} portable guide references in the matching source archive."
        )
        assert not any("sha256" in key.lower() for key in z.namelist())
    with ZipFile(folder / f"Moonsteel-{version}-cursors.zip") as pointers:
        fire = [n for n in pointers.namelist() if n.startswith("Moonsteel/Wildfire/")]
        assert len(fire) == 17
        for name in fire:
            file = name.rsplit("/", 1)[1]
            assert "Moonsteel/" + file in pointers.namelist()
            assert pointers.read(name) == (output / "assets/cursors" / ("Wildfire-" + file)).read_bytes()
    checksums = (folder / "SHA256SUMS.txt").read_bytes()
    for changed in [
        root / "src/App/Tray.cs",
        output / "app/Wisp.exe",
        output / "assets/lumen.wfx",
        root / "docs/index.html",
        root / "docs/play/ink.js",
        root / "docs/play/themes/kaleidoscope.js",
        root / "docs/play/style.css",
        root / "spellbook/media.py",
        root / "spellbook/standalone.py",
        output / "assets/cursors/Arrow.ani",
        output / "assets/cursors/Kaleidoscope.cur",
        root / "cursors/pointers.py",
        root / "cursors/wildfire.py",
        output / "assets/cursors/Wildfire-Arrow.ani",
        root / "cursors/inspect_set.py",
        output / "assets/Spellbook.html",
        root / "tools/build.py",
        root / "docs/play/media/magic/mist-ink.js",
        root / "docs/play/media/glitch/letters.webm",
        output / "app/Spellbook.html",
        root / "art/sound.py",
        root / "art/theme_sound.py",
        *(output / "assets" / (name + ".wav") for name in THEME_BANKS),
        output / "assets/build.sha256",
    ]:
        reject(root, output, changed, changed.read_bytes())
        assert (folder / "SHA256SUMS.txt").read_bytes() == checksums
    print("All stale inputs rejected. Existing fixture archives unchanged.")


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Disable Python optimization to run checks.")
    with TemporaryDirectory() as tmp:
        check(Path(tmp).resolve())

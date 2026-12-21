# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Verify stale inputs with a private throwaway tree and no real binaries."""

import re
import sys
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZipFile

PROJECT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(PROJECT / "tools"))
from package import CURSORS, pack, record, source_files, version_of  # noqa: E402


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


def check(root):
    output = root / ".build"
    for name, file in source_files(PROJECT).items():
        dest = root / name
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_bytes(file.read_bytes())
    source = source_files(root)
    version = version_of(source)
    for name in [
        "app/Wisp.exe",
        "app/Spellbook.html",
        "assets/Spellbook.html",
        "assets/Wisp.ico",
        "assets/lumen.wfx",
        *("assets/cursors/" + c for c in (*CURSORS, "Moonsteel.html")),
    ]:
        path = output / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(("MZ test fixture. Field notes · " + version).encode())
    for stage in ("art", "book", "cursors", "build"):
        record(root, output, stage)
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
    checksums = (folder / "SHA256SUMS.txt").read_bytes()
    for changed in [
        root / "src/App/Tray.cs",
        output / "app/Wisp.exe",
        output / "assets/lumen.wfx",
        root / "docs/index.html",
        root / "docs/letter-magic.js",
        output / "assets/cursors/Arrow.ani",
        output / "assets/Spellbook.html",
        root / "tools/build.py",
        root / "docs/media/magic.js",
        output / "app/Spellbook.html",
        root / "art/sound.py",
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

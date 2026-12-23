# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Assemble allowlisted release files and check the bytes recovered from each archive."""

import re
import stat
from hashlib import sha256
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

from theme_catalog import catalog

THEME_BANKS = tuple(item.key for item in catalog())
# Optional Windows pointers have their own files and release cadence.
POINTERS = ("Magic", "Warlord", "Glitch", "Blossom", "Kaleidoscope")

SCHEME = [
    "Arrow.ani",
    "Help.cur",
    "AppStarting.ani",
    "Wait.ani",
    "Crosshair.cur",
    "IBeam.cur",
    "NWPen.cur",
    "No.cur",
    "SizeNS.cur",
    "SizeWE.cur",
    "SizeNWSE.cur",
    "SizeNESW.cur",
    "SizeAll.cur",
    "UpArrow.cur",
    "Hand.ani",
    "Pin.cur",
    "Person.cur",
]
CURSORS = [
    *SCHEME,
    *(name + ".cur" for name in POINTERS),
    *("Wildfire-" + name for name in SCHEME),
]


def source_files(root: Path):
    manifest = root / "tools/source-files.txt"
    names = manifest.read_text(encoding="utf-8").splitlines()
    if names != sorted(set(names)):
        raise ValueError("Keep tools/source-files.txt sorted without duplicates.")
    sources = {}
    verified_dirs = set()
    for name in names:
        file = root / name
        if (
            not re.fullmatch(r"[A-Za-z0-9_. /-]+", name)
            or ".." in name
            or file.relative_to(root).as_posix() != name
            or name.startswith((".git/", ".build/"))
            or file.suffix.lower()
            in {".exe", ".dll", ".lnk", ".ps1", ".tmp", ".pdb", ".key", ".env", ".zip"}
        ):
            raise ValueError(f"Unexpected source file: {name}")
        # A mounted Windows checkout makes repeated resolution of the same
        # parents expensive. Verify each directory once per manifest walk.
        parent = file.parent
        if parent not in verified_dirs:
            if parent.resolve() != parent:
                raise ValueError(f"Unexpected source directory: {name}")
            verified_dirs.add(parent)
        try:
            regular = stat.S_ISREG(file.lstat().st_mode)
        except FileNotFoundError:
            regular = False
        if not regular:
            raise ValueError(f"Expected a regular source file: {name}")
        sources[name] = file
    if not all(
        x in sources
        for x in (
            "LICENSE",
            "NOTICE",
            "src/App/Program.cs",
            "tools/source-files.txt",
            "tools/build.py",
            "tools/package.py",
            "tools/theme_catalog.py",
            "art/forge.cpp",
            "art/sound.py",
            "docs/play/catalog.js",
            "spellbook/standalone.py",
            "docs/index.html",
            "docs/play/app.js",
            "cursors/moonsteel.py",
            "cursors/pointers.py",
            "cursors/wildfire.py",
            "cursors/inspect_set.py",
        )
    ):
        raise ValueError("Incomplete source list.")
    catalog(root)
    for folder, pattern in (("src", "*.cs"), ("docs/play", "*"), ("tests", "*.cs")):
        for file in (root / folder).rglob(pattern):
            if file.is_file() and file.relative_to(root).as_posix() not in sources:
                raise ValueError(f"Missing in source manifest: {file.name}")
    return sources


# These local receipts catch stale build steps, including replacements with an
# old executable. They document a build, not an identity or trust signature.
def art_groups():
    return ("visuals", *("audio-" + key for key in THEME_BANKS))


def receipt_paths(root, build, stage):
    assets = build / "assets"
    if stage == "art":
        # One complete receipt travels from the Linux job to the Windows job.
        files = (path for group in art_groups() for path in receipt_paths(root, build, group))
        return list(dict.fromkeys(files))
    if stage == "visuals":
        return [
            root / "art/forge.cpp",
            root / "art/continuity.cpp",
            root / "art/verify.py",
            root / "tools/icon.py",
            assets / "Wisp.ico",
            assets / "lumen.wfx",
        ]
    if stage.startswith("audio-") and stage[6:] in THEME_BANKS:
        key = stage[6:]
        theme = root / "src/Themes" / key
        return [
            root / "art/sound.py",
            root / "art/theme_sound.py",
            root / "tools/theme_catalog.py",
            theme / "sound.py",
            theme / "theme.json",
            assets / (key + ".wav"),
        ]
    if stage == "book":
        return [
            root / "docs/index.html",
            root / "spellbook/media.py",
            root / "spellbook/standalone.py",
            *sorted(p for p in (root / "docs/play").rglob("*") if p.is_file()),
            assets / "Spellbook.html",
        ]
    if stage == "cursors":
        return [
            root / "cursors/moonsteel.py",
            root / "cursors/pointers.py",
            root / "cursors/wildfire.py",
            root / "cursors/inspect_set.py",
            root / "cursors/gallery.html.in",
            *(assets / "cursors" / name for name in (*CURSORS, "Moonsteel.html")),
        ]
    if stage == "build":
        return [
            *source_files(root).values(),
            assets / "art.sha256",
            assets / "book.sha256",
            build / "app/Wisp.exe",
            build / "app/Spellbook.html",
        ]
    raise ValueError("Unknown build stage")


def fingerprint(root, build, stage):
    files = [
        root / "tools/build.py",
        root / "tools/package.py",
        *receipt_paths(root, build, stage),
    ]
    stamp = sha256()
    for file in files:
        if file.is_symlink() or not file.is_file():
            raise ValueError(f"Missing release input for {stage}: {file.name}")
        identity = file.relative_to(root).as_posix().encode()
        stamp.update(identity + b"\0" + sha256(file.read_bytes()).digest())
    return stamp.hexdigest()


def record(root, build, stage):
    file = build / "assets" / (stage + ".sha256")
    file.write_text(
        fingerprint(root, build, stage) + "\n", encoding="ascii", newline="\n"
    )


def require(root, build, *stages):
    for stage in stages:
        file = build / "assets" / (stage + ".sha256")
        if (
            file.is_symlink()
            or not file.is_file()
            or file.read_text(encoding="ascii").strip()
            != fingerprint(root, build, stage)
        ):
            raise ValueError(
                f"Stale {stage} inputs or output. Run that step again before packing."
            )


def privacy_note(path):
    # In the desktop archive, show source references as paths into the
    # companion source ZIP. Keep all explanatory text and section headings.
    note = path.read_text(encoding="utf-8")
    note = re.sub(r"\[([^\]]+)\]\((src/[^)]+)\)", r"`\2`", note)
    if re.search(r"\]\((?!https://|#)", note):
        raise ValueError("Check portable privacy guide references.")
    return note + "\nSource paths above refer to the matching Wisp source ZIP.\n"


def write_zip(output, folder, files):
    expected = {}
    with ZipFile(output, "w") as z:
        for name, file in sorted(files.items()):
            if file.is_symlink() or not file.is_file():
                raise ValueError(f"Missing release input or link: {name}")
            entry = ZipInfo(f"{folder}/{name}", date_time=(1980, 1, 1, 0, 0, 0))
            entry.create_system = 3
            entry.external_attr = (stat.S_IFREG | 0o644) << 16
            data = file.read_bytes()
            if not data:
                raise ValueError(f"Empty release input: {name}")
            expected[entry.filename] = sha256(data).digest()
            z.writestr(entry, data, compress_type=ZIP_DEFLATED, compresslevel=9)
    with ZipFile(output) as z:
        if z.namelist() != list(expected) or any(
            sha256(z.read(k)).digest() != v for k, v in expected.items()
        ):
            raise ValueError(f"Archive verification failed: {output.name}")
    print(output.name, len(expected), "files verified")


def version_of(source):
    return re.search(
        r'AssemblyInformationalVersion\("(\d+\.\d+(?:\.\d+)?)"\)',
        source["src/App/Program.cs"].read_text(encoding="utf-8"),
    ).group(1)


def pack(root, build):
    require(root, build, "art", "book", "cursors", "build")
    source = source_files(root)
    legal = {k: source[k] for k in ("LICENSE", "NOTICE")}
    version = version_of(source)
    app = {
        "Wisp.exe": build / "app/Wisp.exe",
        "Spellbook.html": build / "app/Spellbook.html",
        "START HERE.txt": source["docs/START HERE.txt"],
        "PRIVACY.md": source["PRIVACY.md"],
        **legal,
    }
    if (
        app["Spellbook.html"].read_bytes()
        != (build / "assets/Spellbook.html").read_bytes()
    ):
        raise ValueError("Spellbook changed. Run the build step again.")
    if f'<meta name="version" content="{version}">' not in app["Spellbook.html"].read_text(
        encoding="utf-8"
    ):
        raise ValueError("Spellbook and application versions differ.")
    with app["Wisp.exe"].open("rb") as exe:
        if exe.read(2) != b"MZ":
            raise ValueError("Missing Windows application.")
    pointer = {
        name.replace("Wildfire-", "Wildfire/", 1): build / "assets/cursors" / name
        for name in (*CURSORS, "Moonsteel.html")
    }
    pointer.update({"READ ME.txt": source["cursors/READ ME.txt"], **legal})
    out = build / "dist"
    out.mkdir(exist_ok=True)
    expected = {
        f"Wisp-{version}-win-x64.zip",
        f"Moonsteel-{version}-cursors.zip",
        f"Wisp-{version}-source.zip",
        "SHA256SUMS.txt",
    }
    if any(
        f.name not in expected or f.is_symlink() or not f.is_file()
        for f in out.iterdir()
    ):
        raise ValueError(
            "Unexpected release files. Move the old dist folder aside first."
        )
    with TemporaryDirectory(dir=build) as tmp:
        folder = Path(tmp)
        app["PRIVACY.md"] = folder / "PRIVACY.md"
        app["PRIVACY.md"].write_text(
            privacy_note(source["PRIVACY.md"]), encoding="utf-8", newline="\n"
        )
        write_zip(folder / f"Wisp-{version}-win-x64.zip", "Wisp", app)
        write_zip(folder / f"Moonsteel-{version}-cursors.zip", "Moonsteel", pointer)
        write_zip(folder / f"Wisp-{version}-source.zip", f"Wisp-{version}", source)
        hashes = "".join(
            f"{sha256(file.read_bytes()).hexdigest()}  {file.name}\n"
            for file in sorted(folder.glob("*.zip"))
        )
        (folder / "SHA256SUMS.txt").write_text(hashes, encoding="ascii", newline="\n")
        require(root, build, "art", "book", "cursors", "build")
        print(hashes)
        for path in sorted(folder / name for name in expected):
            path.replace(out / path.name)

# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Verify stale inputs with a private throwaway tree and no real binaries."""

import os
import re
import sys
from pathlib import Path
from tempfile import TemporaryDirectory
from xml.etree import ElementTree as ET
from zipfile import ZipFile

PROJECT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(PROJECT / "tools"))
import msix  # noqa: E402
from audit import native_problems  # noqa: E402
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


def check_native_imports():
    """Use fictional declarations. No native library is loaded."""
    path = "src/App/Example.cs"
    approved = f"{path} example.dll Sample"
    declaration = '[DllImport("example.dll")]\ninternal static extern int Sample();'
    qualified = declaration.replace("DllImport", "System.Runtime.InteropServices.DllImport")
    assert not native_problems(approved, {path: declaration})
    assert not native_problems(approved, {path: qualified})
    assert not native_problems(approved, {path: declaration.replace("example.dll", "EXAMPLE.DLL")})
    for changed in (
        declaration.replace("Sample", "Other"),
        declaration.replace("example.dll", "other.dll"),
        declaration.replace('")', '", EntryPoint = "Other")'),
        declaration.replace("DllImport", "DllImportAttribute"),
        declaration + "\n" + declaration,
        declaration + '\n[LibraryImport("example.dll")] static partial int Other();',
        declaration + '\n[DllImport(Unknown)] static extern int Other();',
        "",
    ):
        assert native_problems(approved, {path: changed}), changed
    assert native_problems(approved, {"src/App/Moved.cs": declaration})
    print("Native declarations matched by file, library and function. Changes require review.")


def check_store(root, source, version):
    """Exercise the submission contract on any OS, without installing the app or SDK."""
    layout = root / ".build/store-fixture"
    layout.mkdir(parents=True)
    xml = msix.manifest(source, version + ".0")
    package = ET.fromstring(xml)
    assert package.find("{*}Identity").attrib == {
        "Name": "matt-d333.WispEffects",
        "Publisher": "CN=86919C66-42EB-43CC-B8C6-5A283E5FC900",
        "ProcessorArchitecture": "x64",
        "Version": version + ".0",
    }
    assert package.findtext("{*}Properties/{*}PublisherDisplayName") == "matt-d333"
    assert package.findtext("{*}Properties/{*}DisplayName") == "Wisp Effects"
    targets = package.findall("{*}Dependencies/{*}TargetDeviceFamily")
    assert len(targets) == 1 and targets[0].get("Name") == "Windows.Desktop"
    assert targets[0].get("MinVersion") == "10.0.22000.0"
    apps = package.findall("{*}Applications/{*}Application")
    assert len(apps) == 1 and apps[0].get("Executable") == "Wisp.exe"
    uap = "{http://schemas.microsoft.com/appx/manifest/uap/windows10/10}"
    assert apps[0].get(uap + "RuntimeBehavior") == "packagedClassicApp"
    assert apps[0].get(uap + "TrustLevel") == "mediumIL"
    assert not package.findall(".//{*}Extension")
    capabilities = package.findall("{*}Capabilities/*")
    assert len(capabilities) == 1 and capabilities[0].get("Name") == "runFullTrust"
    native = ET.parse(source["src/Wisp.manifest"]).find(".//{*}requestedExecutionLevel")
    assert native.get("level") == "asInvoker" and native.get("uiAccess") == "false"
    icons = dict(msix.assets())
    visual = apps[0].find("{*}VisualElements")
    assert visual.get("DisplayName") == "Wisp Effects"
    assert icons[visual.get("Square44x44Logo").replace("\\", "/")] == 44
    assert icons[visual.get("Square150x150Logo").replace("\\", "/")] == 150
    assert icons[package.findtext("{*}Properties/{*}Logo").replace("\\", "/")] == 50

    fixture = layout / "test.msix"
    with ZipFile(fixture, "w") as z:
        for name in ("Wisp.exe", "Spellbook.html", "PRIVACY.md", "LICENSE", "NOTICE",
                     "AppxManifest.xml", "resources.pri", *icons):
            file = layout / name
            file.parent.mkdir(exist_ok=True)
            file.write_text(xml if name == "AppxManifest.xml" else name, encoding="utf-8")
            z.write(file, name)
        z.writestr("AppxBlockMap.xml", "fixture")
        z.writestr("[Content_Types].xml", "fixture")
    portable = layout / "portable.zip"
    shared = ("Wisp.exe", "Spellbook.html", "PRIVACY.md", "LICENSE", "NOTICE")

    def write_portable(change=None):
        with ZipFile(portable, "w") as z:
            for name in shared:
                z.writestr("Wisp/" + name, "stale" if name == change else name)

    for change in shared:
        write_portable(change)
        try:
            msix.verify(fixture, layout, portable)
        except ValueError as error:
            assert str(error) == f"Portable ZIP and MSIX disagree on {change}"
            continue
        raise AssertionError(f"Accepted a stale portable file: {change}")
    write_portable()
    msix.verify(fixture, layout, portable)
    for change in ("Wisp.exe", "Wisp.preferences.txt"):
        if change == "Wisp.exe":
            (layout / change).write_bytes(b"stale")
        else:
            (layout / "Wisp.exe").write_bytes(b"Wisp.exe")
            with ZipFile(fixture, "a") as z:
                z.writestr(change, "user data")
        try:
            msix.verify(fixture, layout, portable)
        except ValueError:
            continue
        raise AssertionError(f"Accepted changed MSIX fixture: {change}")
    print("Store identity, permissions, icons, payload and portable ZIP parity passed.")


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
    check_native_imports()
    check_store(root, source, version)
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

# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Build a single unsigned Windows 11 x64 MSIX for Partner Center. No signing or deployment."""

import argparse
import hashlib
import os
import shutil
import subprocess
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
from tempfile import TemporaryDirectory
from xml.etree import ElementTree as ET
from zipfile import ZipFile

from icon import png
from package import privacy_note, require, source_files, version_of

ROOT = Path(__file__).resolve().parents[1]
BUILD = ROOT / ".build"
MANIFEST = "store/AppxManifest.xml.in"


def assets():
    # Use the tray star at each native pixel size so fine details simplify on small displays.
    for base, logical in (("Wisp", 44), ("Tile", 150), ("StoreLogo", 50)):
        for scale in (100, 125, 150, 200, 400):
            name = base if scale == 100 else f"{base}.scale-{scale}"
            yield f"Assets/{name}.png", (logical * scale + 50) // 100
    for size in (16, 20, 24, 32, 40, 44, 48, 64, 96, 256):
        for suffix in ("", "_altform-unplated", "_altform-lightunplated"):
            yield f"Assets/Wisp.targetsize-{size}{suffix}.png", size


def make_icons(folder):
    (folder / "Assets").mkdir()
    sizes = sorted({size for _, size in assets()}, reverse=True)
    with ProcessPoolExecutor(max_workers=4) as pool:
        rendered = dict(zip(sizes, pool.map(png, sizes)))
    for name, size in assets():
        (folder / name).write_bytes(rendered[size])


def run(tool, cwd, *arguments):
    def windows(value):
        if isinstance(value, Path) and os.name != "nt":
            return subprocess.check_output(["wslpath", "-w", str(value)], text=True).strip()
        return str(value)

    command = [str(tool), *map(windows, arguments)]
    result = subprocess.run(command, cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if result.returncode:
        data = result.stdout
        message = data.decode("utf-16le" if b"\0" in data[:128] else "utf-8", errors="replace")
        raise RuntimeError(f"{tool.name} {arguments[0]} failed\n{message.strip()}")


def index_icons(tool, work, layout):
    config = work / "icons.xml"
    run(tool, work, "createconfig", "/cf", config, "/dq", "en-GB")
    # All scales belong in this one package. No sidecar resource packages.
    xml = ET.parse(config)
    for tag in xml.findall("packaging"):
        xml.getroot().remove(tag)
    xml.write(config, encoding="utf-8", xml_declaration=True)
    manifest = layout / "AppxManifest.xml"
    index = work / "resources.pri"
    run(tool, work, "new", "/pr", layout, "/cf", config, "/mn", manifest, "/of", index)
    dump = work / "resources.xml"
    run(tool, work, "dump", "/if", index, "/of", dump, "/dt", "detailed")
    resources = ET.parse(dump).find(".//ResourceMap")
    identity = ET.parse(manifest).find("{*}Identity").get("Name")
    if resources is None or resources.get("name") != identity:
        raise ValueError("Unexpected package resource map.")
    paths = {v.text.replace("\\", "/") for v in resources.iter("Value")}
    if paths != {"AppxManifest.xml", *dict(assets())}:
        raise ValueError("The Windows resource index does not match the icon set.")
    index.replace(layout / index.name)


def verify(package, layout, portable):
    common = {"Wisp.exe", "Spellbook.html", "PRIVACY.md", "LICENSE", "NOTICE"}
    payload = common | {"AppxManifest.xml", "resources.pri", *dict(assets())}
    expected = payload | {"AppxBlockMap.xml", "[Content_Types].xml"}
    with ZipFile(package) as archive, ZipFile(portable) as app:
        names = archive.namelist()
        if len(names) != len(expected) or set(names) != expected:
            raise ValueError("Unexpected MSIX contents.")
        for name in sorted(payload):
            data = archive.read(name)
            if data != (layout / name).read_bytes():
                raise ValueError(f"Changed MSIX file: {name}")
            if name in common:
                entry = "Wisp/" + name
                if app.namelist().count(entry) != 1 or app.read(entry) != data:
                    raise ValueError(f"Portable ZIP and MSIX disagree on {name}")


def manifest(source, version):
    if len(version.split(".")) != 4 or not version.endswith(".0"):
        raise ValueError("Use a three-part Wisp version for Store submissions.")
    return source[MANIFEST].read_text(encoding="utf-8").replace("@VERSION@", version)


def pack(sdk):
    require(ROOT, BUILD, "art", "book", "build")
    source = source_files(ROOT)
    release = version_of(source)
    portable = BUILD / "dist" / f"Wisp-{release}-win-x64.zip"
    if not portable.is_file():
        raise ValueError("Run tools/build.py pack before building the MSIX.")
    version = release + ".0"
    output = BUILD / "msix" / f"WispEffects-{version}-x64.msix"
    with TemporaryDirectory(dir=BUILD) as temp:
        work = Path(temp)
        layout = work / "layout"
        layout.mkdir()
        (layout / "AppxManifest.xml").write_text(
            manifest(source, version), encoding="utf-8", newline="\n"
        )
        make_icons(layout)
        index_icons(sdk / "makepri.exe", work, layout)
        for name in ("LICENSE", "NOTICE"):
            shutil.copyfile(source[name], layout / name)
        (layout / "PRIVACY.md").write_text(
            privacy_note(source["PRIVACY.md"]), encoding="utf-8", newline="\n"
        )
        for name in ("Wisp.exe", "Spellbook.html"):
            shutil.copyfile(BUILD / "app" / name, layout / name)
        package = work / output.name
        run(sdk / "makeappx.exe", work, "pack", "/d", layout, "/p", package)
        verify(package, layout, portable)
        require(ROOT, BUILD, "art", "book", "build")
        output.parent.mkdir(exist_ok=True)
        package.replace(output)
    print("Verified unsigned Store upload:", output)
    print("SHA256", hashlib.sha256(output.read_bytes()).hexdigest())


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sdk", type=Path, required=True,
                        help="Windows SDK x64 directory with MakePri.exe and MakeAppx.exe")
    pack(parser.parse_args().sdk.resolve(strict=True))

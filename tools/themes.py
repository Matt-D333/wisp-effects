# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).

"""Start or register a source theme. No theme code runs here."""

import argparse
import json
import re
from pathlib import Path
from tempfile import TemporaryDirectory

from theme_catalog import KEY, ROOT, catalog, load


def location(root, key):
    if not KEY.fullmatch(key) or re.fullmatch(r"(?i:CON|PRN|AUX|NUL|COM\d|LPT\d)", key):
        raise ValueError("Use a short folder name like NightRain, starting with a capital letter.")
    parent = root / "src/Themes"
    for folder in parent.iterdir():
        if folder.name.lower() == key.lower() and folder.name != key:
            raise ValueError(f"Use the exact spelling {folder.name}")
    return parent / key


def sync(root, key, *, unlist=False):
    """Never add arbitrary files from the working directory to a source release."""
    folder = location(root, key)
    path = root / "tools/source-files.txt"
    before = path.read_text(encoding="utf-8").splitlines()
    prefix = f"src/Themes/{key}/"
    names = [line for line in before if not line.startswith(prefix)]
    if unlist:
        if folder.exists() or folder.is_symlink() or len(before) == len(names):
            raise ValueError("Move the theme folder out of src/Themes before unlisting it.")
    else:
        load(folder)
        for source in folder.iterdir():
            if source.name == "__pycache__" and source.is_dir() and not source.is_symlink():
                continue
            if (not re.fullmatch(r"(?:theme\.json|sound\.py|card\.jpg|[A-Za-z][A-Za-z0-9_]*\.cs)", source.name)
                    or source.is_symlink() or not source.is_file()):
                raise ValueError(f"Unexpected theme file {source.name}. Keep drafts outside the folder.")
            names.append(prefix + source.name)
    if len(names) != len({line.lower() for line in names}):
        raise ValueError("Duplicate source names, ignoring case")
    names.sort()
    catalog(root, entries=names)
    if names != before:
        with TemporaryDirectory(dir=path.parent) as temp:
            new = Path(temp) / "source-files.txt"
            new.write_text("\n".join(names) + "\n", encoding="utf-8", newline="\n")
            new.replace(path)


def new(root, key):
    dest = location(root, key)
    if dest.exists() or dest.is_symlink():
        raise ValueError("This folder already exists. Use sync after editing it.")
    designs = catalog(root)
    order = min(designs[-1].order + 10, 9999)
    seed = sum((i + 1) * ord(letter) for i, letter in enumerate(key))
    settings = {"version": 1, "order": order, "seed": seed}
    with TemporaryDirectory(dir=dest.parent) as directory:
        folder = Path(directory) / key
        folder.mkdir()
        for file in ("Design.cs", "sound.py"):
            template = (root / "tools/starter" / (file + ".in")).read_text(encoding="utf-8")
            (folder / file).write_text(template.replace("NEW_THEME", key), encoding="utf-8", newline="\n")
        (folder / "theme.json").write_text(json.dumps(settings, indent=2) + "\n", encoding="utf-8")
        load(folder)
        folder.rename(dest)
    sync(root, key)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="action", required=True)
    commands.add_parser("list", help="show the build order")
    for action, help_text in (
        ("new", "make a runnable starter in a new folder"),
        ("sync", "list the files in one theme folder after adding or renaming files"),
        ("unlist", "remove an absent theme from the manifest without deleting files"),
    ):
        commands.add_parser(action, help=help_text).add_argument("key")
    args = parser.parse_args()
    try:
        if args.action == "new":
            new(ROOT, args.key)
        elif args.action != "list":
            sync(ROOT, args.key, unlist=args.action == "unlist")
        for item in catalog():
            print(f"{item.order:>4}  src/Themes/{item.key}/")
    except (OSError, ValueError) as exc:
        parser.error(str(exc))


if __name__ == "__main__":
    main()

# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Read the build-time theme catalogue without evaluating any theme code."""

import json
import re
from dataclasses import dataclass
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
KEY = re.compile(r"[A-Z][A-Za-z0-9]{1,30}")


@dataclass(frozen=True)
class Design:
    folder: Path
    order: int
    seed: int

    @property
    def key(self):
        return self.folder.name

    def card(self, sources):
        """Use a listed background, or just draw the real charge effect in the tile."""
        return sources.get(f"src/Themes/{self.key}/card.jpg",
                           sources.get(f"docs/play/images/{self.key.lower()}-card.jpg"))


def _unique(fields):
    if len(fields) != len(dict(fields)):
        raise ValueError("Duplicate theme property")
    return dict(fields)


def valid_key(name):
    # Exclude reserved Windows device names even when working on Linux.
    return bool(KEY.fullmatch(name) and not re.fullmatch(r"(?i:CON|PRN|AUX|NUL|COM\d|LPT\d)", name))


def load(folder):
    """A theme's identity is its folder name, independent of the Studio display order."""
    if not valid_key(folder.name) or folder.is_symlink() or not folder.is_dir():
        raise ValueError(f"Invalid theme folder {folder.name}")
    for name in ("theme.json", "Design.cs", "sound.py"):
        file = folder / name
        if file.is_symlink() or not file.is_file():
            raise ValueError(f"Missing regular file {folder.name}/{name}")
    config = json.loads((folder / "theme.json").read_text(encoding="utf-8"), object_pairs_hook=_unique)
    if (not isinstance(config, dict) or set(config) != {"version", "order", "seed"}
            or any(type(number) is not int for number in config.values())
            or config["version"] != 1 or not 0 <= config["order"] <= 9999
            or not 0 <= config["seed"] <= 2147483647):
        raise ValueError(f"Check version, order and sound seed in {folder.name}/theme.json")
    return Design(folder, config["order"], config["seed"])


def catalog(root=ROOT, *, entries=None):
    # Only source-listed designs get into a build. A file copied next to Wisp.exe
    # can never register a renderer, and an untracked directory is not executed.
    source = entries if entries is not None else (
        root / "tools/source-files.txt"
    ).read_text(encoding="utf-8").splitlines()
    names = set(source)
    registered = []
    for line in source:
        if not re.fullmatch(r"src/Themes/[^/]+/theme\.json", line):
            continue
        theme = load((root / line).parent)
        for file in ("Design.cs", "sound.py"):
            if f"src/Themes/{theme.key}/{file}" not in names:
                raise ValueError(f"Unlisted source {theme.key}/{file}")
        registered.append(theme)
    if not registered or len(set(t.key.lower() for t in registered)) != len(registered):
        raise ValueError("Use unique, case-insensitive theme names")
    return tuple(sorted(registered, key=lambda item: (item.order, item.key)))


def write_registry(target, designs):
    # Names are validated identifiers. No author-supplied C# expressions in metadata.
    names = ", ".join(t.key for t in designs)
    entries = "\n".join(f"            new {t.key}Design().Describe()," for t in designs)
    target.write_text(f"""// Generated in the build directory. See tools/theme_catalog.py.
namespace WispDesktop
{{
    internal enum ThemeId {{ {names} }}
    internal static class RegisteredThemes
    {{
        internal static readonly Theme[] All = {{
{entries}
        }};
    }}
}}
""", encoding="utf-8", newline="\n")

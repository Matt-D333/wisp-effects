# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).

"""Exercise the creator commands without running a theme or opening a window."""

import json
import shutil
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

PROJECT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(PROJECT / "tools"))
from theme_catalog import catalog, write_registry  # noqa: E402
from themes import check as check_files, new, sync  # noqa: E402


def check(root):
    (root / "tools").mkdir()
    shutil.copytree(PROJECT / "tools/starter", root / "tools/starter")
    manifest = root / "tools/source-files.txt"
    manifest.write_text("LICENSE\n", encoding="utf-8")
    base = root / "src/Themes"
    base.mkdir(parents=True)
    first = catalog()[0]
    shutil.copytree(first.folder, base / first.key, ignore=shutil.ignore_patterns("__pycache__"))
    sync(root, first.key)
    before = manifest.read_bytes()

    def refused(fn, *args, **kw):
        old = manifest.read_bytes()
        try:
            fn(*args, **kw)
        except ValueError:
            if old != manifest.read_bytes():
                raise AssertionError("Manifest changed after rejection")
        else:
            raise AssertionError(f"Expected a refusal from {fn.__name__} for {args}")

    new(root, "TestTide42")
    check_files(root)
    check_files(root, "TestTide42")
    refused(check_files, root, "Missing")
    theme = base / "TestTide42"
    design = theme / "Design.cs"
    if "class TestTide42Design" not in design.read_text(encoding="utf-8"):
        raise AssertionError("Starter does not implement its registered ID")
    for invalid in ("../Sibling", "lowercase", "A-B", "NUL", "TestTide42", "Testtide42"):
        refused(new, root, invalid)
    extra = theme / "Sketch.bmp"
    extra.write_text("draft", encoding="utf-8")
    refused(sync, root, "TestTide42")
    refused(check_files, root)
    extra.rename(theme / "Brush.cs")
    (theme / "Brush.cs").write_text("// Additional artwork", encoding="utf-8")
    refused(check_files, root, "TestTide42")
    sync(root, "TestTide42")
    check_files(root)
    brush = theme / "Brush.cs"
    brush.rename(root / brush.name)
    refused(check_files, root)
    (root / brush.name).rename(brush)
    if "src/Themes/TestTide42/Brush.cs" not in manifest.read_text(encoding="utf-8"):
        raise AssertionError("sync missed an additional file")
    config = theme / "theme.json"
    good = config.read_text(encoding="utf-8")
    for malformed in ('{"order":10,"seed":1,"seed":2,"version":1}', "[]", "null"):
        config.write_text(malformed, encoding="utf-8")
        refused(sync, root, "TestTide42")
    for field, value in [("version", 2), ("order", -1), ("order", True), ("seed", 1.5), ("path", "abc")]:
        config.write_text(json.dumps({**json.loads(good), field: value}), encoding="utf-8")
        refused(sync, root, "TestTide42")
    config.write_text(good, encoding="utf-8")
    (theme / "sound.py").write_text("raise AssertionError('No code during discovery')", encoding="utf-8")
    check_files(root)
    # A copied theme can be prepared and reviewed before registration.
    shutil.copytree(theme, base / "Unregistered")
    refused(check_files, root)
    check_files(root, "TestTide42")
    (base / "Unregistered").rename(root / "Unregistered")
    registry = root / "registered.cs"
    write_registry(registry, catalog(root))
    data = registry.read_text(encoding="utf-8")
    if data.count("new TestTide42Design().Describe()") != 1:
        raise AssertionError("Wrong number of registrations")
    refused(sync, root, "TestTide42", unlist=True)
    theme.rename(root / theme.name)
    sync(root, "TestTide42", unlist=True)
    if manifest.read_bytes() != before or [item.key for item in catalog(root)] != [first.key]:
        raise AssertionError("Removing one theme changed another")
    check_files(root)
    print("Theme starter, discovery, registration, file changes, removal and invalid cases passed.")


if __name__ == "__main__":
    check_files(PROJECT)
    with TemporaryDirectory() as scratch:
        check(Path(scratch))

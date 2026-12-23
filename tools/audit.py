# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""Review boundaries of a source snapshot. The checks are tripwires, not a security guarantee."""

import re
import subprocess
import sys
from pathlib import Path
from urllib.parse import unquote

from package import source_files

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "spellbook"))
from standalone import audio_payload  # noqa: E402

SECRET = re.compile(
    r"-----BEGIN [\w ]*PRIVATE KEY-----|\bgh[pousr]_[A-Za-z0-9]{32,}"
    r"|\bgithub_pat_[A-Za-z0-9_]{50,}|\bsk-(?:proj-)?[A-Za-z0-9_-]{32,}"
    r"|(?i:\b[a-z]:[\\/]users[\\/][^\\/\s]+[\\/]|/home/[a-z0-9._-]+/|/mnt/[a-z]/users/)"
    r"|[\w.+-]+@[\w-]+(?:\.[\w-]+)*\.[a-zA-Z]{2,}\b"
)
APP_REVIEW = re.compile(
    r"\b(?:System\.Net|WebClient|HttpClient|TcpClient|UdpClient|OpenClipboard|Clipboard|"
    r"SetWindowsHookEx|SendInput|GetKeyboardState|ToUnicodeEx|GetWindowText|"
    r"GetText|ReadProcessMemory|CopyFromScreen|BitBlt|RegistryKey|ProcessStartInfo\.Arguments)\b",
)
DLLS = {
    "kernel32.dll",
    "user32.dll",
    "shcore.dll",
    "gdi32.dll",
    "psapi.dll",
    "shell32.dll",
}


def has_credit(name, text):
    """Accept the project's comment styles only at the start of a source file."""
    if text.startswith("#!") or text.startswith("<!doctype html>"):
        text = text.partition("\n")[2]
    credit = "Wisp by @Matt-D333"
    licence = "SPDX-License-Identifier: GPL-3.0-only"
    if name.endswith((".html", ".html.in")):
        return text.startswith(f"<!-- {credit}. {licence} -->\n")
    if name.endswith(".css"):
        return text.startswith(f"/* {credit}. {licence} */\n")
    if name.endswith((".cs", ".cpp", ".js", ".cjs", ".py")):
        prefix = "#" if name.endswith(".py") else "//"
        return text.startswith((
            f"{prefix} {credit}. {licence}\n",
            f"{prefix} {credit}\n{prefix} {licence}\n",
        ))
    return True


def check():
    sources = source_files(ROOT)
    problems = []
    creator = "mattd333"
    support = f"https://ko-fi.com/{creator}"
    project = "https://github.com/Matt-D333/wisp-effects"
    # Only allow the public Windows asset linked by the project page.
    # The demo can be ahead of the download while a draft is tested.
    release = re.findall(
        re.escape(project) + r'/releases/download/v(\d+\.\d+\.\d+)/Wisp-\1-win-x64\.zip"',
        sources["README.md"].read_text(encoding="utf-8"),
    )
    if len(release) != 1:
        problems.append("README.md: expected one Windows download with a matching version and tag")
    version = release[0] if release else ""
    download = f"{project}/releases/download/v{version}/Wisp-{version}-win-x64.zip"
    funding = sources.get(".github/FUNDING.yml")
    if not funding or funding.read_text(encoding="utf-8").strip() != f"ko_fi: {creator}":
        problems.append("GitHub sponsorship must point to the same creator as the demo")
    if (ROOT / ".git").exists():
        index = (
            subprocess.check_output(["git", "ls-files", "-z"], cwd=ROOT)
            .decode()
            .split("\0")
        )
        if len(index) > 1:
            for item in sorted(set(index[:-1]) ^ set(sources)):
                problems.append(f"Git/source manifest mismatch: {item}")
    for name, path in sources.items():
        if name.startswith("docs/play/media/") and name.endswith(".js"):
            audio_payload(path)
            continue
        if path.suffix in {".jpg", ".png", ".webp", ".webm", ".wav"}:
            prefix = {
                ".jpg": b"\xff\xd8\xff",
                ".png": b"\x89PNG",
                ".webp": b"RIFF",
                ".wav": b"RIFF",
                ".webm": b"\x1a\x45\xdf\xa3",
            }[path.suffix]
            if not path.read_bytes().startswith(prefix):
                problems.append(f"{name}: invalid media header")
            continue
        text = path.read_text(encoding="utf-8")
        if not has_credit(name, text):
            problems.append(f"{name}: missing Wisp credit or SPDX licence header")
        if SECRET.search(text):
            problems.append(f"{name}: review possible private path or credential")
        if name.startswith("src/") and name.endswith(".cs"):
            if APP_REVIEW.search(text):
                problems.append(f"{name}: review new application capability")
            for dll in re.findall(r'DllImport\("([^"]+)"', text):
                if dll.lower() == "hid.dll" and name == "src/Input/Mouse.cs":
                    continue
                if dll.lower() == "winmm.dll" and name == "src/Sound/WaveOutput.cs":
                    continue
                if dll.lower() not in DLLS:
                    problems.append(f"{name}: review added native library")
            if "GetRawInputData(" in text and name != "src/Input/Mouse.cs":
                problems.append(f"{name}: review a new raw input reader")
            if "Process.Start(" in text and name != "src/App/Tray.cs":
                problems.append(f"{name}: review new executable launch site")
        if name.endswith(".md"):
            links = re.findall(r"\]\(([^)\s]+)\)", text)
            links.extend(re.findall(r'(?:href|src|srcset)="([^"]+)"', text))
            if name == "README.md" and support not in links:
                problems.append("README.md: check the Ko-fi link")
            for dest in links:
                if dest.startswith(("https://", "#")):
                    continue
                target = (path.parent / unquote(dest.split("#")[0])).resolve()
                if (
                    not target.is_relative_to(ROOT)
                    or target.relative_to(ROOT).as_posix() not in sources
                ):
                    problems.append(f"{name}: unresolved documentation link {dest}")
        if name.endswith((".html", ".html.in")):
            if name == "docs/index.html":
                for label, url in (
                    ("windows", download),
                    ("github", project),
                    ("support", support),
                ):
                    link = f'<a id="{label}" href="{url}" target="_blank" rel="noopener noreferrer">'
                    if text.count(link) != 1:
                        problems.append(f"{name}: check the {label} link")
                    text = text.replace(link, "<a>", 1)
            if re.search(
                r'(?:src|href)="(?:https?:)?//|(?:fetch|XMLHttpRequest|WebSocket)\(',
                text,
            ):
                problems.append(f"{name}: external resource or network call")
            if "Content-Security-Policy" not in text:
                problems.append(f"{name}: missing offline content policy")
    if problems:
        sys.exit("\n".join(problems))
    print(
        f"{len(sources)} source files passed the project checks. Review the diff and artwork separately."
    )


if __name__ == "__main__":
    check()

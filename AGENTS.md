# Working on Wisp

Start with the [code map](docs/ARCHITECTURE.md) and the [build guide](docs/BUILD.md).
Use [PRIVACY.md](PRIVACY.md) to check what we tell people about their data.

## Where to edit

| Area | Start here |
| --- | --- |
| Practice and settings | `src/App/PracticeEditor.cs` for the sample, `src/App/Settings/` for pages, `src/App/EffectGroups.cs` for switches |
| Theme creation | [Creator guide](docs/CREATE-A-THEME.md), `src/Themes/` and `tools/themes.py` |
| Input and focus | `src/Input/` for event counts and field checks, `src/Desktop/` for app rules and windows |
| Motion | `src/Effects/` for timing, `src/Drawing/` and `src/Themes/` for rendering |
| Artwork and audio | `art/`, `cursors/` and `src/Sound/` |
| Browser experience | `docs/index.html` and `docs/play/` for the editor, `spellbook/` for exports |
| Distribution | `tools/build.py`, `tools/package.py` and [release instructions](docs/RELEASING.md) |

## Privacy review

Read the [privacy invariants](docs/ARCHITECTURE.md#privacy-invariants) before changing input.
Use fictional text, disposable profiles and synthetic events. Keep private preferences,
personal paths and real desktop captures out of reports and commits.

| Boundary | Checks to read and run |
| --- | --- |
| Activation and pausing | `tests/StudioChecks.cs`, `tests/SafetyTests.cs`, `tests/TrayChecks.cs` |
| Limited input and optional navigation | `tools/audit.py`, `tests/NavigationGuardChecks.cs`, `tests/TerminalNavigationChecks.cs` |
| Protected fields, focus and app exceptions | `tests/AutomationTests.cs`, `tests/FocusRulesChecks.cs`, `tests/SafetyTests.cs` |
| Windows sample and replay | `tests/PracticeChecks.cs`, `tests/StudioChecks.cs` |
| Local data and sound | `tests/Runner.cs` (settings), `tests/ColourChecks.cs` (palettes and upgrades), `tests/SoundTests.cs`, `tools/audit.py` |
| Browser input and media | `tests/checkbook.cjs`, `tools/audit.py` |

Review each native declaration against [the approved imports](tools/native-imports.txt).
Rows identify the source file, Windows library and function. Get maintainer approval
before adding an import. Remove the matching row when retiring one. The source audit
flags unfamiliar declarations and aliases. Review call sites and actual data flow too.
Get explicit maintainer approval before adding network access, clipboard access,
input hooks, text reading or any other new capability.

## What belongs in public

Report the behaviour, test conditions, result and limits. Leave out personal
stories, relationships, unrelated projects, device owners and private chat.
Check commits, pull requests, release notes and media metadata as well as the
source. Use the approved project credit and a GitHub no-reply address for
maintainer commits. Keep other people's identities private unless they opt in.

## Before a pull request

- Keep one concern per PR and make small commits. Explain what changed and what you verified.
- Use `python3 -B tools/themes.py check` to check a theme folder and
  `python3 -B tools/build.py studio` to try it without enabling desktop input.
- Keep editable sources. Use `python3 -B tools/build.py refresh-labels` for catalogue
  metadata. Reserve `refresh-media` for changed browser clips, stills and sound.
  A new Windows theme needs no browser export.
- Keep `tools/source-files.txt` sorted and aligned with the Git index.
  Leave local builds, preferences and temporary output out of Git.
- Run `python3 -B tools/audit.py` and `python3 -B tests/packaging.py`.
- From WSL on a Windows drive, `python3 -B tools/build.py all --ci` builds and
  exercises synthetic Windows fixtures. Run `python3 -B tools/build.py galleries`
  with the browser dependencies for preview changes. Use `compare` for charge timing.
- State any untested device behaviour. A green synthetic run cannot confirm how
  another editor, screen reader or physical device behaves.

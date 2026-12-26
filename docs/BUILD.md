# Build Wisp

The portable app targets Windows 11 x64 using C# and the .NET Framework 4.8 Windows Forms libraries. There is no installer, runtime package feed or persistent background service. Development produces three independent ZIPs and a checksum file under `.build/dist`.

For the optional Microsoft Store package, see [Build the Wisp Effects Store package](STORE.md).

## Quick source checks

With Python 3.10 or newer, check the source manifest, local documentation links and packaging fixtures from the repository root. These checks use disposable files and can run without a Windows desktop.

```sh
python3 -B tools/audit.py
python3 -B tests/packaging.py
python3 -B tests/theme_catalog_check.py
```

## From a Windows laptop

Use a recent Ubuntu WSL environment with Windows interoperability enabled. Extract the source ZIP or clone the repository **on a Windows drive**. Work inside the Wisp source folder in WSL. The native compiler must be able to see the files.

Install build dependencies in Ubuntu if needed. Python 3.10 or newer, g++ with C++17, OpenMP, librsvg and GdkPixbuf are sufficient for the release build. No third-party Python packages are needed.

```sh
sudo apt install python3 g++ librsvg2-2 libgdk-pixbuf-2.0-0
python3 -B tools/build.py all --ci
```

To add live desktop checks, run `python3 -B tools/build.py test` on a signed-in Windows desktop. It exercises transparent layers outside the visible screen and a temporary hidden test window, samples pointer availability and hardware counters, and synthesises effect data. It sends no keystrokes or clicks. The build never launches the tray app or applies a cursor. To try your own build, extract the resulting Windows ZIP in a fresh writable folder.

The `--ci` command above uses synthetic fixtures. The [field tests](../tests/AutomationTests.cs) create empty, invisible controls on Windows. They exercise UI Automation through their own handles without inspecting the foreground app or playing audio. The [timing tests](../tests/ChargeDisplayChecks.cs) use a simulated clock to check Enter across delayed focus replies.

## Iterate on a theme

Use `python3 -B tools/themes.py check` after editing a design. From WSL, `python3 -B tools/build.py studio` produces a practice-only executable without creating any ZIPs. It always compiles the C# files and reuses a generated asset only when the stored hashes of its inputs and output match. The cache lives under `.build/studio/assets`.

Close the old Studio before building it again. A Windows-only change needs no browser export. The [creator guide](CREATE-A-THEME.md) explains how to change the starter, update a folder's file list and review all the interactions. For distribution, build from a clean checkout with `all --ci`.

## Separate stages

| Command after `python3 -B tools/build.py` | Result |
| --- | --- |
| `art` | Linux. Render and check 13 indexed motion clips, generate each theme’s stereo sound bank, generate the tray icon and assemble an offline Spellbook. |
| `studio` | WSL. Build the [practice-only theme viewer](CREATE-A-THEME.md). Its executable is `.build/studio/ThemeStudio.exe`. |
| `refresh-labels` | WSL with Node.js, after `art`. Regenerate the shared browser action labels and captions from the compiled Windows themes. Keep the current movies and audio. |
| `demo` | After `art`, use WSL and FFmpeg with libx264 and AAC to render a [six-second study per theme](../spellbook/Performance.cs) at 1080p and 50 fps into `.build/tests/Wisp in motion.mp4`. Typing is simulated, charge is accelerated and the Save seal plays in slow motion. It uses the desktop effects and the Mist mix with a higher playback level for the film. No screen recording. |
| `book` | Re-embed the checked-in media after changing the Spellbook. |
| `cursors` | Linux. Draw the optional Moonsteel and Wildfire sets and validate sizes, masks, animation and hotspots. |
| `build` | Windows or WSL. Compile the tray app with warnings as errors. |
| `test --ci` | Windows or WSL. Check theme registration, practice editing, portable settings and synthetic desktop behaviour. Check native cursor loading when present. |
| `test` | Windows desktop or WSL. Add actual window, display, input registration and pacing checks. |
| `compare` | WSL with Node.js. Feed identical timing samples to the desktop and browser charge models. |
| `profile` | Measure offscreen frames at 1080p and 4K. The extra 4K cases combine scrolling and typing at 52% and full charge. |
| `preview` | Collect both galleries into `.build/preview` with a single `START HERE.html` entry point. |
| `galleries` | Run optional offline browser checks on both galleries and the preview. |
| `pack` | Check source and output hashes against the last build, then assemble and verify only the allowlisted files. Requires both app and cursor outputs. |
| `all` | Run art, cursors, build, test and pack in sequence. Browser checks are separate. |

With separate Linux and Windows machines, run `art` and `cursors` on Linux. Copy only `.build/assets` to the same location in the same source revision on Windows, then run `py -3 -B tools/build.py build`, `test --ci` and `pack` in that order. Run the full desktop test before distributing.

The optional `profile` step writes `.build/tests/frame-times.csv` and prints median and
95th percentile times. Each case has 32 warm-up frames and 240 timed frames. The edge
time includes the Windows layer upload. The busy time also includes the simulated pointer,
drag, clicks, typing, corrections and optional scrolling. Compare runs on the same machine
under similar load. These figures exclude input, focus checks and the foreground app.

## Optional browser checks

Use Node.js and Playwright with Chromium. Install them only for development. Run the following in WSL from the source root after generating the assets. Linux may need the browser's system dependencies.

```sh
npm install --no-save --no-package-lock --ignore-scripts --prefix .build/browser playwright@1.66.0
.build/browser/node_modules/.bin/playwright install chromium
export WISP_PLAYWRIGHT="$PWD/.build/browser/node_modules/playwright"
python3 -B tools/build.py galleries
```

The checks open only local files in headless Chromium, turn away external page requests and test motion, keyboard controls, layout and navigation. For a different Chromium binary, set `WISP_CHROMIUM` to its path.

## Changing the visuals

[Create a Windows theme](CREATE-A-THEME.md) gives you a running starter and an action map. [Theme artwork and timing](THEMES.md) maps each effect to its drawing code. The [studio tests](../tests/StudioChecks.cs) render `.build/tests/Practice-Kaleidoscope.png` for [the studio image](showcase/Studio.png). The [settings tests](../tests/TrayChecks.cs) draw `Settings-Effects.png` and `Settings-Practice.png` in that folder. Review those synthetic captures at their original size before updating the [guide](THEMES.md).

- [Typing charge](../src/Effects/Charge.cs) controls the build-up and decay. [EdgeRenderer](../src/Drawing/EdgeRenderer.cs) draws the perimeter and release. [ChargeDisplay](../src/Effects/ChargeDisplay.cs) schedules the layers.
- [The art generator](../art/forge.cpp) paints the indexed motion clips. [The decoder](../src/Drawing/GestureClips.cs) reuses their palettes and visible bounds. Run `art` again after changing generated artwork.
- [Original sounds](SOUND.md) are generated by `art/sound.py` and `art/theme_sound.py`. Run `art` before refreshing a mix.
- [The cursor generator](../cursors/moonsteel.py) builds original vectors, raster images and Windows containers. [The inspector](../cursors/inspect_set.py) decodes the result and builds the interactive gallery.
- The [playground](index.html) loads the code and media under `docs/play`. Edit a live brush in `docs/play/themes` and run `book`. To replace native replays, use WSL with Node, Playwright and FFmpeg including libvpx, libopus and libwebp. Run `python3 -B tools/build.py refresh-media --theme blossom --chapters letters lightning` to replace just two. Omit `--chapters` to regenerate the cards, audio and all 13 replays. Omit `--theme` to update all themes with a brush on the demo page. Follow with `build`, `test --ci`, `galleries` and `pack`.
- Run `node tests/preview.cjs --spotlight` to capture the [Blossom and Monsoon banner](showcase/Blossom-Monsoon.jpg) for the README. It uses both themes’ landscapes from the browser editor.
- Run `node tests/preview.cjs --colours` to capture the three [Wildfire presets](showcase/Wildfire-colours.jpg) straight from the browser mixer.
- Use `node tests/preview.cjs --cover` to regenerate [the cover](showcase/Wisp.png), the [link preview](showcase/Wisp-card.jpg) and the theme artwork for the README and [theme guide](THEMES.md). Add `--motion` for the [animated version](showcase/Wisp-motion.webp). This uses the browser tools above and FFmpeg with libwebp. [The template](../tools/cover.html) draws the lettering with Wisp’s browser brushes and reads stills from the Windows replays.

The Windows tests exercise the native mixer with generated inputs, without playing audio. The gallery checks include muted Web Audio playback, idling, keyboard navigation, reduced motion and narrow screens. Listen at a low level on the actual device before approving a mix.

## Source and output boundaries

Release inputs are listed in [the source manifest](../tools/source-files.txt). Update it in sorted order when adding or renaming files. The packer excludes local builds, preferences, temporary captures, editor state and version history. Build each release from a clean checkout. Keep the generated `.sha256` files beside the assets, including on a second build host. A changed source tree or replaced executable causes `pack` to reject a stale build. These checks detect mistakes. They provide no author authentication. Run `python3 -B tests/packaging.py` for an isolated regression test. Packaging normalises ZIP timestamps. The Windows Framework compiler generates a PE timestamp, a module ID and private implementation identifiers at each build. Even on one PC the EXE and app ZIP can have different hashes. Compare downloaded hashes with the matching release list. A fresh rebuild is a functional check. Fonts, compilers and graphics libraries can also affect artwork.

# Contributing to Wisp

**Trying it for the first time?** A short report is useful. Describe what you did, what you noticed and what you expected. For an effect that feels distracting, name the app, display scale, light or dark background and which intensity you chose. Use an empty document for any screenshots and crop out the rest of your screen.

**Have a theme in mind?** [Suggest a theme](https://github.com/Matt-D333/wisp-effects/issues/new?template=theme.yml) with a few words about the look or feeling. You can also describe how a letter appears, how it disappears and what happens on Enter. No artwork or code is required.

Keep public examples anonymous. Describe the behaviour and relevant settings. Omit names, personal stories, unrelated projects and identifying details from reports, commits, media and release notes.

Use [the private reporting instructions](SECURITY.md) for security concerns.

## Changing code or artwork

1. Fork the repository and make a branch. For a new theme, [try the starter and the action map](docs/CREATE-A-THEME.md). A single typing and deletion example is enough to discuss an idea.
2. Use the [code map](docs/ARCHITECTURE.md) to find the right layer. Keep each pull request focused and explain the behaviour it changes.
3. Follow the [build guide](docs/BUILD.md). Run the affected tests. For motion changes, include a small synthetic before-and-after example and state which scales and frame sizes you checked.
4. When adding files, update `tools/source-files.txt` in sorted order. Include generators and preferred editable source for artwork. Submit only work you have the right to distribute under this project's terms.
5. Open a pull request. Write down what passed, what could not be tested and any effect on handling of user data. The maintainer reviews and merges changes.

## Design constraints

Read the [privacy invariants](docs/ARCHITECTURE.md#privacy-invariants) before changing input, sound or storage. Ask the maintainer before adding an app capability.

- Keep overlays click-through and avoid grabbing focus. Preserve keyboard and mouse behaviour in the underlying app.
- Keep the centre readable. A short action gets a short response. Full charge should be earned. Try all three presets and the effect’s off switch.
- Keep audio optional. Use original or compatible redistributable material with editable sources, keep voices bounded and check the audio worker goes idle after a release.
- Cover pause, quit, recognised games, unknown full-screen windows, multiple displays and negative screen coordinates.
- Use synthetic inputs in tests. Never include user text, clipboard data, real preferences, local paths or personal screenshots in a pull request.
- No runtime downloads, telemetry, automatic installation, privilege elevation or forced pointer changes.

Tests use separate entry points and stay out of release executables. Generated builds, recordings of your screen, debug files and local tools stay out of Git.

Contributions are offered under [GPL version 3 only](LICENSE) with [the project attribution](NOTICE).

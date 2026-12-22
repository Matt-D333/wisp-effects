# What’s next

The [browser playground](https://matt-d333.github.io/wisp-effects/) and Windows 2.0.0 offer five themes.

## In the Windows 2.1.0 preview

- Compare the same phrase in a light or dark practice editor. Try typing, deleting and releasing a charge with Enter.
- Arrow keys leave a short, silent trail in supported editors by default. Saved choices carry over when you copy your preferences.
- Find effects by what you do. Settings and the tray group typing, cursor, shortcut and desktop effects together.
- [Build a Windows theme](CREATE-A-THEME.md) in its own folder. The [sixth design, Monsoon](THEMES.md), is included on Windows.

## Checked in 2.0.0

Download, launch and typing effects passed a brief check on two Windows setups. Coverage by Windows version and display scale remains unconfirmed.

## Still to test

| Where | What to check |
| --- | --- |
| More Windows setups | Record Windows version and scale, try theme changes, saved pauses, app exceptions, quitting and removal |
| Editors and terminals | Protected controls, Alt+Tab during a paragraph, Left and Right in Windows Terminal, quick drags with delayed focus |
| Laptop and external display | Two-finger scrolling in Firefox, mixed display scales, active typing and busy releases at 4K |
| Sound | Low-volume listening alongside music, muting in mid-release, switching audio devices |

A port to another operating system would need its own input, privacy and overlay design. For now the desktop work focuses on Windows.

## Next release

Use [GitHub Actions](RELEASING.md) to build and attest the Windows, source and cursor ZIPs and their checksum list. The first tagged run still needs a maintainer to verify the downloaded draft and test it on Windows before publication.

[Share a result or idea](https://github.com/Matt-D333/wisp-effects/issues/new/choose). Name the Wisp version, app, theme and display scale. Use fictional text and omit private screenshots. [Report a sensitive issue privately](../SECURITY.md).

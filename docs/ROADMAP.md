# What’s next

## In the [2.3.0 preview](https://github.com/Matt-D333/wisp-effects/releases/tag/v2.3.0)

- All seven Windows themes have new scroll artwork. Change direction to turn the trails around.
- Blossom grows a flowering canopy. Monsoon carries each splash along a moving shoreline. Try typing, correcting a word, then releasing a full charge.
- The [browser preview](index.html) includes Monsoon alongside the new Blossom artwork. Each of the six themes has 13 replays.
- The Studio and Settings title bars show the edition and version. Look for **Portable ZIP** or **Microsoft Store** before moving any settings.
- On large displays with at least eight logical processors, Wisp can split the drawing work earlier in a charge. The [offscreen profile](BUILD.md) now includes scrolling at partial and full charge. Busy 4K scenes can still drop frames.

## In the [2.2.2 preview](https://github.com/Matt-D333/wisp-effects/releases/tag/v2.2.2)

- Already using 2.2.1? You can keep it. This release changes the version number for the Microsoft Store submission. The effects, settings and cursors are unchanged.
- Microsoft certified Wisp Effects 2.2.2.0 for a [private Store audience](STORE.md#testing-a-private-store-update). One installation passed first launch, palette, mute and pause checks. The five shared files, including the executable, matched the verified Store upload.
- The Store upload and portable ZIP contain identical copies of `Wisp.exe`. Each edition keeps its own preferences and asks separately before enabling desktop effects.

## In the [2.2.1 preview](https://github.com/Matt-D333/wisp-effects/releases/tag/v2.2.1)

- The taskbar artwork stays in place during brief switches between apps. Typing effects and sound still stop when you leave an app.

## In the 2.2.0 preview

- Try six presets per theme in the [browser playground](https://matt-d333.github.io/wisp-effects/#write/warlord?colours=226-178-100). Save favourite mixes by name on Windows.
- Seven Windows themes include Yuletide with a snowy garland, ornaments and optional sound. The 2.2.0 browser preview offered five themes with arrow trails and selection effects.
- Wildfire has new flames and an optional cursor set. Matrix Glitch and Wildfire release straight from the edge. Kaleidoscope keeps its folding ribbons.
- The update fixes a crash when closing Settings and a separate drawing race during gesture playback.

## Next up

- **Theme polish.** Review Matrix Glitch next. Compare typing and deletion first, then the other effects and optional sounds.
- **Browser.** Explore adding Yuletide to the playground.
- **Startup.** Today, **Settings → Workspace → Startup help** explains how to make a shortcut. Plan an optional **Start Wisp when I sign in** switch, off by default. Preserve pauses and handle moved or updated folders.
- **Updates.** Test an in-place Store update from 2.2.2.0 with a saved palette, mute, pause and app exclusion. Keep the portable ZIP available for manual updates.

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

## Checking releases

[Wisp 2.1.0](https://github.com/Matt-D333/wisp-effects/releases/tag/v2.1.0) is the first preview built and attested by GitHub Actions. We verified all three ZIPs and the checksum list against the tag and source commit. [Check a download](../SECURITY.md#check-where-the-download-was-built) or [review the release process](RELEASING.md).

[Share a result or idea](https://github.com/Matt-D333/wisp-effects/issues/new/choose). Name the Wisp version, app, theme and display scale. Use fictional text and omit private screenshots. [Report a sensitive issue privately](../SECURITY.md).

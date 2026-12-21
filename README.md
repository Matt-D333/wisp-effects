[![Wisp — Make typing feel like magic. Violet and gold light gathers at the edges of a Windows desktop.](docs/Wisp.png)](https://matt-d333.github.io/wisp-effects/)

# Wisp

**Reactive desktop effects for Windows.** Type a paragraph and watch threads of light gather at the edges of your screen. Press **Enter** and the light you built unwinds into sparks. That’s Starfall, one of 13 effects in Wisp’s first theme, Magic.

**[Try the interactive Spellbook](https://matt-d333.github.io/wisp-effects/)** · **[Download for Windows](https://github.com/Matt-D333/wisp-effects/releases/download/v1.20.2/Wisp-1.20.2-win-x64.zip)** · [Release notes](https://github.com/Matt-D333/wisp-effects/releases/tag/v1.20.2) · [Privacy](PRIVACY.md)

Try a few made-up words in the box. **Backspace** turns a letter to dust. Type about ten letters and hit **Enter** or tap **Cast** to release the light. The demo charges faster than the desktop. Your text stays on the page. Sound starts off. Some effects include bright flashes. Press **Escape** to stop a replay.

## Run the Windows preview

**1.20.2 · Windows 11 x64 · Portable · Unsigned.** Windows may warn or block this preview. Keep protections enabled. If you get a warning, stop and try the browser demo instead.

1. Download **Wisp-1.20.2-win-x64.zip** from the [release page](https://github.com/Matt-D333/wisp-effects/releases/tag/v1.20.2). Right-click the ZIP and choose **Extract All**.
2. Open **Wisp.exe** in the extracted folder. Practise a spell in the welcome window. Choose **Start Wisp** when you want effects across your desktop.
3. Look for the star near the clock, including under hidden icons. Click it to **pause or resume**. Right-click for **Spellbook controls** or **Quit Wisp**.

No installer, Git or administrator access required. To remove the app, quit, remove any startup shortcut you made and delete its folder. The optional [Aster wand and Moonsteel cursors](docs/Moonsteel.png) are separate.

## What it feels like

| Try this | What happens |
| --- | --- |
| Write, correct a word, switch apps | Letters glint. Backspace draws light into dust. Charge fades naturally between ordinary editors. |
| Click, scroll or drag | Fine wisps follow the pointer, lightning tracks your scroll and a ribbon traces the drag. |
| Copy, paste, undo or save | Each shortcut has a small visual accent. Your editor handles the action. |
| Open Spellbook controls | Replay a spell, choose Whisper, Arcane or Unleashed, try the optional Mist sound mix or exclude an app. |

**What Wisp sees.** Desktop effects use activity counts, selected shortcut states, pointer activity, the foreground app and supported caret and selection positions. Wisp leaves keyboard packets unread and keeps no typing history. Effects can reveal your rhythm to someone nearby. Some terminals and custom editors hide a prompt without identifying it as a password field. Quit Wisp before sensitive work. [What it observes and saves](PRIVACY.md)

## Explore the code

The Windows app uses C# and Win32. A C++ renderer creates motion clips at build time. The live edges and optional sound follow the same charge. Follow [a keystroke through the code](docs/ARCHITECTURE.md), [build and test locally](docs/BUILD.md) or experiment with the [sound generator](docs/SOUND.md). For the offline demo, open `docs/index.html` in a complete source checkout.

[Share feedback](https://github.com/Matt-D333/wisp-effects/issues/new/choose) · [Contribute](CONTRIBUTING.md) · [Roadmap](docs/ROADMAP.md) · [Report a private concern](SECURITY.md)

**Wisp by @Matt-D333** · [GPL version 3 only](LICENSE) · [Attribution](NOTICE)

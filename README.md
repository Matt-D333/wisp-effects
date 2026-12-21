<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="docs/Wisp.png">
      <img src="docs/Wisp-motion.webp" alt="Wisp · Make typing feel like magic. A gold spark traces each letter of Hello, Wisp. Open the interactive Spellbook." width="100%">
    </picture>
  </a>
</p>

<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/"><img src="docs/Try.svg" alt="Try typing in your browser"></a>
  <a href="https://github.com/Matt-D333/wisp-effects/releases/download/v1.20.2/Wisp-1.20.2-win-x64.zip"><img src="docs/Download.svg" alt="Download Wisp for Windows 11 x64 as an unsigned ZIP"></a>
</p>

<p align="center">
  Wisp adds light and optional sound to typing, clicks and scrolling on Windows.<br>
  Type a few words in the demo, then hold <kbd>Backspace</kbd> to turn the letters into dust.
</p>

[![Three Magic effects. Ctrl+Z winds back a clock, Ctrl+S stamps a golden seal and crossing between monitors opens a portal. Explore all 13 in the Spellbook.](docs/Spells.webp)](https://matt-d333.github.io/wisp-effects/#index)

**Magic** is Wisp’s first theme. [Explore all 13 effects](https://matt-d333.github.io/wisp-effects/#index) or [download a 20-second clip](https://github.com/Matt-D333/wisp-effects/releases/download/v1.20.2/Wisp-in-motion.mp4) with simulated typing and accelerated charging. Some effects flash. Press <kbd>Esc</kbd> to stop a browser replay.

## Start on Windows

**[1.20.2 preview](https://github.com/Matt-D333/wisp-effects/releases/tag/v1.20.2) · Windows 11 x64 · Portable · Unsigned**

1. [Download the ZIP](https://github.com/Matt-D333/wisp-effects/releases/download/v1.20.2/Wisp-1.20.2-win-x64.zip), right-click it and choose **Extract All**.
2. Open **Wisp.exe**. Practise in the welcome window, then choose **Start Wisp** to enable desktop effects.
3. Click the **star near the clock** to pause or resume. Right-click for **Spellbook controls** or **Quit Wisp**.

If Windows warns or blocks the preview, keep protections on and try the [browser demo](https://matt-d333.github.io/wisp-effects/). [Check your download](SECURITY.md)

### Make it yours

Choose **Whisper**, **Arcane** or **Unleashed**. Toggle individual effects, exclude apps or try the Mist sound mix. Sound starts off.

[![Moonsteel, an optional set of 17 Windows cursors. Aster wand, orbit, quill, text cursor and pointing hand.](docs/Moonsteel-strip.webp)](docs/Moonsteel.png)

[View all 17 cursors](docs/Moonsteel.png) · [Download Moonsteel](https://github.com/Matt-D333/wisp-effects/releases/download/v1.20.2/Moonsteel-1.20.2-cursors.zip) · [Setup and restore](cursors/READ%20ME.txt)

## Privacy and control

Wisp counts keyboard activity and checks selected shortcuts, pointer activity, the foreground app and available caret and selection positions. It keeps no typing history. The demo keeps your words on the page.

**Quit Wisp before sensitive work.** Effects can reveal typing rhythms. Some terminals hide sensitive prompts without flagging them to Windows. [What Wisp sees and saves](PRIVACY.md)

<details>
<summary>How do I remove Wisp?</summary>

Quit from the tray, remove any startup shortcut you created and delete the extracted folder. If you chose Moonsteel, restore your saved pointer scheme before removing its files.

</details>

## Under the hood

Wisp uses C# and Win32. A C++ renderer creates animation clips at build time. [Follow a keystroke through the code](docs/ARCHITECTURE.md) to see how a single rhythm drives both light and sound.

[Build and test](docs/BUILD.md) · [Design sounds](docs/SOUND.md) · [Contribute](CONTRIBUTING.md) · [Theme roadmap](docs/ROADMAP.md)

[Share feedback](https://github.com/Matt-D333/wisp-effects/issues/new/choose) · [Report a private concern](SECURITY.md)

---

Wisp by [@Matt-D333](https://github.com/Matt-D333) · [GPL-3.0-only](LICENSE) · [Attribution](NOTICE)

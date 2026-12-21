<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="docs/showcase/Wisp.png">
      <img src="docs/showcase/Wisp-motion.webp" alt="Wisp · Make typing feel like magic. A gold spark traces each letter of Hello, Wisp. Open the interactive Spellbook." width="100%">
    </picture>
  </a>
</p>

<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/"><img src="docs/showcase/Try.svg" alt="Try typing in your browser"></a>
  <a href="https://github.com/Matt-D333/wisp-effects/releases"><img src="docs/showcase/Download.svg" alt="Find the unsigned Windows 11 x64 ZIP in Releases"></a>
</p>

<p align="center">
  Wisp adds a touch of light and optional sound to typing, clicking and scrolling on Windows.<br>
  Type “Hello, Wisp” in the demo. Hold <kbd>Backspace</kbd> and watch the letters turn to dust.
</p>

## One shortcut, five ways

<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/#book/magic/seal"><img src="docs/showcase/magic.png" width="18%" alt="Magic · A golden seal held in a violet thread"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/warlord/seal"><img src="docs/showcase/warlord.png" width="18%" alt="Fiery Warlord · A die stamp in hot iron"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/glitch/seal"><img src="docs/showcase/glitch.png" width="18%" alt="Matrix Glitch · A circuit locks into place"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/blossom/seal"><img src="docs/showcase/blossom.png" width="18%" alt="Blossom · A pressed flower opens between gold leaves"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/kaleidoscope/seal"><img src="docs/showcase/kaleidoscope.png" width="18%" alt="Kaleidoscope · A ribbon folds into a luminous knot"></a>
</p>

Tap any theme to replay its <kbd>Ctrl</kbd> + <kbd>S</kbd> effect. Wisp reacts to the shortcut. Your app handles the save.

[**Write a few words**](https://matt-d333.github.io/wisp-effects/) · [Charge the edges and press Enter](https://matt-d333.github.io/wisp-effects/#charge/kaleidoscope) · [Explore all 65 replays](https://matt-d333.github.io/wisp-effects/#book)

## Try it on Windows

**2.0.0 preview · Windows 11 x64 · Portable · Unsigned**

1. Look for `Wisp-2.0.0-win-x64.zip` in [Releases](https://github.com/Matt-D333/wisp-effects/releases). Right-click the ZIP and choose **Extract All**.
2. Open **Wisp.exe** to try all five themes in the studio. Desktop effects stay off until you choose **Start Wisp…** and confirm.
3. Type a paragraph in a blank document. Watch the edges gather light as you type, then press **Enter** to release it.

**Click the star near the clock** to pause or resume. Right-click for **Settings…**, **Theme studio…**, **Spellbook…** or **Quit Wisp**. Sound starts off. After setup, Wisp opens in the tray with your saved preferences.

If the ZIP is unavailable or Windows warns you, keep protections on and try the [browser demo](https://matt-d333.github.io/wisp-effects/). [How to check a download](SECURITY.md)

<details>
<summary>See the Windows studio at full charge</summary>

![The Windows practice window with Kaleidoscope selected. Waves of colour travel between folded rosettes at the edges.](docs/showcase/Studio.png)

</details>

<details>
<summary>Moving from an earlier version?</summary>

Quit Wisp and extract the update to a new folder. To keep your settings, pauses and app exceptions, copy your own `Wisp.preferences.txt` next to the new executable before opening it. This skips the welcome screen and restores desktop mode. Keep the old folder if you want to switch back.

</details>

## Make it yours

Switch [themes](docs/THEMES.md) in the tray. Choose **Whisper** for quiet effects or **Unleashed** for brighter ones. Try **Typing and pointer → Silent text navigation** to follow the caret in supported editors.

[![Aster wand, orbit, quill, text cursor and pointing hand from the optional Moonsteel pack](docs/showcase/Moonsteel-strip.webp)](docs/showcase/Pointers.png)

[Five themed pointers](docs/showcase/Pointers.png) · [All 17 Moonsteel cursors](docs/showcase/Moonsteel.png) · [Set up or restore pointers](cursors/READ%20ME.txt)

## Privacy and control

The browser demo keeps your words on the page. Desktop Wisp observes system-wide input timing, shortcut states, pointer activity, the foreground app and available caret and selection positions. It keeps no typing history. [What Wisp sees and saves](PRIVACY.md)

**Quit Wisp before sensitive work.** Effects can reveal typing rhythms. Some terminals hide sensitive prompts without flagging them to Windows. Some effects flash. Press <kbd>Esc</kbd> to stop a browser replay.

<details>
<summary>How do I remove Wisp?</summary>

Quit from the tray, remove any startup shortcut you created and delete the extracted folder. If you chose custom pointers, restore your saved scheme before removing their files.

</details>

## Under the hood

Wisp uses C# and Win32 for the desktop overlay. A C++ renderer creates animation clips at build time. [Follow a keystroke](docs/ARCHITECTURE.md) from a timing pulse to a spark and a sound.

[Build and test](docs/BUILD.md) · [Design sounds](docs/SOUND.md) · [Contribute](CONTRIBUTING.md) · [What’s next](docs/ROADMAP.md)

[Share feedback](https://github.com/Matt-D333/wisp-effects/issues/new/choose) · [Report a private concern](SECURITY.md)

---

Wisp is free and open source. If it makes typing a little more fun, you can [buy me a coffee on Ko-fi](https://ko-fi.com/mattd333).

Wisp by [@Matt-D333](https://github.com/Matt-D333) · [GPL-3.0-only](LICENSE) · [Attribution](NOTICE)

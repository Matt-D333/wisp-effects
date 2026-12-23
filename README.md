<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/showcase/Wisp.png">
    <img src="docs/showcase/Wisp-motion.webp" alt="Wisp · Make typing feel like magic. Gold sparks follow the letters in Hello, Wisp." width="100%">
  </picture>
</p>

<p align="center">
  Free visual effects and optional sounds for typing, clicking and scrolling on Windows.
</p>

<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/"><img src="docs/showcase/Try.svg" alt="Try Wisp in your browser. No download needed."></a>
  <a href="https://github.com/Matt-D333/wisp-effects/releases/download/v2.1.0/Wisp-2.1.0-win-x64.zip"><img src="docs/showcase/Download.svg" alt="Download Wisp 2.1.0 for Windows 11 x64. Unsigned preview ZIP."></a>
</p>

<p align="center">
  Type a line in the demo, then hold <kbd>Backspace</kbd> to turn it into stardust.
</p>

<p align="center">
  <picture>
    <source media="(max-width: 640px), (min-width: 768px) and (max-width: 919px)" srcset="docs/showcase/Themes-mobile.jpg">
    <img src="docs/showcase/Themes.jpg" width="100%" alt="Five browser themes. Magic glows with moonlight, Wildfire scatters embers, Matrix Glitch pulses green, Blossom sheds petals and Kaleidoscope folds light into prisms.">
  </picture>
</p>

### Choose your colours

<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/#write/warlord?colours=226-178-100"><img src="docs/showcase/Wildfire-colours.jpg" width="100%" alt="Try blue flames in the browser. Wildfire in three palettes, from orange Original to blue Glacier and pink Orchid."></a>
</p>

Click the flames to type in blue fire. Every theme has six presets. Open **Colours** to mix your own.

### Get started on Windows

The download is **2.1.0**. Try colours in the browser now. Saved palettes, Wildfire cursors and Yuletide are coming to Windows in **2.2.0**.

1. Right-click the ZIP in **Downloads** and choose **Extract All**.
2. Open the **Wisp** folder. Double-click **Wisp.exe** to try all six themes, including Monsoon.
3. Choose **Start Wisp** and confirm to turn on desktop effects.

Click the **star by the clock** to pause or resume. Right-click for settings or to quit.

This preview is unsigned. If Windows warns you, keep protections on and use the browser demo.

<details>
<summary>Themes, sound and cursors</summary>

Right-click the star and choose **Theme studio**. Pick a theme and choose **Use this theme**. If the star is hidden, click the arrow by the clock.

Sound starts off. Open **Settings** to turn it on, adjust effect intensity or pause Wisp in specific apps. Try **Spellbook** to replay an effect.

In supported editors, arrow keys leave a short, silent trail. Try Left and Ctrl+Right in Notepad. New profiles have it on by default. Turn it off in **Settings → Effects → Typing magic → Caret movement**.

In **2.2.0**, right-click the star and choose **Colours**. Try Frost in Magic or Glacier in Wildfire. **Save as…** gives your mix a name. [Keep a palette or share its colours](docs/THEMES.md#colours-and-saved-palettes).

[Explore the themes](docs/THEMES.md) · [See the Windows studio](docs/showcase/Studio.png)

The optional 2.2.0 cursor ZIP includes **Moonsteel** and **Wildfire**. Open **Moonsteel.html** to try both sets. Windows keeps your current pointers until you change them in Mouse Properties.

![Aster wand, orbit, quill, text cursor and pointing hand from the optional Moonsteel pack](docs/showcase/Moonsteel-strip.webp)

[Preview the pointers](docs/showcase/Pointers.png) · [Moonsteel set](docs/showcase/Moonsteel.png) · [Wildfire set](docs/showcase/Wildfire.png) · [Set up or restore cursors](cursors/READ%20ME.txt)

</details>

<details>
<summary>Privacy and safety</summary>

Your words stay in the browser tab. Some effects flash. Press <kbd>Esc</kbd> to stop a replay.

On the desktop, Wisp uses input timing across apps, shortcut states, pointer movement, the active app and available caret and selection positions. It keeps no typing history.

**Quit Wisp before sensitive work.** Effects can reveal typing rhythms, and some terminals do not flag password prompts.

[What Wisp sees and saves](PRIVACY.md) · [Verify the download or report a security concern](SECURITY.md)

</details>

<details>
<summary>Update or remove Wisp</summary>

**Keep your setup when updating**

1. Quit Wisp from the tray star. Extract the new ZIP into a fresh folder.
2. Copy **your own** `Wisp.preferences.txt` from the old Wisp folder beside the new `Wisp.exe`.
3. Start the new copy. It opens in the tray with your colours, named palettes, effects, sound, app rules and pause settings.

Keep the old folder until you’re happy. To try the new version with desktop effects off, skip step 2. Share the original ZIP with friends. Your settings file can include app names.

To **remove Wisp**, quit the app, restore your previous cursors if you changed them, remove any startup shortcut you created and delete the extracted folder.

[Release notes and checksums](https://github.com/Matt-D333/wisp-effects/releases)

</details>

<details>
<summary>Build Wisp or contribute</summary>

I built Wisp with OpenAI Codex. I designed the interactions and tested how they felt on Windows. Codex wrote the implementation and automated tests.

**Making a theme?** [Build your own design](docs/CREATE-A-THEME.md) and test it in the practice-only Studio. [Find an effect in Settings](docs/THEMES.md#find-an-effect-on-windows) or [suggest a theme](https://github.com/Matt-D333/wisp-effects/issues/new?template=theme.yml).

The desktop overlay uses C# and Win32. A C++ renderer creates animation clips at build time. [Follow a keystroke](docs/ARCHITECTURE.md) from a timing pulse to a spark and a sound.

[Build and test](docs/BUILD.md) · [Create a theme](docs/CREATE-A-THEME.md) · [Design sounds](docs/SOUND.md) · [Contribute](CONTRIBUTING.md) · [Roadmap](docs/ROADMAP.md)

</details>

---

<p align="center">
  <a href="https://github.com/Matt-D333/wisp-effects/issues/new/choose">Share feedback</a> ·
  <a href="https://ko-fi.com/mattd333">Buy me a coffee</a>
</p>

<p align="center">
  Wisp by <a href="https://github.com/Matt-D333">@Matt-D333</a> ·
  <a href="LICENSE">GPLv3</a> · <a href="NOTICE">Credits</a>
</p>

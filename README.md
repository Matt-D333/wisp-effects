<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/showcase/Wisp.png">
    <img src="docs/showcase/Wisp-motion.webp" alt="Wisp · Make typing feel like magic. Gold sparks follow the letters in Hello, Wisp." width="100%">
  </picture>
</p>

<p align="center">
  Free effects for typing, clicking and scrolling on Windows.
</p>

<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/"><img src="docs/showcase/Try.svg" alt="Try Wisp in your browser. No download needed."></a>
  <a href="https://apps.microsoft.com/detail/9npb2rvhv9xn"><img src="docs/showcase/Store.svg" alt="Get Wisp Effects from Microsoft Store. Free app for Windows."></a>
</p>

<p align="center">
  <picture>
    <img src="docs/showcase/Blossom-Monsoon.jpg" alt="Two fresh looks in the browser. Blossom and Monsoon." width="100%">
  </picture>
</p>

<p align="center">
  Type a line in <strong>Blossom</strong>, then hold <kbd>Backspace</kbd> to scatter the petals.
</p>

<p align="center">
  <picture>
    <source media="(max-width: 640px), (min-width: 768px) and (max-width: 919px)" srcset="docs/showcase/Themes-mobile.jpg">
    <img src="docs/showcase/Themes.jpg" width="100%" alt="Six browser themes. Magic, Wildfire, Matrix Glitch, Blossom, Kaleidoscope and Monsoon.">
  </picture>
</p>

<p align="center">
  <picture>
    <img src="docs/showcase/Wildfire-colours.jpg" width="100%" alt="Wildfire in three palettes. Original burns orange, Glacier burns blue and Orchid burns pink.">
  </picture>
</p>

<p align="center">
  <strong>Six themes in your browser · Seven on Windows</strong><br>
  Try <strong>Wildfire → Colours → Glacier</strong> for blue flames.
</p>

## Get started on Windows

1. Install [Wisp Effects from Microsoft Store](https://apps.microsoft.com/detail/9npb2rvhv9xn).
2. Open **Wisp Effects** from the Start menu. Try typing in the studio.
3. Choose **Start Wisp** to use effects in other apps. Sound starts off.

Click the **star by the clock** to pause or resume. Right-click for Colours, Settings or Quit.

<sub>Prefer a ZIP? <a href="https://github.com/Matt-D333/wisp-effects/releases/download/v2.3.0/Wisp-2.3.0-win-x64.zip">Download Wisp 2.3.0 for Windows 11 x64</a>, extract it and open <strong>Wisp.exe</strong>. This preview is unsigned. If Windows blocks it, keep protections on and use the Store or the browser demo.</sub>

<details>
<summary>Change themes, colours and sound</summary>

Right-click the star and choose **Theme studio**. Pick a theme, then **Use this theme**. If the star is hidden, click the arrow by the clock.

- **Colours** offers six presets per theme and sliders to mix your own. Choose **Save as…** to name a mix, then **Use colours** to keep it.
- **Settings → Sound** lets you choose which actions you hear and how loud they are.
- **Settings → Effects → Typing magic** lets you turn off **Caret movement**. Try the silent arrow trails in Notepad with Left or Ctrl+Right.
- **Spellbook** replays each effect. In a browser, tick **Add colours to the link** before applying a mix, then bookmark the page.

[Explore the themes](docs/THEMES.md) · [Keep or share a palette](docs/THEMES.md#colours-and-saved-palettes) · [See the Windows studio](docs/showcase/Studio.png)

</details>

<details>
<summary>Try the optional cursors</summary>

The [cursor ZIP](https://github.com/Matt-D333/wisp-effects/releases/download/v2.3.0/Moonsteel-2.3.0-cursors.zip) includes **Moonsteel** and **Wildfire**. Open **Moonsteel.html** to preview both. Your pointers stay the same until you change them in Windows Mouse Properties.

<picture>
  <img src="docs/showcase/Moonsteel-strip.webp" alt="Aster wand, orbit, quill, text cursor and pointing hand from the optional Moonsteel pack">
</picture>

[Preview the pointers](docs/showcase/Pointers.png) · [Set up or restore cursors](cursors/READ%20ME.txt)

</details>

<details>
<summary>Privacy and safety</summary>

Your words stay in the browser tab. Some effects flash. Press <kbd>Esc</kbd> to stop a replay.

On the desktop, Wisp uses input timing across apps, shortcut states, pointer movement, the active app and available caret and selection positions. It keeps no typing history.

**Quit Wisp before sensitive work.** Effects can reveal typing rhythms, and some terminals do not flag password prompts.

[What Wisp sees and saves](PRIVACY.md) · [Verify a ZIP download or report a security concern](SECURITY.md)

</details>

<details>
<summary>Update or remove Wisp</summary>

**From Microsoft Store:** updates come through the Store and keep your settings. To remove Wisp, quit it, then uninstall **Wisp Effects** in Windows Settings. This also removes its settings.

**From the ZIP:** keep your setup when updating.

1. Quit Wisp from the tray star. Extract the new ZIP into a fresh folder.
2. Copy **your own** `Wisp.preferences.txt` from the old Wisp folder beside the new `Wisp.exe`.
3. Start the new copy. It opens in the tray with your colours, named palettes, effects, sound, app rules and pause settings.

Keep the old folder until you’re happy. To try the new version with desktop effects off, skip step 2. Share the original ZIP with friends. Your settings file can include app names.

To remove the ZIP copy, quit the app, remove any startup shortcut you created and delete the extracted folder.

The Store and ZIP copies keep separate settings. If you changed your cursors, restore the previous ones before removing either copy.

[Release notes and checksums](https://github.com/Matt-D333/wisp-effects/releases)

</details>

<details>
<summary>Build Wisp or contribute</summary>

I built Wisp with OpenAI Codex. I designed the interactions and tested how they felt on Windows. Codex wrote the implementation and automated tests.

[Build a theme](docs/CREATE-A-THEME.md) and test it in the practice-only Studio, [find an effect in Settings](docs/THEMES.md#find-an-effect-on-windows) or [suggest a theme](https://github.com/Matt-D333/wisp-effects/issues/new?template=theme.yml).

The desktop overlay uses C# and Win32. A C++ renderer creates animation clips at build time. [Follow a keystroke](docs/ARCHITECTURE.md) from a timing pulse to a spark and a sound.

[Build and test](docs/BUILD.md) · [Design sounds](docs/SOUND.md) · [Contribute](CONTRIBUTING.md) · [Roadmap](docs/ROADMAP.md)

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

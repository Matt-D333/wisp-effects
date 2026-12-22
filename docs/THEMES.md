# Themes and effects

[Write a line in the playground](https://matt-d333.github.io/wisp-effects/), then switch themes. Your words stay in place. To share an effect from the website, copy the address after choosing a theme and replay. It opens with sound off and an empty writing box. Try **Charge & release** for the edges or **Spellbook** for the 13 Windows replays in each theme.

The browser demo and the Windows 2.0.0 download have five themes. The Windows source also includes [Monsoon](../src/Themes/Monsoon/Design.cs), with rain on glass, ripples and a rising tide.

[![Kaleidoscope in the Windows practice studio, ready to release](showcase/Studio.png)](https://matt-d333.github.io/wisp-effects/#charge/kaleidoscope)

| Try a theme | Watch for | Windows artwork | Browser brush |
| --- | --- | --- | --- |
| [Magic](https://matt-d333.github.io/wisp-effects/#write/magic) | A glint of gold on the letter. Violet threads unwind at the edges. | `src/Themes/Magic/` | [magic.js](play/themes/magic.js) |
| [Fiery Warlord](https://matt-d333.github.io/wisp-effects/#write/warlord) | Heat climbs the frame. Embers fly as you type and cool as you erase. | `src/Themes/Warlord/` | [warlord.js](play/themes/warlord.js) |
| [Matrix Glitch](https://matt-d333.github.io/wisp-effects/#write/glitch) | Fine tracks and broken signals resolve into a pulse of green. | `src/Themes/Glitch/` | [glitch.js](play/themes/glitch.js) |
| [Blossom](https://matt-d333.github.io/wisp-effects/#write/blossom) | Branches bud along the frame. A correction lets petals fall. | `src/Themes/Blossom/` | [blossom.js](play/themes/blossom.js) |
| [Kaleidoscope](https://matt-d333.github.io/wisp-effects/#write/kaleidoscope) | A ribbon folds through itself and turns inside out on Enter. | `src/Themes/Kaleidoscope/` | [kaleidoscope.js](play/themes/kaleidoscope.js) |

## Find an effect on Windows

Open **Settings → Effects**. Choosing a theme changes the artwork while the controls stay in the same place.

| Group | Controls |
| --- | --- |
| **Typing magic** | New letters, Backspace / Delete, Caret movement (arrows), Text selection, Charge while typing, Release on Enter |
| **Cursor magic** | Pointer trail, Clicks, Vary each click, Drag trail, Scroll, Cross displays |
| **Spell magic** | Copy and paste, Undo, Save, Switch apps |
| **Desktop** | Taskbar artwork. Right-click the tray star and open **Desktop → Performance HUD** for the optional panel. |

**Text selection** uses **Drag trail**. **Release on Enter** uses **Charge while typing**. **Vary each click** requires **Clicks**. Sound has its own switches and starts off.

## Practice and desktop

On Windows, right-click the star and choose **Theme studio…** to compare themes. **Use this theme** applies just the theme. Open **Settings…** to change the saved intensity, sound and app rules. **Spellbook…** opens the replay list. The [optional pointer pack](../cursors/READ%20ME.txt) works separately.

- **Practice** responds to the timing of your taps. Each tap leaves a small mark in place of a letter. The pattern follows the position, regardless of the key. Fast replay gives each theme the same sequence. Full charge skips the climb. Switching themes stops the old preview.
- **Desktop** needs an approved position to mark letters and exposed rectangles to outline a selection. App switches can briefly hide the edges. Two-finger scrolling depends on the device. Taskbar artwork needs visible gaps. The HUD shows live readings only when enabled.
- **Browser** gives you live typing and charge in its own box. Quick charge starts on. Turn it off under **Effects and sound settings** to compare with desktop timing. The gallery replays are recorded from synthetic Windows scenes. Some effects flash.

## Compare the Save effect

Each image opens the corresponding replay. Wisp reacts to **Ctrl+S** while your app handles the save.

<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/#book/magic/seal"><img src="showcase/magic.png" width="18%" alt="Magic · A golden seal held in a violet thread"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/warlord/seal"><img src="showcase/warlord.png" width="18%" alt="Fiery Warlord · A die stamp in hot iron"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/glitch/seal"><img src="showcase/glitch.png" width="18%" alt="Matrix Glitch · A circuit locks into place"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/blossom/seal"><img src="showcase/blossom.png" width="18%" alt="Blossom · A pressed flower opens between gold leaves"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/kaleidoscope/seal"><img src="showcase/kaleidoscope.png" width="18%" alt="Kaleidoscope · A ribbon folds into a luminous knot"></a>
</p>

## Charge and release

[Practice](../src/App/Practice.cs) counts printable keystrokes. Desktop input uses activity notifications, which can arrive at a different rate. [Charge](../src/Effects/Charge.cs) combines typing speed and duration. Nine pulses and enough remaining energy arm Enter. Backspace or Delete lets the light fade without adding charge. Shift+Enter leaves it unspent.

[The edge renderer](../src/Drawing/EdgeRenderer.cs) carries the shape and rhythm of the last charged frame into the release. New light can gather while the last release fades.

## Caret movement (arrows)

| Action | Practice | Optional desktop path |
| --- | --- | --- |
| Arrows, Ctrl+arrows in either axis, Home, End and their Ctrl variants | Interactive sample | Confirmed movement in a supported editor only. A new or idle position may need a first step to establish its origin. |
| Shift and Ctrl+Shift selection, mouse selection | Grow or retract on the page | Requires approved selection geometry. No text is read. Missing, stale or moved geometry discards the decoration. |
| Page Up and Page Down | Change sample page | Brief directional edge sweep in supported apps with permission. Modified Page chords are skipped. |

Right-click the star and choose **Typing magic → Caret movement (arrows)**. Keep selection and drag effects enabled for the outline. Each theme uses the same 146 ms arrow stroke, 205 ms jump and 255 ms page sweep. Repeats steer one stroke. The outline settles after 850 ms. None of this adds charge or sound. See [navigation timing](../src/Effects/NavigationMotion.cs), [input decisions](../src/Effects/DesktopNavigation.cs), [selection](../src/Effects/SelectionGlow.cs) and [artwork](../src/Themes/NavigationArt.cs).

Notepad, Notepad++ and WordPad use a confirmed native caret. In Windows Terminal and Preview, [Left/Right and Ctrl+Left/Right](../src/Effects/TerminalNavigation.cs) follow confirmed movement on the same line in the same pane. The first press after a pause may establish the starting position. Up/Down, Shift selections and line wraps skip the terminal trail.

Known browsers, terminals and VS Code can receive plain Page Up/Down. Wisp observes an approved Page key. It cannot tell whether the application actually scrolled. The original short selection fade is available with navigation off.

## Change an effect

Start with the Windows folder in the table. Its `Design.cs` connects the shared action names to that theme’s own artwork. [Create a theme](CREATE-A-THEME.md) has a method-by-method map, a starter and a reusable brief. See [sound](SOUND.md) for the cue timings and [build instructions](BUILD.md) for updating browser replays.

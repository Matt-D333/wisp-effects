# Themes and effects

[Write a line in the playground](https://matt-d333.github.io/wisp-effects/), then switch themes. Your words stay in place. To share an effect from the website, copy the address after choosing a theme and replay. It opens with sound off and an empty writing box. Try **Charge & release** for the edges or **Spellbook** for the 13 Windows replays in each theme.

Try six themes in the browser. Windows also includes **Yuletide**. In the Windows studio, pick a tile, try **Colours** below the practice box, then press **Full charge** and **Enter**.

![Yuletide in the Windows studio, with all seven themes, the Colours button and a fully lit garland](showcase/Studio.png)

| Try a theme | Watch for | Windows artwork | Browser brush |
| --- | --- | --- | --- |
| [Magic](https://matt-d333.github.io/wisp-effects/#write/magic) | A glint of gold on the letter. Violet threads unwind at the edges. | `src/Themes/Magic/` | [magic.js](play/themes/magic.js) |
| [Wildfire](https://matt-d333.github.io/wisp-effects/#write/warlord) | Heat climbs the frame. Embers fly as you type and cool as you erase. | `src/Themes/Warlord/` | [warlord.js](play/themes/warlord.js) |
| [Matrix Glitch](https://matt-d333.github.io/wisp-effects/#write/glitch) | Fine tracks and broken signals resolve into a pulse of green. | `src/Themes/Glitch/` | [glitch.js](play/themes/glitch.js) |
| [Blossom](https://matt-d333.github.io/wisp-effects/#write/blossom) | Flowers open under new letters. Release a full charge to scatter the petals and lift a silk moth off its branch. | `src/Themes/Blossom/` | [blossom.js](play/themes/blossom.js) |
| [Kaleidoscope](https://matt-d333.github.io/wisp-effects/#write/kaleidoscope) | A ribbon folds through itself and turns inside out on Enter. | `src/Themes/Kaleidoscope/` | [kaleidoscope.js](play/themes/kaleidoscope.js) |
| [Monsoon](https://matt-d333.github.io/wisp-effects/#write/monsoon) | Drops splash under each letter. Erasing sends up two jets. Rain breaks into rolling waves on Enter. | `src/Themes/Monsoon/` | [monsoon.js](play/themes/monsoon.js) |
| [Yuletide](../src/Themes/Christmas/Design.cs) | Each letter hangs an ornament. Press Enter to shake snow from the garland. | `src/Themes/Christmas/` | Windows only |

## Colours and saved palettes

Open **Colours** in any theme. Pick one of six starting looks, then move the two hue sliders. Try changing the **Sparks** in Magic while keeping the **Aura** violet. In Kaleidoscope, change **Reflections** to see the folds catch a different colour. **Colour strength** takes the whole effect from silver to full colour.

<p>
  <img src="showcase/Colours.png" width="420" alt="Glacier in the Wildfire editor with two hues, strength and the My palettes controls">
</p>

### On Windows

1. Right-click the star by the clock and choose **Colours**. You can also open it next to the theme in **Settings** or below the practice area in **Theme studio**.
2. When you like a mix, choose **Save as…**, give it a name and select **Add**. Try another mix and save that one too.
3. Pick the one you want under **My palettes** and choose **Use colours**. In **Theme studio**, also confirm with **Use this theme** or **Start Wisp**.

Each theme remembers its current colours and up to 128 named palettes. Changing a slider leaves the saved copy intact. Select a saved palette to **Rename** or **Remove** it. **Original** brings back the starting artwork and keeps your collection. **Cancel** discards changes made since opening Colours.

To carry your settings into a new release, follow **Settings → Workspace → Keep settings**. Previous Wildfire mixes still work. The optional [Windows pointers](showcase/Pointers.png) have fixed colours of their own.

### In the playground

Open **Colours** above the writing box or replay. On a larger screen you can also click a dot to try that preset immediately. Use the arrow keys to step between dots. Expand **My palettes** to name a mix for this visit. Choose **Use colours** to apply it. The list lasts until you leave or reload the page.

For later, tick **Add colours to the link**, choose **Use colours** and bookmark the result. The link contains the three colour values. Your name for the mix stays private. Try [Magic in Frost](https://matt-d333.github.io/wisp-effects/#write/magic?colours=218-175-100), [Wildfire in Glacier](https://matt-d333.github.io/wisp-effects/#write/warlord?colours=226-178-100) or [Kaleidoscope in Flare](https://matt-d333.github.io/wisp-effects/#charge/kaleidoscope?colours=327-51-100). Enter the same three values in the Windows editor to match a mix.

## Find an effect on Windows

From the tray star, open **Settings → Effects**. Choose what reacts, then open **Practice** to try a line of text. The controls stay in the same place across themes.

<p>
  <img src="showcase/Effects.png" width="48%" alt="Windows Effects tab with Typing magic, Cursor magic, Spell magic and Desktop">
  <img src="showcase/Practice.png" width="48%" alt="Practice tab with a sample line, its live glow, intensity controls and the light page switch">
</p>

Still using **2.0.0**? Its arrow switch lives under **Typing and pointer → Silent text navigation**. The grouped controls below are available from **2.1.0** onwards.

| Group | Controls |
| --- | --- |
| **Typing magic** | New letters, Backspace / Delete, Caret movement (arrows), Text selection, Charge while typing, Release on Enter |
| **Cursor magic** | Pointer trail, Clicks, Vary each click, Drag trail, Scroll, Cross displays |
| **Spell magic** | Copy and paste, Undo, Save, Switch apps |
| **Desktop** | Taskbar artwork. Right-click the tray star and open **Desktop → Performance HUD** for the optional panel. |

**Text selection** uses **Drag trail**. **Release on Enter** uses **Charge while typing**. **Vary each click** requires **Clicks**. Sound has its own switches and starts off.

## Practice and desktop

In the Windows studio and Settings, **Ctrl+Tab** moves to the next page and **Ctrl+Shift+Tab** moves back. **Escape** stops a replay. In the practice box, **Escape** clears the sample. Switching pages or leaving the window clears it too. Switching theme in the same box keeps your example.

On Windows, right-click the star and choose **Theme studio…** to compare themes. **Use this theme** applies just the theme. Open **Settings…** to change the saved intensity, sound and app rules. **Spellbook…** opens the replay list. The [optional pointer pack](../cursors/READ%20ME.txt) works separately.

- **Practice** lets you type and erase your own sample. Move through it with the arrows or Ctrl+Left and Ctrl+Right. The trail stays silent and adds no charge. Press **Enter** to release the charge without losing the words. **Shift+Enter** starts a new line. **Light page** and **Dark page** help compare the same phrase. **Full charge** skips the climb. **Fast replay** runs the same fictional sequence in every theme. **Clear** erases the sample.
- **Desktop** needs an approved position to mark letters and exposed rectangles to outline a selection. App switches can briefly hide the edges. Two-finger scrolling depends on the device. Taskbar artwork needs visible gaps. The HUD shows live readings only when enabled.
- **Browser** lets you type, delete, select a phrase and move with the arrows or Ctrl+arrows in its own box. Home and End jump to a line boundary. Try Page Up and Page Down in a longer sample. Quick charge starts on. Turn it off under **Effects and sound settings** to compare with desktop timing. The gallery replays are recorded from synthetic Windows scenes. Some effects flash.

The selected intensity stays highlighted. When your battery or reduced-motion preference activates Whisper, the status shows why. Your selected intensity returns when the limit clears.

## Scroll

On Windows, scroll once in each direction. Two trails move past the pointer, leaving the centre clear. The next turn of the wheel can reverse them straight away. Open **Spellbook → Scroll** to watch at a larger scale, or compare [Blossom’s falling petals](https://matt-d333.github.io/wisp-effects/#book/blossom/lightning) with [Monsoon’s streams](https://matt-d333.github.io/wisp-effects/#book/monsoon/lightning) in the browser.

## Compare the Save effect

Each image opens the corresponding replay. Wisp reacts to **Ctrl+S** while your app handles the save.

<p align="center">
  <a href="https://matt-d333.github.io/wisp-effects/#book/magic/seal"><img src="showcase/magic.png" width="15%" alt="Magic · A golden seal held in a violet thread"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/warlord/seal"><img src="showcase/warlord.png" width="15%" alt="Wildfire · A crown of fire and flying sparks"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/glitch/seal"><img src="showcase/glitch.png" width="15%" alt="Matrix Glitch · A circuit locks into place"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/blossom/seal"><img src="showcase/blossom.png" width="15%" alt="Blossom · A pressed flower opens between gold leaves"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/kaleidoscope/seal"><img src="showcase/kaleidoscope.png" width="15%" alt="Kaleidoscope · A ribbon folds into a luminous knot"></a>
  <a href="https://matt-d333.github.io/wisp-effects/#book/monsoon/seal"><img src="showcase/monsoon.png" width="15%" alt="Monsoon · A sunset reflected inside a water droplet"></a>
</p>

## Charge and release

The [practice editor](../src/App/PracticeEditor.cs) sends [Practice](../src/App/Practice.cs) a pulse and a cell position for each edit. Desktop input uses activity notifications, which can arrive at a different rate. [Charge](../src/Effects/Charge.cs) combines typing speed and duration. Nine pulses and enough remaining energy arm Enter. Backspace or Delete lets the light fade without adding charge. Shift+Enter leaves it unspent.

[The edge renderer](../src/Drawing/EdgeRenderer.cs) carries the shape and rhythm of the last charged frame into the release. New light can gather while the last release fades.

## Caret movement (arrows)

**Try it in your browser.** Type two lines in Write or Charge & release. Move with the arrows, jump a word with Ctrl+Right or extend a selection with Shift+Left. Home and End follow the actual caret. Page Up and Page Down give a short sweep when the page moves. The effects stay in the writing box, add no charge and make no sound.

| Action | Practice | Desktop |
| --- | --- | --- |
| Arrows, Ctrl+arrows in either axis, Home, End and their Ctrl variants | Interactive sample | Confirmed movement in a supported editor only. A new or idle position may need a first step to establish its origin. |
| Shift and Ctrl+Shift selection, mouse selection | Grow or retract on the page | Requires approved selection geometry. No text is read. Missing, stale or moved geometry discards the decoration. |
| Page Up and Page Down | Change sample page | Brief directional edge sweep in supported apps with permission. Modified Page chords are skipped. |

Caret movement starts on when you enable desktop effects. A saved choice to turn it off carries over with your preferences. Change it in **Settings → Effects → Typing magic → Caret movement (arrows)**. Try the **Arrow keys** page in Studio to preview it with desktop effects off. Keep selection and drag effects enabled for the outline. Each theme uses the same 230 ms arrow stroke, 320 ms word jump and 255 ms page sweep. Arcane and Unleashed add a brief accent where the caret lands. Whisper keeps a single quiet trail. Repeats steer one stroke. The outline settles after 850 ms. None of this adds charge or sound. See [navigation timing](../src/Effects/NavigationMotion.cs), [input decisions](../src/Effects/DesktopNavigation.cs), [selection](../src/Effects/SelectionGlow.cs) and [artwork](../src/Themes/NavigationArt.cs).

Notepad, Notepad++ and WordPad use a confirmed native caret. In Windows Terminal and Preview, [Left/Right and Ctrl+Left/Right](../src/Effects/TerminalNavigation.cs) follow confirmed movement on the same line in the same pane. The first press after a pause may establish the starting position. Up/Down, Shift selections and line wraps skip the terminal trail.

Known browsers, terminals and VS Code can receive plain Page Up/Down. Wisp observes an approved Page key. It cannot tell whether the application actually scrolled. The original short selection fade is available with navigation off.

## Change an effect

Start with the Windows folder in the table. Its `Design.cs` connects the shared action names to that theme’s own artwork. [Create a theme](CREATE-A-THEME.md) has a method-by-method map, a starter and a reusable brief. See [sound](SOUND.md) for the cue timings and [build instructions](BUILD.md) for updating browser replays.

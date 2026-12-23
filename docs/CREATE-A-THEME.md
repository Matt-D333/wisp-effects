# Create a Windows theme

A theme owns the artwork and sound for the same actions everyone uses. Start by sketching what appears when someone types a letter, what disappears on Delete, and how a paragraph ends. Use those motions to decide how the rest of the theme should feel.

## Run an example

Use [the Windows build environment](BUILD.md#from-a-windows-laptop) in a trusted source checkout. In WSL, run these commands from the repository root.

```sh
python3 -B tools/themes.py new TidePool
python3 -B tools/build.py studio
```

Open `.build/studio/ThemeStudio.exe` from Windows and pick **TidePool**. You can also pass the folder name as the first argument. Type a few words in **Practice**, erase a letter, try Ctrl+Left and press **Full charge** then **Enter**. Switch to Magic or Kaleidoscope and compare the same words on a light page. Studio starts muted, ignores your desktop settings and closes with **Done**.

## Iterate on one design

Close the preview and rerun `python3 -B tools/build.py studio` after each edit. C# drawings always recompile. The build checks its cached sounds and artwork by content. Changing one theme’s sound or seed rebuilds just that sound bank. The separate Studio cache under `.build/studio/assets` can be regenerated at any time. The release build still regenerates and verifies the complete set.

**Review source before building it.** A theme includes C# that becomes part of Wisp and Python that runs when you build the artwork. Treat it like any other code contribution. There is no runtime theme installer.

## Edit one folder

| In `src/Themes/TidePool/` | What to change |
| --- | --- |
| `Design.cs` | Give the theme a name, palette, sample word and captions. Replace the starter drawings. Split them across partial classes when that makes a design easier to follow. |
| `sound.py` | Write `voice(rng, n, i, side)` for each voice in the [sound bank](SOUND.md). Return exactly `n` samples. |
| `theme.json` | Keep format version 1. Set the order in Studio and the seed for repeatable audio. The folder name is the saved identity. |
| Optional `card.jpg` | Add a landscape illustration for the tile. Keep the left side clear for text. Without one, Studio draws your Save gesture and charged edge. |

The [catalogue](../tools/theme_catalog.py) registers the folders in the [source list](../tools/source-files.txt). These commands inspect file names and metadata without running any theme code.

| From the repository root | What it does |
| --- | --- |
| `python3 -B tools/themes.py list` | Show the Windows picker order. |
| `python3 -B tools/themes.py check TidePool` | Find forgotten files or stale names. Omit the name to check every folder. |
| `python3 -B tools/themes.py sync TidePool` | Update the list for this folder after reviewing added, renamed or removed files. |
| `python3 -B tools/themes.py unlist TidePool` | Remove the entries after you move a trial folder out of the tree. |

## Find an action

| In Settings | In a new design |
| --- | --- |
| Typing magic · New letters and Backspace / Delete | `DrawLetters` receives a position and cell size. Use `writing` to distinguish insertion from removal. `DrawPracticeMark` draws the placeholder in Studio. |
| Typing magic · Caret movement and Text selection | `DrawCaretMovement`, optional `DrawCaretLanding` and `DrawSelectionLine` |
| Typing magic · Charge while typing and Release on Enter | `DrawCharge` uses one continuous wave of energy. At the start of release the shape should still match the last charged frame. |
| Cursor magic · Pointer trail and Drag trail | `DrawPointerTrail` and `DrawDragTrail` |
| Cursor magic · Clicks, Scroll and Cross displays | `DrawGesture` receives a [GestureKind](../src/Drawing/GestureClips.cs), including six click variants. |
| Spell magic · Copy and paste, Undo, Save and Switch apps | `DrawGesture` handles the shortcuts. `DrawAppSwitch` paints the strip for Alt+Tab. |
| Desktop · Taskbar artwork and performance panel | `DrawTaskbar`, optional `DrawTaskbarLine` and `DrawPerformanceIcon` |

The [starter](../tools/starter/Design.cs.in) implements [VectorDesign](../src/Themes/VectorDesign.cs). The [shared drawing interface](../src/Themes/ThemeDesign.cs) also supports pre-rendered clips. The [settings groups](../src/App/EffectGroups.cs) and [preview names](../src/App/EffectPreview.cs) belong to Wisp. Keep **Save** as the action. Give its appearance a name in `Caption(Effect.Save, …)`.

Keep timing, input, permissions and preferences in Wisp. Draw from the supplied values. Edges may be drawn concurrently. Avoid shared mutable state, per-frame asset loading, background tasks and work after an effect ends. Exercise quiet mode and leave text readable on both light and dark backgrounds.

### Connect the corners

At full charge, the top and bottom strips own the corners. The side strips start at the inner edge of each corner. In a vector theme, use `c.Rim` to meet the next strip, even when the release grows deeper. Look for gaps in the studio at a small window size as well as on a full display.

The default release lifts the edge in waves. If you already draw the whole movement, override `LiftInWaves` to return `false`, as [Kaleidoscope](../src/Themes/Kaleidoscope/Design.cs) does. Compare the first frame with the charged pose. A browser brush must make the same choice in its own drawing code.

## Optional controls and browser artwork

### Let people change the colours

For fixed artwork, keep the default [ThemeDesign](../src/Themes/ThemeDesign.cs). For editable colours, follow the small `Palette` declaration at the top of [Magic](../src/Themes/Magic/Design.cs). Name two hues that stand out in your theme and supply their original angles plus five presets. Avoid identical and opposite source hues. Wisp adds **Original**, a strength slider and the named palette controls. Keep the folder ID stable so saved mixes carry over.

[ColourPalette](../src/Themes/ColourPalette.cs) handles the edge buffers and the shared drawing tools. For direct drawing, use `PaintColour` with a `Color` or `Hue` with packed RGB. Apply the colour once. If your art already generates its own colour ramp, follow [Wildfire](../src/Themes/Warlord/Colours.cs) and override `WithColours`. Try the original, a different hue pair and zero strength to spot any marks that keep their old colours.

A browser edition also needs its own [brush](play/themes/warlord.js). The [navigation renderer](play/navigation.js) uses the brush’s `caret` colours and `mark` function. The optional `selection` function decorates line rectangles. Check both writing surfaces, reduced motion and the offline copy with `python3 -B tools/build.py galleries`.

## Check the result

```sh
python3 -B tests/theme_catalog_check.py
python3 -B tools/build.py all --ci
```

In Studio, compare the same phrase on both surfaces at Whisper and Unleashed. Try fast corrections, replay the release and check that the charge clears without hiding the text. Test **Arrow keys**, the **Spellbook** actions and a switch to another theme mid-effect. Keep the same controls and shortcuts across themes.

Review the synthetic pictures in `.build/tests/` and listen at low volume. Stage your folder and `tools/source-files.txt` together, then run `python3 -B tools/audit.py`. A Windows theme can stand alone. The [browser playground](BUILD.md#changing-the-visuals) needs its own JavaScript brush, card, audio and recorded previews. Optional Windows cursor files are separate too.

## Brief for a contributor or agent

> Create an original Windows theme called **TidePool**. Begin with the starter. Make new letters feel like a drop touching still water, deletion a receding ripple and Enter the same wave cresting. Cover every action in the table. Keep your work in the new folder and its source-list entries. Use synthetic previews, check all three intensities and include a light and dark example. Return the source, what you tested and what still needs a human look or listen. Leave desktop activation and publication to the maintainer.

# Create a Windows theme

A theme owns the artwork and sound for the same actions everyone uses. Start by sketching what appears when someone types a letter, what disappears on Delete, and how a paragraph ends. Use those motions to decide how the rest of the theme should feel.

## Run an example

Use [the Windows build environment](BUILD.md#from-a-windows-laptop) in a trusted source checkout. In WSL, run these commands from the repository root.

```sh
python3 -B tools/themes.py new TidePool
python3 -B tools/build.py studio
```

Open `.build/studio/ThemeStudio.exe` from Windows. Pick **TidePool** or pass the exact name when starting the executable. Try **Fast replay**, **Light page**, **Arrow keys** and **Spellbook**. Studio starts muted and closes with **Done**. It does not start desktop mode or load your saved settings.

**Review source before building it.** A theme includes C# that becomes part of Wisp and Python that runs when you build the artwork. Treat it like any other code contribution. There is no runtime theme installer.

## Edit one folder

| In `src/Themes/TidePool/` | What to change |
| --- | --- |
| `Design.cs` | Give the theme a name, palette, sample word and captions. Replace the starter drawings. Split them across partial classes when that makes a design easier to follow. |
| `sound.py` | Write `voice(rng, n, i, side)` for each voice in the [sound bank](SOUND.md). Return exactly `n` samples. |
| `theme.json` | Keep format version 1. Set the order in Studio and the seed for repeatable audio. The folder name is the saved identity. |
| Optional `card.jpg` | Add a landscape illustration for the tile. Keep the left side clear for text. Without one, Studio draws your Save gesture and charged edge. |

Run `python3 -B tools/themes.py sync TidePool` after adding or renaming files, then rebuild Studio. For edits to existing code, just rebuild Studio. The [catalogue](../tools/theme_catalog.py) registers the folders in the [source list](../tools/source-files.txt) when compiling. Use `python3 -B tools/themes.py list` to see their order. To remove your own trial, move its folder out of the source tree and use `python3 -B tools/themes.py unlist TidePool`.

## Find an action

| In Settings | In a new design |
| --- | --- |
| Typing magic · New letters and Backspace / Delete | `DrawLetters` receives a position and cell size. Use `writing` to distinguish insertion from removal. `DrawPracticeMark` draws the placeholder in Studio. |
| Typing magic · Caret movement and Text selection | `DrawCaretMovement` and `DrawSelectionLine` |
| Typing magic · Charge while typing and Release on Enter | `DrawCharge` uses one continuous wave of energy. At the start of release the shape should still match the last charged frame. |
| Cursor magic · Pointer trail and Drag trail | `DrawPointerTrail` and `DrawDragTrail` |
| Cursor magic · Clicks, Scroll and Cross displays | `DrawGesture` receives a [GestureKind](../src/Drawing/GestureClips.cs), including six click variants. |
| Spell magic · Copy and paste, Undo, Save and Switch apps | `DrawGesture` handles the shortcuts. `DrawAppSwitch` paints the strip for Alt+Tab. |
| Desktop · Taskbar artwork and performance panel | `DrawTaskbar`, optional `DrawTaskbarLine` and `DrawPerformanceIcon` |

The [starter](../tools/starter/Design.cs.in) implements [VectorDesign](../src/Themes/VectorDesign.cs). The [shared drawing interface](../src/Themes/ThemeDesign.cs) also supports pre-rendered clips. The [settings groups](../src/App/EffectGroups.cs) and [preview names](../src/App/EffectPreview.cs) belong to Wisp. Keep **Save** as the action. Give its appearance a name in `Caption(Effect.Save, …)`.

Keep timing, input, permissions and preferences in Wisp. Draw from the supplied values. Edges may be drawn concurrently. Avoid shared mutable state, per-frame asset loading, background tasks and work after an effect ends. Exercise quiet mode and leave text readable on both light and dark backgrounds.

## Check the result

```sh
python3 -B tests/theme_catalog_check.py
python3 -B tools/build.py all --ci
```

Review the synthetic pictures in `.build/tests/` and listen at low volume. Stage your folder and `tools/source-files.txt` together, then run `python3 -B tools/audit.py`. A Windows theme can stand alone. The [browser playground](BUILD.md#changing-the-visuals) needs its own JavaScript brush, card, audio and recorded previews. Optional Windows cursor files are separate too.

## Brief for a contributor or agent

> Create an original Windows theme called **TidePool**. Begin with the starter. Make new letters feel like a drop touching still water, deletion a receding ripple and Enter the same wave cresting. Cover every action in the table. Keep your work in the new folder and its source-list entries. Use synthetic previews, check all three intensities and include a light and dark example. Return the source, what you tested and what still needs a human look or listen. Leave desktop activation and publication to the maintainer.

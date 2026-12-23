# How a keystroke becomes light

Wisp draws in transparent Windows layers. The editor keeps focus. Typing is a useful example of how the pieces fit together.

1. [Program](../src/App/Program.cs) allows one desktop instance per Windows session. A [new profile](../src/App/Welcome.cs) opens the [studio](../src/App/Studio.cs) and asks before enabling desktop effects. [Installation](../src/App/Installation.cs) gives [Preferences](../src/App/Preferences.cs) the path for this edition. Portable settings live next to the executable. The Store package uses per-user local app data. A failed identity or storage check leaves desktop effects off.
2. [TrayApp](../src/App/Tray.cs) owns a Windows Forms timer and dispatches updates. [FocusRules](../src/Desktop/FocusRules.cs) checks the foreground app and pauses when it cannot identify the owner. Pause closes [local input gates](../src/Input/InputRegistration.cs) before Windows is asked to detach the listeners. A failed removal is shown in the tray and retried.
3. [Rhythm](../src/Input/Keyboard.cs) receives the notification that a keyboard event happened. It caps the number of pulses consumed in a tick and samples Enter and modifier states. The keyboard packet stays unread. [FieldGuard](../src/Input/FieldGuard.cs) checks protected fields separately from the visual switches and gates a bounded batch of activity against the current window and focus. New focus invalidates old results. A second bounded count keeps pulses after Enter in the next paragraph when a reply is slow.
4. [Charge](../src/Effects/Charge.cs) combines short-term typing speed with sustained activity. [ChargeDisplay](../src/Effects/ChargeDisplay.cs) holds the active charge, freezes its phase at release and advances the decay. An ordinary window handoff hides the layers, silences sound and advances the same envelope without input. If the target fails the privacy or app rules, the envelope resets. Neither Backspace nor Delete adds charge. An approved batch applies the previous paragraph’s final pulses before spending charge.
5. [EdgeRenderer](../src/Drawing/EdgeRenderer.cs) paints four narrow edge regions. The [themes](THEMES.md) share the charge timing and use their own release artwork. The top and bottom strips own the corners. The side strips meet them at the standing rim. After the first release frame, [ReleaseShape](../src/Drawing/ReleaseShape.cs) can taper and lift the light in waves. Wildfire, Matrix Glitch and Kaleidoscope set `LiftInWaves` to false to preserve their own motion. Browser brushes opt into the matching lift through [Surface](play/surface.js). [Layer](../src/Desktop/Layer.cs) owns the native bitmap and window, reuses buffers and presents pixels without taking focus.
6. [EffectSettings](../src/App/EffectSettings.cs) sends timing, energy and release strength to the [sound worker](../src/Sound/SoundTrack.cs) if enabled. The [mixer](../src/Sound/SoundMixer.cs) combines the [offline samples](SOUND.md) in short blocks and lets the device close after the tail.
7. In the [edge tests](../tests/PerimeterTests.cs) the final charged frame is compared with the first release frame. The [charge simulation](../tests/ChargeTests.cs) checks slow, fast and interrupted typing.

## Privacy invariants

- **Activation and pausing.** Ask before first enabling desktop input. Close the local input gates and silence effects on pause, even if Windows takes time to remove a listener. A held shortcut must be released before it fires again.
- **Limited input.** Count keyboard notifications without decoding the packets. Sample only the key states the enabled features need. Use caret and selection geometry. Never collect text from another app, clipboard contents, window titles or screenshots.
- **Field and focus checks.** Require two explicit non-password results for the same control before using typing effects, caret geometry or sound. Drop stale work when focus or ownership changes. Keep excluded apps and unidentified owners quiet.
- **Local data and sound.** Save preferences only. Keep input history out of files and the desktop app offline. Sound starts off and receives timing and effect cues only.
- **Windows practice.** Keep the sample in the local editor. Clear it and its undo history when leaving the page. Pass edit types and positions to the renderer.
- **Browser practice.** Keep practice text in the page. Never put it in the address, persistent storage or a request. The offline Spellbook must work without a connection.

See [the privacy guide](../PRIVACY.md) for platform limits and [the check map](../AGENTS.md#privacy-review) for the tests behind each rule.

## How an effect gets its name

[EffectGroups](../src/App/EffectGroups.cs) puts the same switches in Settings and the tray. [EffectPreview](../src/App/EffectPreview.cs) names the actions in Studio, the Spellbook and the browser catalogue. A theme supplies a caption, a description, graphics and sound. Changing a caption leaves the trigger, saved preference key and shared link intact.

[Create a theme](CREATE-A-THEME.md) maps the controls to drawing methods. [The catalogue builder](../tools/theme_catalog.py) uses the source manifest to generate the list of compiled themes in `.build/Themes.g.cs`. Existing themes and new designs follow the same path. Windows loads embedded resources. The browser has a separate set of brushes.

## How colours carry over

[Preferences](../src/App/Preferences.cs) uses the theme folder ID, so a display name can change. For example, Wildfire uses `Colour.Warlord` for the active mix and `Palette.Warlord.<name>` for a saved one. The [recipe](../src/Themes/ColourRecipe.cs) contains two hue angles from 0 to 359 and strength from 0 to 100. Missing or invalid colours fall back to the original design.

[Colours](../src/App/Settings/ColourEditor.cs) previews a separate artist and a copy of [the saved collection](../src/App/SavedPalettes.cs). Only confirmation applies the edits. Studio keeps its own draft until the user confirms the theme. Names come from Wisp’s own [palette dialog](../src/App/Settings/PaletteName.cs).

[ColourPalette](../src/Themes/ColourPalette.cs) maps two source hues onto the chosen pair while preserving neutral light and opacity. Original colours skip this step. Wildfire uses its [precomputed ramp](../src/Themes/Warlord/Colours.cs) instead. The exporter takes names, values and labels for the built-in presets from the Windows source. The [browser editor](play/colours.js) applies a matching filter to the artwork and the recorded clips. Its [named palettes](play/palettes.js) live in memory. A bookmark can include the three validated numbers.

## Where a sample goes

- **Practice in Windows** uses a [local text box](../src/App/PracticeEditor.cs) shared by [Studio](../src/App/Studio.cs) and [Settings](../src/App/Settings/SettingsWindow.cs). The editor draws its own text. Only actions and local rectangles go to [Practice](../src/App/Practice.cs). The [replay](../src/App/Rehearsal.cs) has its own synthetic sequence. Leaving the page clears the text and its undo history.
- **Desktop mode** uses the timing and position path above. It has no need for the sample text. A new theme implements [drawing methods](../src/Themes/ThemeDesign.cs) and provides a sound bank. It gets no keyboard packet or editor reference from Wisp.
- **Browser practice** uses the page's own editor. Write shows typing and deletion. Charge & release adds the edge animation. Spellbook replays clips by stable action key. The [exporter](../spellbook/media.py) joins that key to the native scene, so reordering the list preserves clip, sound and shared URL.

## Where to start

| Change | Start here | Check it with |
| --- | --- | --- |
| Focus, pause and privacy | [Field guard](../src/Input/FieldGuard.cs), [tray](../src/App/Tray.cs) | [Switches and removal failures](../tests/SafetyTests.cs), [foreground policy](../tests/FocusRulesChecks.cs) |
| Practice editing and keyboard behaviour | [Practice editor](../src/App/PracticeEditor.cs), [shared window controls](../src/App/Folio.cs) | [Edit tests](../tests/PracticeChecks.cs), [Studio tests](../tests/StudioChecks.cs) |
| App exceptions | [Workspace](../src/App/Settings/WorkspacePage.cs), [foreground rules](../src/Desktop/FocusRules.cs) | [Rule changes](../tests/TrayChecks.cs), [exclusions](../tests/FocusRulesChecks.cs) |
| Add a theme | [Creator guide](CREATE-A-THEME.md), [starter](../tools/starter/Design.cs.in), [file registration](../tools/themes.py) | [Catalogue tests](../tests/theme_catalog_check.py), [per-theme sound](../tests/ThemeSoundChecks.cs) |
| First launch and desktop controls | [Studio](../src/App/Studio.cs), [Settings](../src/App/Settings/SettingsWindow.cs), [tray commands](../src/App/TrayCommands.cs) | [Tray tests](../tests/TrayChecks.cs) |
| Theme colours, saved palettes and upgrades | [Colour editor](../src/App/Settings/ColourEditor.cs), [browser controls](play/colours.js) | [Settings and rendering](../tests/ColourChecks.cs), [saved palettes](../tests/PaletteChecks.cs), [browser checks](../tests/checkbook.cjs) |
| Theme artwork | [Shared edges](../src/Themes/EdgeCanvas.cs), [theme profiles](../src/Themes/Themes.cs) | [Frame checks](../tests/ThemeFrames.cs) |
| Optional navigation | [Desktop navigation](../src/Effects/DesktopNavigation.cs), [Terminal](../src/Effects/TerminalNavigation.cs) | [Editor checks](../tests/NavigationGuardChecks.cs), [Terminal checks](../tests/TerminalNavigationChecks.cs) |
| Sound and charge | [Mixer](../src/Sound/SoundMixer.cs), [Magic](../art/sound.py), [other themes](../art/theme_sound.py) | [Mixer tests](../tests/SoundTests.cs) |
| Touchpad and selection | [Touchpad reports](../src/Input/Mouse.cs), [selection lines](../src/Effects/SelectionGlow.cs) | [Geometry checks](../tests/InputEffectsTests.cs) |
| A shortcut or wheel action | [InteractionEffects](../src/Effects/InteractionEffects.cs), [Keyboard](../src/Input/Keyboard.cs), [Mouse](../src/Input/Mouse.cs) | [Shortcut and pacing checks](../tests/InteractionChecks.cs) |
| A glow, click or indexed clip | [Art generator](../art/forge.cpp), [Clip library](../src/Drawing/GestureClips.cs) | [Frame continuity](../art/continuity.cpp), [motion checks](../art/verify.py) |
| A ribbon or dust trail | [Pointer field](../src/Effects/PointerField.cs), [Drag trail](../src/Effects/DragTrail.cs) | [Drag tests](../tests/DragTests.cs) |
| A caret effect | [Caret locator](../src/Input/CaretLocator.cs), [Letter effects](../src/Effects/LetterEffects.cs) | [Synthetic edits](../tests/LetterTests.cs) |
| Taskbar art | [Taskbar layout](../src/Desktop/TaskInlay.cs), [Artwork](../src/Drawing/TaskbarArt.cs) | [Layout checks](../tests/TaskInlayChecks.cs) |
| GPU temperature or usage | [Metrics](../src/Desktop/Metrics.cs), [HUD](../src/Drawing/PerformanceHud.cs) | [HUD checks](../tests/MeterTests.cs) |
| A cursor | [Moonsteel](../cursors/moonsteel.py), [Wildfire](../cursors/wildfire.py), [themed pointers](../cursors/pointers.py) | [Binary checks](../cursors/inspect_set.py), [Windows loader](../cursors/Check-Windows.cs) |

## One gallery, two ways to try it

The [Windows previews](../src/App/SpellPreview.cs) paint [synthetic scenes](../src/Drawing/SpellScenes.cs). [WebRender](../spellbook/WebRender.cs) uses the same framing and timing to export each movie and its poster. The [browser gallery](play/gallery.js) loads a clip on Play.

In the [playground](index.html), the [editor](play/app.js) locates letters in the page's own writing box. [Ink](play/ink.js), [caret movement](play/navigation.js) and [charge](play/charge.js) hand coordinates and timing to the selected [brush](play/themes/magic.js). The [comparison test](../tests/parity.cjs) runs desktop-paced charge through both implementations. The [packager](../spellbook/standalone.py) embeds the same editor and media in one offline file.

See [themes](THEMES.md) for the brush files, [building](BUILD.md) for commands and [privacy](../PRIVACY.md) for the input boundaries.

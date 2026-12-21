# How a keystroke becomes light

Wisp draws in transparent Windows layers. The editor keeps focus. Typing is a useful example of how the pieces fit together.

1. [Program](../src/App/Program.cs) holds one instance per Windows session. [Welcome](../src/App/Welcome.cs) asks before enabling effects. [Preferences](../src/App/Preferences.cs) saves switches next to the executable.
2. [TrayApp](../src/App/Tray.cs) owns a Windows Forms timer and dispatches updates. [FocusRules](../src/Desktop/FocusRules.cs) checks the foreground window. Pause closes [local input gates](../src/Input/InputRegistration.cs) before Windows is asked to detach the listeners. A failed removal is shown in the tray and retried.
3. [Rhythm](../src/Input/Keyboard.cs) receives the notification that a keyboard event happened. It caps the number of pulses consumed in a tick and samples Enter and modifier states. The keyboard packet stays unread. [FieldGuard](../src/Input/FieldGuard.cs) checks protected fields separately from the visual switches and gates a bounded batch of activity against the current window and focus. New focus invalidates old results. A second bounded count keeps pulses after Enter in the next paragraph when a reply is slow.
4. [Charge](../src/Effects/Charge.cs) combines short-term typing speed with sustained activity. [Aurora](../src/Effects/Aurora.cs) holds the active charge, freezes its phase at release and advances the decay. An ordinary window handoff hides the layers, silences sound and advances the same envelope without input. If the target fails the privacy or app rules, the envelope resets. Backspace never supplies a pulse. An approved batch applies the previous paragraph’s final pulses before spending charge.
5. [Starlight](../src/Drawing/Starlight.cs) paints four narrow edge regions. Starfall starts from their charged appearance. [Layer](../src/Desktop/Layer.cs) owns the native bitmap and window, reuses buffers and presents pixels without taking focus.
6. [MagicOptions](../src/App/MagicOptions.cs) sends timing, energy and release strength to the [sound worker](../src/Sound/SoundTrack.cs) if enabled. The [mixer](../src/Sound/MagicMix.cs) combines the [offline samples](SOUND.md) in short blocks and lets the device close after the tail.
7. In the [edge tests](../tests/PerimeterTests.cs) the final charged frame is compared with the first release frame. The [charge simulation](../tests/ChargeTests.cs) checks slow, fast and interrupted typing.

## Where to start

| Change | Start here | Check it with |
| --- | --- | --- |
| Focus, pause and privacy | [Field guard](../src/Input/FieldGuard.cs), [tray](../src/App/Tray.cs) | [Synthetic switches and removal failures](../tests/SafetyTests.cs) |
| First launch and desktop controls | [Introduction](../src/App/Welcome.cs), [Spellbook](../src/App/SpellbookPanel.cs), [tray commands](../src/App/TrayCommands.cs) | [Tray tests](../tests/TrayChecks.cs) |
| Sound and charge | [Mixer](../src/Sound/MagicMix.cs), [offline synthesis](../art/sound.py) | [Mixer tests](../tests/SoundTests.cs) |
| Touchpad and selection | [Touchpad reports](../src/Input/Mouse.cs), [selection lines](../src/Effects/SelectionGlow.cs) | [Geometry checks](../tests/InputEffectsTests.cs) |
| A shortcut or wheel action | [Grimoire](../src/Effects/Grimoire.cs), [Keyboard](../src/Input/Keyboard.cs), [Mouse](../src/Input/Mouse.cs) | [Shortcut and pacing checks](../tests/GrimoireChecks.cs) |
| A glow, click or indexed clip | [Art generator](../art/forge.cpp), [Clip library](../src/Drawing/ClipLibrary.cs) | [Frame continuity](../art/continuity.cpp), [motion checks](../art/verify.py) |
| A ribbon or dust trail | [Pointer field](../src/Effects/PointerField.cs), [Drag silk](../src/Effects/DragSilk.cs) | [Drag tests](../tests/DragTests.cs) |
| A caret effect | [Caret locator](../src/Input/CaretLocator.cs), [Letter dust](../src/Effects/LetterDust.cs) | [Synthetic edits](../tests/LetterTests.cs) |
| Taskbar art | [Taskbar layout](../src/Desktop/TaskInlay.cs), [Artwork](../src/Drawing/TaskbarArt.cs) | [Layout checks](../tests/TaskInlayChecks.cs) |
| GPU temperature or usage | [Metrics](../src/Desktop/Metrics.cs), [HUD](../src/Drawing/PerformanceHud.cs) | [HUD checks](../tests/MeterTests.cs) |
| A cursor | [Vector generator](../cursors/moonsteel.py) | [Binary checks](../cursors/inspect_set.py), [Windows loader](../cursors/Check-Windows.cs) |

[Practice](../src/App/Practice.cs) runs locally within the welcome screen or desktop controls. [Spells](../src/App/SpellPreview.cs) draws the same [synthetic scenes](../src/Drawing/SpellScenes.cs) used to create the gallery clips. The desktop listeners are suspended while the controls window has focus. [The browser page](index.html) runs its own lightweight simulation alongside pre-rendered replays. [Letter magic](letter-magic.js) measures the edited character in the practice box and draws glints or dust on the canvas. It has no bridge to the app. The [illustrative film](../spellbook/Performance.cs) uses the native renderer and mixer with an accelerated, fictional session.

The app embeds the generated motion pack. The gallery films come from [two](../spellbook/Reel.cs) [renderers](../spellbook/reels.cpp) that use sample scenes. Moonsteel is a separate native cursor pack. Installing it is a Windows pointer preference, independent of the tray process.

See [BUILD.md](BUILD.md) for commands, [PRIVACY.md](../PRIVACY.md) for the data boundaries and [the roadmap](ROADMAP.md) for future styles.

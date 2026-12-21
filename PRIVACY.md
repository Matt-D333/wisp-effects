# What Wisp can see

The portable Windows app can react while another program has focus. On first launch, the practice box works inside its own window. **Cancel** exits before desktop input registration. **Start Wisp** saves that choice and turns on desktop effects. Future launches of that copy use the saved settings.

## While effects are active

| Feature | Information used | Source |
| --- | --- | --- |
| Typing and Enter | Wisp counts keyboard activity notifications and samples the state of Enter and modifiers. Multiple notifications can come from one keystroke. The global listener leaves the keyboard packet unread and never translates key codes into characters. | [Keyboard.cs](src/Input/Keyboard.cs) |
| Shortcuts | Checks selected key states, including Ctrl with C, V, S and Z, Alt+Tab, Backspace and navigation keys. Wisp never reads clipboard contents or sends the shortcut. A flash cannot confirm that a save succeeded. | [Keyboard.cs](src/Input/Keyboard.cs) |
| Field checks | Wisp checks native password indicators and reads the focused control’s password flag twice, even with glints or dust off. Typing effects, geometry and sound require the same control to report an explicit false both times. If the flag is missing, Wisp checks the role and whether text or value interfaces exist. | [FieldGuard.cs](src/Input/FieldGuard.cs) |
| Caret and selection | Windows caret geometry, focus, protected-field flags, selection endpoints and bounding rectangles. The fallback uses UI Automation. It does not request selected words, document content or window titles. | [Grimoire.cs](src/Effects/Grimoire.cs), [CaretLocator.cs](src/Input/CaretLocator.cs), [SelectionGlow.cs](src/Effects/SelectionGlow.cs) |
| Pointer and scroll | Pointer position, button state and raw mouse packets for clicks and wheel deltas. With scroll lightning enabled, Wisp also requests Windows Precision Touchpad reports. It interprets contact flags and coordinates to detect vertical two-finger motion. It queries the device layout and scroll direction where supported. | [Mouse.cs](src/Input/Mouse.cs) |
| Foreground policy | Window identity, class, bounds, executable name and path, plus Windows presentation state. These help recognise games, full-screen programs and app exceptions. | [FocusRules.cs](src/Desktop/FocusRules.cs) |
| Taskbar and optional performance display | Monitor geometry and shell control rectangles. The display samples system and Wisp CPU and memory use and, when available, GPU temperature. | [TaskInlay.cs](src/Desktop/TaskInlay.cs), [Metrics.cs](src/Desktop/Metrics.cs) |
| Sound | Optional local playback uses timing, charge, release strength, Backspace, the chosen mix and any enabled mouse or shortcut cues. The output worker receives no character values and has no microphone input. People nearby can hear activity. | [SoundTrack.cs](src/Sound/SoundTrack.cs), [WaveOutput.cs](src/Sound/WaveOutput.cs) |

The app has no account, network client, analytics, crash uploader or automatic updater. It draws on transparent windows without capturing the screen. Wisp does not save input events or typing history.

## Practice and replays

The browser demo displays what you type in its text box. It briefly lays out the text to locate each edit, then draws the effect using just the position and size. Wisp doesn’t store or transmit the text. **Clear** empties the box. **Escape** stops the effects and leaves your words in place. Use made-up examples. Your browser and keyboard may have their own history or suggestion features.

The Windows welcome box reacts to key activity without composing your words. **Spells** shows fictional examples with desktop listeners suspended. **Workspace → Browser demo** opens the adjacent HTML file. The browser has separate audio controls and cannot change desktop settings.

## What stays on disk

`Wisp.preferences.txt` sits beside the program. It contains the first-run marker, visual and sound choices, the full-screen policy, pause state or expiry, and any app exceptions you choose. An exception stores the executable's base name and an allow or pause rule. A temporary sibling file is used during a save. **Keep the preferences file private** if your app choices could identify work you do. Share the original ZIP, never a folder you have used.

**Workspace → Reset preferences** clears exceptions and restores the defaults while preserving an active pause. To see the welcome screen again, quit and rename the preferences file. To remove Wisp, quit, remove any startup shortcut you created and delete the extracted folder. If you applied the optional cursor pack, restore your saved Windows scheme before removing the cursor files.

## Sensitive windows

- An ambiguous editor, a failed check or a focus mismatch suppresses new effects. Some apps omit password metadata even on an ordinary editor. Wisp stays quiet there too. Buttons, panels, checkboxes, radio buttons, lists and labels with a missing flag and no text or value interface can still show pointer effects. Keyboard activity in that mode is discarded.
- Wisp suppresses desktop effects and sound when it recognises a protected field. Ordinary app switches carry only fading charge, with a brief rift possible on arrival. When Wisp detects a focus change, it drops pending input and clears caret and selection positions. A click or Tab can share a screen update with typing. Wisp drops the typing effects for that update because those taps could belong to either field. Your editor still receives the keystrokes. Detection is best effort. Editors, custom password fields and browsers vary, and checks can arrive late. Timing, glow and sounds can reveal activity to people watching or listening.
- Click the tray star to pause. Wisp clears effects, stops its sound and requests removal of desktop input registrations. Wisp drops events locally during pause even if Windows refuses to remove a listener. The tray tooltip reports pending removal and Wisp retries. If settings save successfully, a timed pause survives restarts until its deadline and **Until I resume** lasts until you resume it. **Quit Wisp** ends the process. Use it before sensitive work if you want no observation. Stop a separate browser preview with Escape or close its tab.
- Automatic game detection can miss unfamiliar windowed games. **Pause in** applies to all apps sharing the named executable, including all tabs of a browser. A specific web page cannot be excluded by URL.
- Use a blank document for feedback. Leave out personal screenshots, settings files and real typing.

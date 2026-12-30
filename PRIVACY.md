# Wisp Effects privacy policy

Wisp runs its desktop effects on this PC. It uses the signals below to draw and play sounds. The desktop app does not send those signals, settings or practice text to its developer or any third party. It has no account, ads or analytics.

The first launch opens the studio without registering desktop input. Closing the studio leaves desktop effects off. Choose **Start Wisp…** and confirm to save your choice and start the tray app. After you confirm, that copy opens in the tray on later launches. The Store and portable editions each ask separately. Moving a portable preferences file also moves that choice. **Quit Wisp before sensitive work.** Timing effects can be visible or audible even when the app you use conceals the words. A separate running copy can still react to activity.

## While effects are active

| Feature | Information used | Source |
| --- | --- | --- |
| Typing and Enter | Wisp counts keyboard activity notifications and samples the state of Enter and modifiers. Multiple notifications can come from one keystroke. The global listener leaves the keyboard packet unread and never translates key codes into characters. | [Keyboard.cs](src/Input/Keyboard.cs) |
| Shortcuts | Checks selected key states, including Ctrl with C, V, S and Z, Alt+Tab, Backspace, Delete and navigation keys. Wisp never reads clipboard contents or sends the shortcut. A flash cannot confirm that a save succeeded. | [Keyboard.cs](src/Input/Keyboard.cs) |
| Field checks | Wisp checks native password indicators and reads the focused control’s password flag twice, even with glints or dust off. Typing effects, geometry and sound require the same control to report an explicit false both times. If the flag is missing, Wisp checks the role and whether text or value interfaces exist. | [FieldGuard.cs](src/Input/FieldGuard.cs) |
| Caret and selection | Windows caret geometry, focus, protected-field flags, selection endpoints and bounding rectangles. The fallback uses UI Automation. It does not request selected words, document content or window titles. | [InteractionEffects.cs](src/Effects/InteractionEffects.cs), [CaretLocator.cs](src/Input/CaretLocator.cs), [SelectionGlow.cs](src/Effects/SelectionGlow.cs) |
| Caret movement (arrows) | On by default after you start desktop effects. Turn it off in **Settings → Effects → Typing magic**. A direction and modifier snapshot can request a caret check in a small set of editors. In Windows Terminal, Wisp can check the insertion point after editing and compare positions in the same pane for Left/Right and Ctrl+Left/Right. It uses geometry and a temporary control identifier. Page turns use direction only in supported apps. Outlines can periodically recheck approved selection rectangles while visible. Navigation adds no sound or charge and never sends, consumes or rewrites a desktop shortcut. | [DesktopNavigation.cs](src/Effects/DesktopNavigation.cs), [NavigationMotion.cs](src/Effects/NavigationMotion.cs) |
| Pointer and scroll | Pointer position, button state and raw mouse packets for clicks and wheel deltas. With scroll effects or caret movement enabled, Wisp also requests Windows Precision Touchpad reports. It interprets contact flags and coordinates to detect vertical two-finger motion. It queries the device layout and scroll direction where supported. Even with keyboard effects off, Wisp checks whether Tab is down while a click or scroll effect awaits approval. This helps discard a cue if focus moves. | [Mouse.cs](src/Input/Mouse.cs) |
| Foreground policy | Window identity, class, bounds, executable name and path, plus Windows presentation state. These help recognise games, full-screen programs and app exceptions. | [FocusRules.cs](src/Desktop/FocusRules.cs) |
| Taskbar and optional performance display | Monitor geometry and shell control rectangles. The display samples system and Wisp CPU and memory use and, when available, GPU temperature. | [TaskInlay.cs](src/Desktop/TaskInlay.cs), [Metrics.cs](src/Desktop/Metrics.cs) |
| Sound | Optional local playback uses timing, charge, release strength, erasing, the chosen mix and any enabled mouse or shortcut cues. The output worker receives no character values and has no microphone input. People nearby can hear activity. | [SoundTrack.cs](src/Sound/SoundTrack.cs), [WaveOutput.cs](src/Sound/WaveOutput.cs) |

The app has no network client, crash uploader or built-in updater. Microsoft handles Store downloads and updates separately under its [privacy statement](https://privacy.microsoft.com/privacystatement). It draws on transparent windows without capturing the screen. Wisp does not save input events or typing history.

## Practice and replays

The browser demo displays what you type in its text box. The hosted page loads artwork, replay clips and optional sounds from the site. Its GitHub and Microsoft Store links open those sites when you choose them. The offline Spellbook omits those links. The part of the address after the `#` identifies the view, theme and replay. In any theme, **Add colours to the link** also puts three numbers there. Anyone with that link can see the mix. The names you enter under **My palettes** stay in the current page until you leave or reload. Wisp keeps those names, your writing and your sound choices out of the address.

For a fully offline session, open the included Spellbook.html. It briefly lays out the text to locate edits, the caret and selected lines. The effects use positions and sizes. Wisp doesn’t store or transmit the text. **Clear** empties the box. **Escape** stops the effects and leaves your words in place. Use made-up examples. Your browser and keyboard may have their own history or suggestion features.

The Windows **Practice** box displays what you type there. Its editor sends the effects engine actions and positions, including where the caret moved within that box. Wisp never saves the practice text or includes it in a replay. **Clear** or **Esc** in the editor erases the text. Changing pages, pausing or leaving the window clears it too. The separate **Arrow keys** exercise and replays use fictional examples.

Desktop effects pause while you compare themes in **Theme studio** or work in the active **Settings** window, including **Spellbook**. **Settings → Workspace → Open playground** opens the adjacent HTML file. The browser has separate audio controls. Switching to the browser can resume desktop effects unless you pause or quit Wisp first.

## What stays on disk

[Installation](src/App/Installation.cs) chooses where to keep `Wisp.preferences.txt`.

- **Microsoft Store** keeps this file in your Windows account’s local app data for Wisp Effects. Normal Store updates keep the same folder. You can review your choices in Settings. Windows app reset or uninstall removes the local app data.
- **Portable ZIP** keeps this file beside `Wisp.exe`. You control who can access that folder. To keep your settings when updating, quit Wisp and copy only your own preferences file into the new folder.

The file is plain text, protected by Windows folder permissions. It contains the first-run marker, theme, visual and sound choices, per-theme colours, the palette names you enter in Wisp and their three colour values, the full-screen policy, pause state or expiry, and any app exceptions you choose. An exception stores the executable's base name and an allow or pause rule. A temporary sibling file is used during a save. **Keep the preferences file private** if your app choices or palette names could identify work you do. Share the original download link. A used folder can contain your preferences.

**Settings → Workspace** lists your saved app rules. Select one and choose **Remove rule** to return that app to its usual settings. This can resume effects. The list comes from your preferences, without a scan of installed or running apps.

**Workspace → Reset preferences** clears exceptions and restores the defaults while preserving named palettes and an active pause. To delete a named palette, select it under **Colours → My palettes**, choose **Remove**, confirm and choose **Use colours**. To compare themes again, right-click the star and open **Theme studio…**. To remove Wisp, quit and remove any startup shortcut you created. Uninstall Wisp Effects from **Windows Settings → Apps → Installed apps** or delete the portable folder. If you applied the optional cursor pack, restore your saved Windows scheme before removing the cursor files.

## Sensitive windows

- An ambiguous editor, a failed check or a focus mismatch suppresses new effects. Some apps omit password metadata even on an ordinary editor. Wisp stays quiet there too. Buttons, panels, checkboxes, radio buttons, lists and labels with a missing flag and no text or value interface can still show pointer effects. Only pointer effects are available on the Windows desktop list and its icons. An icon can support renaming without an open editor. Wisp checks that it belongs to the desktop list without reading its name. Keyboard activity in that mode is discarded.
- Wisp suppresses desktop effects and sound when it recognises a protected field. Ordinary app switches carry only fading charge, with a brief rift possible on arrival. When Wisp detects a focus change, it drops pending input and clears caret and selection positions. A click or Tab can share a screen update with typing. Wisp drops the typing effects for that update because those taps could belong to either field. Your editor still receives the keystrokes. The decorative taskbar can stay visible while the check completes. Detection is best effort. Editors, custom password fields and browsers vary, and checks can arrive late. Timing, glow and sounds can reveal activity to people watching or listening.
- Click the tray star to pause. Wisp clears effects, stops its sound and requests removal of desktop input registrations. Wisp drops events locally during pause even if Windows refuses to remove a listener. The tray tooltip reports pending removal and Wisp retries. If settings save successfully, a timed pause survives restarts until its deadline and **Until I resume** lasts until you resume it. **Quit Wisp** ends the process. Use it before sensitive work. Stop a separate browser preview with Escape or close its tab.
- If Wisp cannot identify the foreground app, it waits for a successful check. Shortcuts, Backspace and Delete held through a pause require a new press. Automatic game detection can miss unfamiliar windowed games. **Pause in** applies to all apps sharing the named executable, including all tabs of a browser. A specific web page cannot be excluded by URL.
- Use a blank document for feedback. Leave out personal screenshots, settings files and real typing.

## Questions and support

You can ask about Wisp’s behaviour in the [project issue tracker](https://github.com/Matt-D333/wisp-effects/issues). Posts are public. Use fictional examples and leave out personal data. For private security reports, use [GitHub’s vulnerability reporting form](https://github.com/Matt-D333/wisp-effects/security/advisories/new) if available.

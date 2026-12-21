# The sound of Magic

**Right-click the star → Spellbook controls → Sound.** Start low. Enable sound, choose a volume and click **Try a cast**. **Mist** is the quiet default for people who listen to music. New letters lift a wisp of air and deletions draw it back. A charged Enter spreads into soft, fading light. **Veil** adds more pronounced accents. **Halo** spaces them out and lets the harmony lead. Both have a significantly louder release, so start at a low volume. Changing the mix is silent. Use **Try a cast** to hear the same practice sequence with each mix. To hear a single preview while desktop audio is off, choose **Sound → Hear a sample once** in the tray. The browser Spellbook has its own mute and volume. Neither starts playing sound on launch.

## What to listen for

- **Key glints** pick one of five soft, filtered wisps with small pitch, level and stereo variations. They are deliberately easy to miss. The note carries no information about which letter you typed.
- **Charge harmony** follows the energy already visible around the screen. A low resonance enters first. Brighter harmonics emerge as you sustain your rhythm. Stop typing and the layers recede with the same charge.
- **Enter release** in Mist opens into a soft rush of air with a brief trail of light. Veil and Halo add a brighter crack and a low pulse. A short reply gets a smaller release.
- **Backspace** lifts two alternating fragments in reverse. Holding the key triggers at most one new accent every 395 ms in Mist or every 360 ms in Veil and Halo. Corrections add no charge.
- **Mouse and scroll** adds quiet cues for clicks, drags, a confirmed selection, scroll lightning and portals. **Shortcut spells** covers copy, paste, undo, save and window switches. Both start off. Use **Spells** to try them without performing a real shortcut.

The controls are independent. For a quiet desk, try just the harmony and Enter. Keep the volume low enough that the release is comfortable.

## From generator to output

[art/sound.py](../art/sound.py) renders original stereo samples offline using Python's standard library. There are no recordings or third-party sample packs. The [bank](media/magic.js) is an ASCII wrapper around a PCM WAV. The build reads and validates the data without executing the JavaScript. The same WAV is embedded in the executable and the portable HTML. The browser uses Web Audio and the Windows app uses the default wave output device. Playback never needs a microphone, an online service or a separate runtime.

| Seconds in the bank | Material |
| --- | --- |
| 0–1.25 | Five glints, 250 ms each |
| 1.25–2 | Two reversed fragments, 375 ms each |
| 2–14 | Three phase-aligned looping layers, four seconds each |
| 14–18 | Light and deep releases, two seconds each |
| 18–36 | Halo, with the same twelve slots as Veil |
| 36–54 | Mist, with the same twelve slots and a lighter release |
| 54–60 | Ten optional spell cues, 600 ms each |

The format is 24 kHz, stereo, signed 16-bit little-endian PCM. The [mixer](../src/Sound/MagicMix.cs) loads about 5.5 MiB of sample data once on demand. The app, practice box and gallery share it. Each mixer ramps levels, limits typing and release to nine slots, allows one pointer and one shortcut cue at a time and rounds off loud peaks. The [worker](../src/Sound/SoundTrack.cs) coalesces pending events. It prepares up to three 10 ms buffers off the input thread, closes the output after the tail and waits without mixing. A stalled owner stops sustaining the harmony. Device and driver buffering can add delay. If audio becomes unavailable, toggle sound off and back on after selecting a working device.

## Changing the sound

Run these commands from the source root. The first validates the bank. The second rewrites the tracked sample data from the generator. A full build embeds the result and tests the mixer.

```sh
python3 -B art/sound.py
python3 -B art/sound.py --render
python3 -B tools/build.py all
```

Keep the slot boundaries in sync with [MagicMix](../src/Sound/MagicMix.cs) and the [browser player](index.html). A future style can supply its own bank with the same slot layout. The desktop app currently includes only Magic. Run the [audio tests](../tests/SoundTests.cs) through the build, then listen at a low volume with a short reply, a long paragraph, rapid Backspace, a full release and a pause mid-note. Check quiet gaps as well as peaks.

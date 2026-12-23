# Wisp sound

Sound starts off. To listen once, right-click the star near the clock and choose **Sound → Hear a sample once**. To compare mixes, open **Settings → Sound**, enable sound at low volume and press **Fast replay**. Picking a mix is silent. The browser has its own mute and volume.

| Mix | How it feels in Magic |
| --- | --- |
| **Mist** | A breath of air for each letter and a soft release. The quiet default. |
| **Veil** | Clearer accents and a stronger release. |
| **Halo** | More space between accents, with the harmony up front. |

Try typing in the sample box, holding Backspace and pressing Enter. Use the six switches below the volume slider to choose which actions make a sound.

## What to listen for in Magic

- **New letters** uses one of five soft, filtered wisps with small pitch, level and stereo variations. They are deliberately easy to miss. The note carries no information about which letter you typed.
- **Charge while typing** follows the energy already visible around the screen. A low resonance enters first. Brighter harmonics emerge as you sustain your rhythm. Stop typing and the layers recede with the same charge.
- **Release on Enter** in Mist opens into a soft rush of air with a brief trail of light. Veil and Halo add a brighter crack and a low pulse. A short reply gets a smaller release.
- **Backspace / Delete** lifts two alternating fragments in reverse. Holding the key triggers at most one new accent every 395 ms in Mist or every 360 ms in Veil and Halo. Corrections add no charge.
- **Cursor magic** adds quiet cues for clicks, drags, a confirmed selection, scroll lightning and portals. **Spell magic** covers copy, paste, undo, save and window switches. Both start off. Use **Spellbook** to try them without performing a real shortcut.

The controls are independent. For a quiet desk, try just the harmony and Enter. Keep the volume low enough that the release is comfortable.

## Yuletide on Windows

Try the [Yuletide sounds](../src/Themes/Christmas/sound.py) at low volume. A new letter makes a breath of frost. Listen for the bells as the garland lights up, then press Enter to hear the release.

## From generator to output

[Magic](../art/sound.py) and the [other sound banks](../art/theme_sound.py) are generated offline with Python’s standard library. Windows plays stereo PCM samples on the default output device. The [web exporter](../spellbook/media.py) splits those samples into small Opus files for [Web Audio](play/sound.js). The online demo loads them on demand. The offline Spellbook includes them all. Neither uses a microphone.

Magic uses these sample positions. The other themes use seconds 0–18 for their own glints, corrections, harmony and release, followed by ten cues at 18–24 seconds.

| Seconds in the bank | Material |
| --- | --- |
| 0–1.25 | Five glints, 250 ms each |
| 1.25–2 | Two reversed fragments, 375 ms each |
| 2–14 | Three phase-aligned looping layers, four seconds each |
| 14–18 | Light and deep releases, two seconds each |
| 18–36 | Halo, with the same twelve slots as Veil |
| 36–54 | Mist, with the same twelve slots and a lighter release |
| 54–60 | Ten optional spell cues, 600 ms each |

The format is 24 kHz, stereo, signed 16-bit little-endian PCM. The [mixer](../src/Sound/SoundMixer.cs) loads each theme’s samples on demand. The desktop, practice box and gallery share that data until you quit. Magic uses about 5.5 MiB and each other theme about 2.2 MiB. Listening to all seven Windows themes retains about 18.7 MiB of sample data.

Each mixer ramps levels, limits typing and release to nine slots, allows one pointer and one shortcut cue at a time and rounds off loud peaks. The [worker](../src/Sound/SoundTrack.cs) coalesces pending events. It prepares up to three 10 ms buffers off the input thread, closes the output after the tail and waits without mixing. A stalled owner stops sustaining the harmony. Device and driver buffering can add delay. If audio becomes unavailable, toggle sound off and back on after selecting a working device.

## Changing the sound

For a quick listen after editing one theme’s `sound.py`, run `python3 -B tools/build.py studio`. For a full check, run `python3 -B tools/build.py art` and `python3 -B tools/build.py test --ci` after editing a generator. Check the slot boundaries in the [mixer](../src/Sound/SoundMixer.cs) and the [bank tests](../tests/ThemeSoundChecks.cs). Run [refresh-media](BUILD.md) to update a browser mix.

Listen at low volume. Try a short reply, two seconds of corrections, a full release and a pause mid-note. Check the gaps for clicks and stuck voices.

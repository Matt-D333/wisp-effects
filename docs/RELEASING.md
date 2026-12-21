# Releasing Wisp

## Verify a candidate

1. Start with a clean checkout. Check the app and gallery versions against the release name. Review the staged file list and the origin of new artwork and sounds.
2. Run the [build and gallery checks](BUILD.md). The [verification workflow](../.github/workflows/verify.yml) exercises the Linux generators, offline browser and Windows build. It never publishes a release.
3. Verify the ZIPs against `SHA256SUMS.txt`. Extract into an empty writable directory. Test the first launch, Cancel, Start, pause, resume, quit and removal. Never distribute a folder that has been used for desktop work.
4. With made-up input, check Enter after a correction and after a window switch. Try a masked field, a click into a normal editor and delayed focus. Verify sound starts off and stops during pause. Check fast drags, touchpad scrolling, high DPI and reduced motion.
5. For a stable release, include an independent review and a second Windows PC. Test game and application exclusions, mixed monitors, changing audio devices, idle cost and restoring any optional pointer scheme. Record outstanding checks in preview notes.

## Publish with the matching source

Tag the reviewed commit. Prepare a draft release with the Windows ZIP, optional cursor ZIP, corresponding source ZIP and checksums. State the supported platform, signing status, known limitations and outstanding tests. Mark trial builds as pre-releases.

The classic Windows compiler emits a new timestamp and module identifier on each build. Verify the exact files being distributed and calculate the checksums from those files. Keep the matching source alongside each binary release.

After publication, update the README download button and its alt text for the new Windows ZIP. Check the README links, the live demo and each asset as a signed-out visitor. Compare the downloaded checksums. Use a new version for a correction so a released filename always refers to one set of bytes.

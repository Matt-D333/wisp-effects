# Preparing a Windows preview

The [verification workflow](../.github/workflows/verify.yml) checks branches and pull requests. It never publishes. A new version tag runs the [release workflow](../.github/workflows/release.yml), which stops at a **draft prerelease**. Only the maintainer publishes after checking the actual downloads.

## Before tagging

1. Review the source list, artwork and sound origins. Update the three assembly versions in [Program.cs](../src/App/Program.cs) and the matching version in the [Windows manifest](../src/Wisp.manifest), [playground](index.html), [offline guide](START%20HERE.txt) and [preview](../tools/preview.html). Use a fresh three-part version. Never reuse a published name or replace an asset.
2. Run the [build and gallery checks](BUILD.md). Review the permissions and pinned actions in the workflow. Keep both build jobs in step with `verify.yml` through the MSIX comparison. Merge the change through a PR and wait for both checks on the intended main commit.
3. Restrict creation of `v*` tags to the maintainer and protect them against updates and deletion in the repository's tag rules. Tagging runs the workflow **from that commit**, so a check inside the workflow alone cannot enforce who can tag.
4. Tag the reviewed commit on main and push **only that new tag**. Use `vMAJOR.MINOR.PATCH` matching the app and playground. A branch push, a manual run of Verify Wisp or an edit to an old tag cannot prepare a release.

## What the workflow does

| Job | Responsibility | Token permissions |
| --- | --- | --- |
| Tag | Match the version and main ancestry. | Read contents |
| Artwork and Windows | Build and test once. Compare the portable and Store payloads and transfer five files together. | Read contents |
| Attest | Recheck ZIP and MSIX hashes. Attest all five files and verify each against the workflow, tag and commit. | Read contents, write attestations and request an identity token |
| Draft | Retrieve the same artifact by ID, reject any existing draft or release, recheck the tag and attach only the three ZIPs and their checksum list. | Write contents |

GitHub [limits draft visibility](https://docs.github.com/en/rest/releases/releases#list-releases) to callers with push access. The draft job checks for duplicates immediately before creating a release. A failed lookup stops the job.

The two jobs with write access never check out or execute project code. The GitHub attestation records build provenance. The Windows executable remains unsigned. Published previews v1.20.2 and v2.0.0 predate this process.

## Verify the draft before publishing

From the draft on GitHub, download `Wisp-VERSION-win-x64.zip`, `Moonsteel-VERSION-cursors.zip`, `Wisp-VERSION-source.zip` and `SHA256SUMS.txt` into an empty folder. Review the tag and full commit ID against the approved change. In Bash with a current [GitHub CLI](https://cli.github.com/manual/gh_attestation_verify), set `tag` and `commit` to those two reviewed values.

```bash
set -euo pipefail
version="${tag#v}"
files=("Moonsteel-$version-cursors.zip" "Wisp-$version-source.zip" "Wisp-$version-win-x64.zip")
for file in "${files[@]}" SHA256SUMS.txt; do
  gh attestation verify "$file" -R Matt-D333/wisp-effects \
    --signer-workflow Matt-D333/wisp-effects/.github/workflows/release.yml \
    --source-ref "refs/tags/$tag" --source-digest "$commit" --deny-self-hosted-runners
done
sha256sum "${files[@]}" | cmp - SHA256SUMS.txt
```

Stop on any failure or missing file. Keep a failed or partial draft unpublished. Investigate the run and any existing draft before retrying. The Windows compiler changes its timestamp and generated identifiers between builds. Keep the exact app ZIP and its matching source together.

## Save the Store upload

Follow the [Store verification steps](STORE.md#verify-the-github-build) before the workflow artifact expires in seven days. Keep the unsigned MSIX off the GitHub release page. Its hash appears in the run summary, separate from the three public ZIP hashes. The release workflow never contacts Partner Center.

## Test and publish by hand

- On your Windows PCs, extract the verified Windows ZIP into a fresh writable folder. Test first launch, Cancel, Start, pause, resume, quit and removal. Keep the original ZIP intact.
- Use fictional input. Try Enter after corrections and an app switch, a masked field, a delayed click, a quick drag, silent caret movement on first launch and a saved opt-out after restart, touchpad scrolling, high DPI and reduced motion. Confirm sound starts off and stops on pause.
- Before a stable release, include independent review. Check exclusions, mixed displays, switching audio devices, idle cost and restoring the optional cursor scheme. Document anything still unverified.
- Replace the placeholder draft notes with the platform, signing status, changes, checks and known limitations. Keep preview builds marked as prereleases. Publish manually from GitHub once satisfied.
- Update the ZIP version and URL in the README’s **Prefer a ZIP?** line. The README button and [playground](index.html) link to Microsoft Store and need no version change. Check the links, demo and assets while signed out. Compare the downloaded files with the verified set. Use a fresh version for corrections.

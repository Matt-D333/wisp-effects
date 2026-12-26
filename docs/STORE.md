# Build the Wisp Effects Store package

The [MSIX manifest](../store/AppxManifest.xml.in) reserves one Windows 11 x64 desktop target.
The same executable and offline Spellbook go into the [portable ZIP](RELEASING.md) and the MSIX.
The package contains the licence, attribution, privacy guide and Wisp artwork. It adds no service,
startup task, cursor installer or update client. Local builds and pull requests check both packages. Only a new version
tag produces the [attested Store upload](RELEASING.md). Submission is manual.

## Rebuild

Use the [Windows and WSL prerequisites](BUILD.md). The Windows SDK x64 tools must include
MakePri and MakeAppx with their companion files. A tested toolset is
[Microsoft.Windows.SDK.BuildTools 10.0.26100.9457](https://www.nuget.org/packages/Microsoft.Windows.SDK.BuildTools/10.0.26100.9457).
For an installed SDK, adjust the version directory below. Run from the repository on a Windows drive.

```sh
SDK='/mnt/c/Program Files (x86)/Windows Kits/10/bin/10.0.26100.0/x64'
python3 -B tools/audit.py
python3 -B tests/packaging.py
python3 -B tools/build.py all --ci
python3 -B tools/msix.py --sdk "$SDK"
```

Find the unsigned Store upload in `.build/msix` and matching archives in `.build/dist`.
The [packer](../tools/msix.py) checks existing build receipts, generates the icon sizes and
uses MakePri to index them. It checks the index and all payload files against the staged
build before replacing the output. The executable, Spellbook, privacy guide, licence and
notice must also match the portable ZIP byte for byte. The fourth version field is reserved
for the Store.
For a different product, use your own Partner Center identity and update the matching tests.

## Verify the GitHub build

Use the successful **Prepare Wisp preview** run for the approved tag and commit.
Download its `release-files-ATTEMPT` artifact within seven days. The number comes from
the Windows build attempt. Anyone [signed in with repository read access](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/download-workflow-artifacts)
can download the artifact. Only the ZIPs and their checksum list go on the release page.

In an empty directory, set `run` to the run ID, `attempt` to the number in the artifact
name, `tag` to the reviewed tag and `commit` to the full reviewed commit ID. Use Bash
and the [GitHub CLI](https://cli.github.com/manual/gh_attestation_verify).

```bash
set -euo pipefail
repo=Matt-D333/wisp-effects
gh run download "$run" -R "$repo" -n "release-files-$attempt"
msix="WispEffects-${tag#v}.0-x64.msix"
gh attestation verify "$msix" -R "$repo" \
  --signer-workflow "$repo/.github/workflows/release.yml" \
  --source-ref "refs/tags/$tag" --source-digest "$commit" --deny-self-hosted-runners
sha256sum "$msix"
```

Compare the SHA-256 with the verified upload in the run summary. Stop on any mismatch
or failed check. Keep the exact MSIX, verified [draft files](RELEASING.md#verify-the-draft-before-publishing)
and run URL together. Upload only that exact MSIX to Partner Center. Never upload a
different build under a package name and version already used in the submission.
If the two builds have different contents, prepare a higher version through the release
workflow. Renaming the file leaves the package identity unchanged.

[Microsoft signs the Store package](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements)
during publication. The GitHub attestation covers the **upload**. The package delivered
by the Store has a different hash.

## Before submission

- Compare the identity, publisher and publisher display name with Product identity in Partner Center.
  Check the exact reserved name and a higher package version for updates.
- Use the [permanent privacy link](https://github.com/Matt-D333/wisp-effects/blob/main/PRIVACY.md) in the listing.
  Publish corresponding source for the exact package with build instructions, LICENSE and NOTICE.
  Keep that link with the listing and the release record.
- Explain `runFullTrust`. Wisp runs a normal desktop process as the current user. After the user
  confirms, it uses input activity, foreground checks and caret geometry to draw overlays.
  It requests no elevation. Describe pause, quit and sensitive-field limitations to reviewers.
- Use a separate Windows test environment for an installable test build. Check a clean launch,
  Cancel and **Start**. Check the offline playground, pause and tray exit. In a blank document,
  use fictional text and switch apps. Check taskbar art during switches and suppression during
  pause, fullscreen and app exclusions. Verify where Windows stores the settings.
  Test an update that retains a palette, mute, a pause and app exclusions. Uninstall and confirm the
  packaged settings are removed and the portable folder is untouched. Run the [Windows App Certification Kit](https://learn.microsoft.com/en-us/windows/uwp/debug-test-perf/windows-app-certification-kit).
- Upload the MSIX through the package page. Review validation, pricing, listing, privacy,
  permissions and ratings. Select a publishing hold if you want to review before going live.
  [Microsoft's checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist)
  separates local testing, Partner Center validation and certification.

## Testing a private Store update

1. Before publishing the update, quit the portable copy. Install the current Store
   release with the personal Microsoft account in the test group. Use the authenticated
   Store link from **Product identity**. Check **About Wisp** in the tray menu.
2. In the Store copy, save a named palette, turn sound off, exclude a test app and
   pause until manually resumed. Quit Wisp. Leave this copy installed for the upgrade.
3. Choose [Start update](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/publish-update-to-your-app-on-store)
   in Partner Center. Check the copied listing, source link, package version,
   [private audience](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/visibility-options)
   and publishing hold before submitting. Changing to a public audience is a separate
   decision. Microsoft does not allow a return to a private audience after public submission.
4. Once the approved update reaches the private audience, update through the Store.
   Check the edition and version in Settings. Confirm the saved choices and pause before
   resuming. Test removal last, after recording the upgrade result.
5. Check that the portable copy kept its own settings. Keep the public download links
   on the last published ZIP until the new GitHub release is public.

## Storage and first launch

[Installation](../src/App/Installation.cs) detects package identity. Windows supplies the Store
copy's local app data folder. The portable copy keeps its own settings in its extracted folder.
Neither copy imports the other's consent. If detection fails, desktop effects stay off.
[Storage fixtures](../tests/InstallationChecks.cs) simulate changing installation paths.
A real installation is needed to check Windows redirection, upgrades and removal.

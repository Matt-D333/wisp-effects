# Build the Wisp Effects Store package

The [MSIX manifest](../store/AppxManifest.xml.in) reserves one Windows 11 x64 desktop target.
The same executable and offline Spellbook go into the [portable ZIP](RELEASING.md) and the MSIX.
The package contains the licence, attribution, privacy guide and Wisp artwork. It adds no service,
startup task, cursor installer or update client. The build runs locally and never publishes.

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
build before replacing the output. The fourth version field is reserved for the Store.
For a different product, use your own Partner Center identity and update the matching tests.

## Before submission

- Compare the identity, publisher and publisher display name with Product identity in Partner Center.
  Check the exact reserved name and a higher package version for updates.
- Review [the privacy guide](../PRIVACY.md) and make its current URL accessible.
  Publish corresponding source for the exact package with build instructions, LICENSE and NOTICE.
  Keep that link with the listing and the release record.
- Explain `runFullTrust`. Wisp runs a normal desktop process as the current user. After the user
  confirms, it uses input activity, foreground checks and caret geometry to draw overlays.
  It requests no elevation. Describe pause, quit and sensitive-field limitations to reviewers.
- Use a separate Windows test environment for an installable test build. Check a clean launch,
  cancel, consent, a blank document with fictional text, the offline playground, pause and tray exit.
  Test an update that retains a palette, mute, a pause and app exclusions. Uninstall and confirm the
  portable folder was untouched. Run the [Windows App Certification Kit](https://learn.microsoft.com/en-us/windows/uwp/debug-test-perf/windows-app-certification-kit).
- Upload the MSIX through the package page. Review validation, pricing, listing, privacy,
  permissions and ratings. Select a publishing hold if you want to review before going live.
  [Microsoft's checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist)
  separates local testing, Partner Center validation and certification.

## Storage and first launch

[Installation](../src/App/Installation.cs) detects package identity. Windows supplies the Store
copy's local app data folder. The portable copy keeps its own settings in its extracted folder.
Neither copy imports the other's consent. If detection fails, desktop effects stay off.
[Storage fixtures](../tests/InstallationChecks.cs) simulate changing installation paths.
A real installation is needed to check Windows redirection, upgrades and removal.

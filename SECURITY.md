# Security and downloads

The portable Windows preview is unsigned. The [interactive demo](https://matt-d333.github.io/wisp-effects/) works without running a desktop app.

## Check a Windows download

A portable app that reacts to input deserves scrutiny. Use the original project's release page, compare the tag and read [what Wisp observes](PRIVACY.md). Keep Windows protections enabled. The preview is unsigned. [Microsoft explains how SmartScreen evaluates new downloads](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation).

If all you want is to see the artwork, open the offline Spellbook in a browser. You do not need to start the app. Wisp never needs administrator privileges, a password, an authentication token or a security exception.

To check for a changed download, compare the resulting SHA-256 with the **same filename** in the release's `SHA256SUMS.txt`. In PowerShell, open the download folder and use the filename for your version.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\Wisp-2.2.1-win-x64.zip'
```

A matching hash identifies the bytes in the published list. Someone who controls both files could change both. For additional confidence, inspect the corresponding source, build from a clean checkout and look for build provenance on the release. Only rely on a GitHub attestation when it verifies for the expected repository and tag. [GitHub's guide to artifact attestations](https://docs.github.com/en/actions/concepts/security/artifact-attestations) explains the scope of that check.

Keep each copy in its own folder. The tray command opens the adjacent `Spellbook.html` with the browser selected by Windows. Treat replacements for that file with the same caution as a new download.

## Check where the download was built

The v1.20.2 and v2.0.0 previews predate GitHub attestations. For 2.1.0 and later previews built by the [release workflow](.github/workflows/release.yml), replace `<zip>` below with the downloaded filename. Use the [GitHub CLI](https://cli.github.com/manual/gh_attestation_verify) in the same folder.

```text
gh attestation verify <zip> -R Matt-D333/wisp-effects
```

Repeat for the source ZIP, optional cursors and `SHA256SUMS.txt`. Check that the reported workflow is `.github/workflows/release.yml` and the tag and commit match the version you chose. The [maintainer checks](docs/RELEASING.md#verify-the-draft-before-publishing) enforce those details. If a check fails, stop and report the mismatch. Build provenance links files to a GitHub workflow. Windows code signing and reviewing application behaviour are separate checks.

## Microsoft Store packages

For Store submissions, the [build attestation](docs/STORE.md#verify-the-github-build) covers the exact MSIX that goes to Partner Center. [Microsoft signs the package](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements) before distribution. The Store download has a different hash. Use the ZIP checks above for portable downloads only.

## Reporting a concern

[Report a vulnerability privately](https://github.com/Matt-D333/wisp-effects/security/advisories/new). If that option is unavailable, ask the maintainer to enable private reporting without posting sensitive details. Keep credentials, personal files, real typing and preferences out of reports.

Include the version, Windows build, expected and observed behaviour, and the smallest safe demonstration. Issues involving unexpected input capture, persistence, publishing permissions or outbound data deserve a private report. For ordinary visual bugs, use the issue form.

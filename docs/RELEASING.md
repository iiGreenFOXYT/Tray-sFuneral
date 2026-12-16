# Releasing

How a version of Tray's Funeral gets to people, and the owner's one-time steps for code signing and winget. The
research behind each choice, with sources, is in [research/oss-launch-2026-12.md](research/oss-launch-2026-12.md),
section 5 (checked 2026-12-16).

| Channel | Signed | State |
| --- | --- | --- |
| GitHub Releases: zips for x64 and ARM64 with `SHA256SUMS` | No | Ready: `.github/workflows/release.yml` runs on a `v*` tag |
| Microsoft Store (MSIX) | Yes, by Microsoft, free | Waiting for the Partner Center identity ([STORE.md](STORE.md)) |
| SignPath Foundation (signs the GitHub zips) | Yes, certificate issued to SignPath Foundation | Apply after the first GitHub release |
| winget | Uses the GitHub zips | Submit after the first GitHub release |

Azure Artifact Signing (formerly Trusted Signing) costs about US$9.99 a month and accepts individual developers in
the USA and Canada only, so it is not an option from Egypt. A paid OV certificate (US$150 to 300 a year) would work
but costs money every year; SignPath Foundation and the Store are free.

## Make a release

1. Update `CHANGELOG.md`: move the Unreleased items under a heading `## [1.2.0] - 2027-01-10` (your version and date).
2. Raise `Version` in `src/TraysFuneral/Package.appxmanifest` for the Store (keep the last part 0, for example
   `1.2.0.0`).
3. Merge to `master` and wait for the build to pass.
4. Tag the merge commit and push the tag:

   ```
   git tag -a v1.2.0 -m "Tray's Funeral 1.2.0"
   git push origin v1.2.0
   ```

   A tag with a suffix (`v1.2.0-beta.1`) makes a pre-release.
5. The **Release** workflow tests, publishes self-contained x64 and ARM64 builds, zips them as
   `TraysFuneral-<version>-<platform>.zip` with the licence and runtime notices inside, writes `SHA256SUMS` and creates
   the GitHub Release. The notes say plainly that the builds are not signed and how to check a download.
6. Check the release page: two zips and `SHA256SUMS`. Download one on a clean PC, check the hash, run it.

Only the `release` job in the workflow can write to the repository, and only on a tag. Actions are pinned by commit.

## SignPath Foundation (free code signing for open source)

SignPath Foundation signs builds of OSI-licensed open-source projects with a certificate issued to SignPath
Foundation, which then shows as the publisher. Its conditions (https://signpath.org/terms) that matter here:

- MIT is OSI-approved, and the project has no proprietary code. The Windows App SDK and .NET count as system libraries
  that may be included unsigned.
- The project must already be released in the form to be signed: make the first GitHub release before applying.
- Every release needs a manual approval in SignPath; binaries must be built by CI from the repository.
- Everyone on the team uses multi-factor authentication on GitHub and SignPath.
- The README and the release page need a section headed **Code signing policy** with:
  - "Free code signing provided by SignPath.io, certificate by SignPath Foundation"
  - the team roles (committers and reviewers, approvers), for a one-person project: Karim Yossry for all three,
    linking https://github.com/iiGreenFOXYT
  - a privacy line. Tray's Funeral can use theirs as is: "This program will not transfer any information to other
    networked systems unless specifically requested by the user or the person installing or operating it."
- Signed files must carry the product name and version. The build sets the version from the tag; the product name
  comes from the project (`TraysFuneral`).

Steps:

1. Make the first release as above.
2. Apply at https://signpath.org/ (**Apply**), naming the repository and the release.
3. When accepted, SignPath gives an organization ID, a project slug and a signing policy, and you create an API
   token. Add the token as a repository secret named `SIGNPATH_API_TOKEN` (Settings, Secrets and variables,
   Actions). Never commit it.
4. Add the **Code signing policy** section to `README.md` with the text above.
5. Ask for a pull request that adds SignPath's GitHub action to `release.yml`, between "Publish" and "Zip": it uploads
   the unsigned `publish` folder as an artifact, SignPath signs `TraysFuneral.exe` and `TraysFuneral.Core.dll` after
   your approval, and the job downloads the signed files back. Use SignPath's current documentation for the action's
   inputs, pin it by commit, and keep `contents: write` in the release job only. Then remove "not code signed" from
   the release notes.

## winget

winget installs from the publisher's own HTTPS download, so the GitHub release zips can be used as they are.

1. Make the first release as above.
2. On a Windows PC, install the manifest tool: `winget install Microsoft.WingetCreate`.
3. Create the manifest from the release (use the real version and both URLs):

   ```
   wingetcreate new https://github.com/iiGreenFOXYT/Tray-sFuneral/releases/download/v1.2.0/TraysFuneral-1.2.0-x64.zip https://github.com/iiGreenFOXYT/Tray-sFuneral/releases/download/v1.2.0/TraysFuneral-1.2.0-arm64.zip
   ```

   Answer the prompts:
   - Package identifier: `iiGreenFOXYT.TraysFuneral` (publisher, a dot, the app). The folder in winget-pkgs becomes
     `manifests/i/iiGreenFOXYT/TraysFuneral/1.2.0`.
   - Installer type: `zip`, nested installer type `portable`, nested file `TraysFuneral.exe`, command alias
     `traysfuneral`.
   - Publisher `Karim Yossry`, licence `MIT`, licence URL the `LICENSE` file on GitHub, short description from
     `docs/STORE-LISTING.md`.
4. Check it: `winget validate <manifest folder>`, then test the install in Windows Sandbox with the winget-pkgs script
   `Tools\SandboxTest.ps1 <manifest folder>`.
5. Let `wingetcreate` open the pull request against https://github.com/microsoft/winget-pkgs (it asks for a GitHub
   sign-in), or fork and push the folder yourself. One package version per pull request.
6. Watch the pull request's labels. `Needs-Author-Feedback` means you have 10 days to answer. Unsigned zips may be
   flagged by antivirus scans during validation; signing (above) helps.
7. For each later version: `wingetcreate update iiGreenFOXYT.TraysFuneral --version <new> --urls <x64 zip> <arm64 zip> --submit`.

## What is not automated

- Store packages are built by hand in Visual Studio ([STORE.md](STORE.md)).
- Nothing creates tags or releases except a tag you push.
- winget updates are not automatic; a later pull request could run `wingetcreate update` from the release workflow
  with a token secret.

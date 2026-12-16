# Releasing

How a version of Tray's Funeral gets to people, and the owner's one-time steps for code signing and winget. The
research behind each choice, with sources, is in [research/oss-launch-2026-12.md](research/oss-launch-2026-12.md),
section 5 (checked 2026-12-16).

| Channel | Signed | State |
| --- | --- | --- |
| GitHub Releases: Setup.exe and a portable zip for x64 and ARM64, update packages and feeds, `SHA256SUMS` | No | Ready: `.github/workflows/release.yml` runs on a `v*` tag |
| In-app updates (Velopack, from GitHub Releases) | No; each package is checked against the SHA-256 in the feed | Ready: in every Setup and portable copy |
| Microsoft Store (MSIX) | Yes, by Microsoft, free | Waiting for the Partner Center identity ([STORE.md](STORE.md)); has no updater of its own |
| SignPath Foundation (signs the GitHub builds) | Yes, certificate issued to SignPath Foundation | Apply after the first GitHub release |
| winget | Uses the GitHub Setup.exe | Submit after the first GitHub release |

Azure Artifact Signing (formerly Trusted Signing) costs about US$9.99 a month and accepts individual developers in
the USA and Canada only, so it is not an option from Egypt. A paid OV certificate (US$150 to 300 a year) would work
but costs money every year; SignPath Foundation and the Store are free.

## What a release contains

`release.yml` publishes each architecture with ReadyToRun, then packs it with Velopack's `vpk pack` (version pinned in
the workflow, the same as the `Velopack` package the app uses). The research behind the choice of Velopack is in
[research/updater-2026-12.md](research/updater-2026-12.md). Per architecture (`x64`, `arm64`), the release gets:

| File | For |
| --- | --- |
| `TraysFuneral-win-<arch>-Setup.exe` | People: installs for the current Windows account into `%LOCALAPPDATA%\TraysFuneral`, no administrator prompt, Start menu shortcut. Remove it in Settings, Apps |
| `TraysFuneral-win-<arch>-Portable.zip` | People who do not want to install: extract and run `TraysFuneral.exe`. It updates itself too |
| `TraysFuneral-<version>-win-<arch>-full.nupkg` | The updater: the whole app, for a first install or when deltas do not apply |
| `TraysFuneral-<version>-win-<arch>-delta.nupkg` | The updater: only the changes from the previous release (from the second release on) |
| `releases.win-<arch>.json`, `assets.win-<arch>.json`, `RELEASES-win-<arch>` | The update feed: every package's version, size, SHA-1, SHA-256 and release notes |

and one `SHA256SUMS` for every file. The two architectures are separate Velopack channels (`win-x64`, `win-arm64`),
so their files never collide and each copy only sees updates for its own architecture.

### How a copy updates

The app's side is `src/TraysFuneral/Platform/VelopackUpdater.cs` and `src/TraysFuneral.Core/Services/UpdateService.cs`.

1. A little after start-up (45 seconds), and then whenever a day has passed since the last check, the app asks the
   GitHub API for this repository's releases and reads `releases.win-<arch>.json` from each. The time of the last
   check is saved, so restarting does not cause more checks. Automatic checks skip metered connections (set in
   Windows, or roaming, or near a data limit) and do nothing when turned off in Settings. **Check for updates** in
   Settings works on any connection.
2. **Stable** reads stable releases only; **Pre-release** also reads releases marked pre-release on GitHub (tags with a
   suffix, such as `v0.2.0-beta.1`). Going back to Stable never downgrades: the copy waits for a stable version newer
   than the one it runs.
3. A newer version is downloaded in the background: the delta packages from the running version when the chain is
   complete, the full package otherwise. Velopack checks each package against the SHA-256 (or SHA-1) in the feed and
   refuses a mismatch. Every address must be HTTPS; the app refuses anything else, and .NET never follows a redirect
   from HTTPS to HTTP.
4. Settings shows the new version's notes (its section of `CHANGELOG.md`, the same text as the top of its GitHub
   release) and **Restart to update**. Restart exits the app normally, Velopack installs the update and starts the new
   version. Without a restart, the update installs the next time the app starts.

What this does not protect against: the feed and the packages come from the same GitHub release, so someone who could
publish a release on this repository could publish a matching hash. Code signing (SignPath, below) is what would
close that; until then the protection is GitHub's account security (use multi-factor authentication) and HTTPS.

The Store's MSIX is built without Velopack (the updater code and package are left out when `WindowsPackageType` is not
`None`), and a copy that runs with package identity never checks, so the Store stays in charge of Store installs.

## Make a release

1. In `CHANGELOG.md`, move the Unreleased items under a heading `## [1.2.0] - 2027-01-10` (your version and date).
   That section becomes the release notes on GitHub and in the app.
2. Set the version in `src/TraysFuneral/TraysFuneral.csproj` (`<VersionPrefix>1.2.0</VersionPrefix>`) and in
   `src/TraysFuneral/Package.appxmanifest` (`Version="1.2.0.0"`; keep the last part 0). The release workflow stops if
   the tag does not match both.
3. Merge to `master` and wait for the build to pass.
4. Tag the merge commit and push the tag:

   ```
   git tag -a v1.2.0 -m "Tray's Funeral 1.2.0"
   git push origin v1.2.0
   ```

   A tag with a suffix (`v1.2.0-beta.1`) makes a pre-release, which only copies on the Pre-release channel take. Give
   it its own CHANGELOG heading (`## [1.2.0-beta.1]`).
5. The **Release** workflow tests, publishes self-contained x64 and ARM64 builds with the licence and runtime notices
   inside, downloads the previous release's full package so `vpk pack` can make a delta, packs, writes `SHA256SUMS`
   and creates the GitHub Release with the CHANGELOG section and install notes. The notes say plainly that the builds
   are not signed and how to check a download.
6. Check the release page: for each architecture a Setup.exe, a portable zip, the `.nupkg` files and the three feed
   files, then `SHA256SUMS`. On a clean PC, check the hash of Setup.exe, run it, and open Settings, Updates: it should
   show the version and "You have the newest version" after **Check for updates**.

Only the `release` job in the workflow can write to the repository, and only on a tag. Actions are pinned by commit.
Never delete a published release or its `.nupkg` files: copies on older versions read the feed of every release, and
a missing package means they fall back to a full download or fail to update.

### The first release, v0.1.0

`CHANGELOG.md` already has the `## [0.1.0]` section and both version fields say 0.1.0. After merging: optionally add
the date to the heading (`## [0.1.0] - 2026-12-20`) in a small commit, then tag `v0.1.0` on `master` as in step 4.
There is no previous release, so the workflow skips the delta and publishes full packages only; `vpk download` says
"No releases found", which is expected. The second release is the first one an installed copy can update to; tag a
small `v0.1.1` to test the whole path (check, delta download, Restart to update) on a real PC before announcing.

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
  - a privacy line. SignPath's standard one ("This program will not transfer any information to other networked
    systems unless specifically requested by the user or the person installing or operating it.") is not quite true
    any more, because update checks run by themselves unless turned off. Use instead: "Tray's Funeral asks this
    project's GitHub releases for new versions, a little after start-up and once a day, unless you turn that off in
    Settings. It sends no other information to any networked system."
- Signed files must carry the product name and version. The build sets the version from the tag; the product name
  comes from the project (`TraysFuneral`).

Steps:

1. Make the first release as above.
2. Apply at https://signpath.org/ (**Apply**), naming the repository and the release.
3. When accepted, SignPath gives an organization ID, a project slug and a signing policy, and you create an API
   token. Add the token as a repository secret named `SIGNPATH_API_TOKEN` (Settings, Secrets and variables,
   Actions). Never commit it.
4. Add the **Code signing policy** section to `README.md` with the text above.
5. Ask for a pull request that adds SignPath's GitHub action to `release.yml`, between "Publish" and "Pack with
   Velopack": it uploads the unsigned `publish` folder as an artifact, SignPath signs `TraysFuneral.exe` and
   `TraysFuneral.Core.dll` after your approval, and the job downloads the signed files back. Setup.exe, Update.exe and
   the portable zip's launcher are made by `vpk pack`, so they need signing too: either a second SignPath step after
   packing, or `vpk pack --signTemplate` calling SignPath. Use SignPath's current documentation for the action's
   inputs, pin it by commit, and keep `contents: write` in the release job only. Then remove "not code signed" from
   the release notes, the README and the Updates note in the app (`UpdateSourceNote` in both `.resw` files).

## winget

winget installs from the publisher's own HTTPS download, so the GitHub release's Setup.exe files can be used as they
are. Setup.exe is Velopack's installer: `--silent` installs with no window, per user, with no administrator prompt.

1. Make the first release as above.
2. On a Windows PC, install the manifest tool: `winget install Microsoft.WingetCreate`.
3. Create the manifest from the release (use the real version in both URLs):

   ```
   wingetcreate new https://github.com/iiGreenFOXYT/Tray-sFuneral/releases/download/v1.2.0/TraysFuneral-win-x64-Setup.exe https://github.com/iiGreenFOXYT/Tray-sFuneral/releases/download/v1.2.0/TraysFuneral-win-arm64-Setup.exe
   ```

   Answer the prompts:
   - Package identifier: `iiGreenFOXYT.TraysFuneral` (publisher, a dot, the app). The folder in winget-pkgs becomes
     `manifests/i/iiGreenFOXYT/TraysFuneral/1.2.0`.
   - Installer type: `exe`, scope `user`, silent switch `--silent`, architectures `x64` and `arm64` for the two files.
   - Publisher `Karim Yossry`, licence `MIT`, licence URL the `LICENSE` file on GitHub, short description from
     `docs/STORE-LISTING.md`.
4. Check it: `winget validate <manifest folder>`, then test the install in Windows Sandbox with the winget-pkgs script
   `Tools\SandboxTest.ps1 <manifest folder>`.
5. Let `wingetcreate` open the pull request against https://github.com/microsoft/winget-pkgs (it asks for a GitHub
   sign-in), or fork and push the folder yourself. One package version per pull request.
6. Watch the pull request's labels. `Needs-Author-Feedback` means you have 10 days to answer. Unsigned installers may
   be flagged by antivirus scans during validation; signing (above) helps.
7. For each later version: `wingetcreate update iiGreenFOXYT.TraysFuneral --version <new> --urls <x64 Setup.exe> <arm64 Setup.exe> --submit`.
   Copies installed through winget also update themselves; a later `winget upgrade` installs over them.

## What is not automated

- Store packages are built by hand in Visual Studio ([STORE.md](STORE.md)).
- Nothing creates tags or releases except a tag you push.
- winget updates are not automatic; a later pull request could run `wingetcreate update` from the release workflow
  with a token secret.
- Nothing tests an update end to end in CI. Test each release's update on a real PC with the copy from the release
  before it (step 6 above).

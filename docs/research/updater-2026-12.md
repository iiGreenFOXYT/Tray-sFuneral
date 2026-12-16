# Choosing the updater (2026-12-16)

What the owner asked for: updates from this repository's GitHub Releases, small downloads, a per-user installer for
x64 and ARM64 with no administrator prompt, quiet checks, a Stable and a Pre-release channel, and nothing that fights
the Microsoft Store build. The app is unpackaged outside the Store, self-contained, and not code signed yet.

## Options

| Option | Fits | Does not fit |
| --- | --- | --- |
| Velopack (MIT) | Per-user Setup.exe and portable zip, full and delta packages, channels, a GitHub Releases source with pre-release support, a .NET library and a command line (`vpk`) that packs on Windows and, for checking, on Linux | One more package in the app (no dependencies on .NET 10) and a Rust Setup.exe and Update.exe in the release |
| MSIX with App Installer | Windows does the updating | A sideloaded MSIX must be signed with a certificate the PC trusts; the project has no certificate yet ([RELEASING.md](../RELEASING.md)) |
| A hand-written updater (download a zip, swap folders) | No dependency | Every hard part (replacing a running exe, deltas, verifying, rolling back a half-written folder, uninstall) is ours to get right |
| Appcast updaters (WinSparkle, NetSparkle) | Mature, signed appcasts | They download an installer and run it; there is no per-user installer or delta format of their own to pair with |

Velopack does everything on the owner's list with no service to run. Chosen.

## What was checked, and how

- Package: Velopack 1.2.161 on nuget.org, licence expression MIT; the `net10.0` target has no dependencies. API read
  from the package's XML docs: `UpdateManager`, `GithubSource(repoUrl, accessToken, prerelease, downloader)`,
  `IFileDownloader`, `VelopackAsset.SHA1` and `SHA256`, `UpdatePendingRestart`, `WaitExitThenApplyUpdates`, and the
  `VelopackApp` hooks.
- `GithubSource.GetReleaseFeed` (source at tag 1.2.161, `src/lib-csharp`): lists the repository's releases (with or
  without pre-releases), downloads `releases.<channel>.json` from each, and downloads each package from the release it
  is listed in. So each release only needs its own files, and old releases must stay.
- Setup (source at tag 1.2.161, `src/bins/src/commands/install.rs`): installs to `%LOCALAPPDATA%\<packId>`; when that
  folder is not empty it asks, stops the app, and replaces the folder. That is why the app's own data moved to
  `%LOCALAPPDATA%\TraysFuneralData`.
- `vpk pack` 1.2.161 run on Linux against a stub folder, `--channel win-x64`: wrote
  `TraysFuneral-win-x64-Setup.exe`, `TraysFuneral-win-x64-Portable.zip`, `TraysFuneral-0.1.0-win-x64-full.nupkg`,
  `releases.win-x64.json` (with SHA1, SHA256 and the notes as Markdown and HTML), `assets.win-x64.json` and
  `RELEASES-win-x64`. The channel is in every file name, so x64 and ARM64 can share one GitHub release.
- `vpk download github` against this repository with no releases: warns "No releases found" and exits normally, so
  the first release needs no special case.
- `vpk pack` refuses version `0.0.0-ci` (it must be 0.0.1 or more); pull request packs use the csproj version.

## Decisions

- Channels `win-x64` and `win-arm64`; Stable and Pre-release map to GitHub's pre-release flag, not to more channels.
- Automatic checks 45 seconds after start-up, then whenever a day has passed since the last saved check, never on a
  metered connection (Windows' `NetworkInformation` cost: fixed or variable, roaming, near or over the limit).
- Download in the background, install on "Restart to update" or at the next start (Velopack applies a waiting update
  when the app starts). Restart exits through the app's own Exit, so the tray icon does not linger.
- HTTPS only, enforced in the downloader; Velopack verifies the package hash from the feed. No code signing yet:
  stated in the app, the README, the release notes and RELEASING.md, with what it does and does not protect against.
- The Store's MSIX has no updater: Velopack is referenced and `UPDATER` defined only when `WindowsPackageType` is
  `None`, which every Setup, portable and CI build uses.

# Dependencies

One line per package. Add a line here, and to THIRD-PARTY-NOTICES.md if it ships, in the same pull request that adds a package.

| Package | Version | License | Ships | Why |
| --- | --- | --- | --- | --- |
| Microsoft.WindowsAppSDK | 1.8.260921001 | Microsoft Software License Terms | Yes | WinUI 3, windowing, MRT Core resources, MSIX tooling. Pulls in Microsoft.Windows.SDK.BuildTools (build only) |
| H.NotifyIcon.WinUI | 2.4.1 | MIT | Yes | The tray icon and its right-click menu |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | Yes | Observable properties and relay commands in the view models (referenced by Core and the app) |
| Interop.UIAutomationClient | 10.19041.0 | MIT | Yes | UI Automation's COM API, used to read the tray icons without referencing WPF |
| Velopack | 1.2.161 | MIT | Yes, in Setup and portable builds only | The updater: checks this repository's GitHub Releases, downloads delta or full packages, verifies their SHA against the feed, installs on restart, and runs the install and uninstall steps. No dependencies on .NET 10. Left out of the Store's MSIX (referenced only when `WindowsPackageType` is `None`). Its Setup.exe and Update.exe (Rust, also MIT) come from `vpk pack` |
| xunit | 2.9.3 | Apache-2.0 | No (tests) | Test framework |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 | No (tests) | Runs xunit tests under `dotnet test` |
| Microsoft.NET.Test.Sdk | 18.0.1 | MIT | No (tests) | Test host for `dotnet test` |
| Saqr Icons (artwork, not a package) | commit c51c245 | CC BY 4.0 and ISC (Feather-derived icons also MIT) | Yes, compiled in | The fourteen interface icons, copied by `scripts/sync-icons.mjs`; see ICON-LICENSES.md |
| Pillow (Python, not NuGet) | any recent | MIT-CMU (HPND) | No (tooling) | `scripts/make-icons.py` resizes the brand art into the icons |

Transitive packages that ship (pulled in by the ones above): H.NotifyIcon and H.GeneratedIcons.System.Drawing 2.4.1 (MIT), System.Drawing.Common and Microsoft.Win32.SystemEvents 10.0.0 (MIT), System.Numerics.Tensors 9.0.0 (MIT, through Microsoft.WindowsAppSDK.ML), Microsoft.Web.WebView2 1.0.3179.45 (Microsoft BSD-style), and the Windows App SDK component packages (Microsoft Software License Terms). Checked with `dotnet list src/TraysFuneral/TraysFuneral.csproj package --include-transitive`.

The self-contained builds on GitHub Releases also carry the .NET 10 runtime (MIT).

## Build and release tooling (not shipped)

| Tool | Version | Why |
| --- | --- | --- |
| actions/checkout | v7.0.1, pinned by commit | Checks out the repository in CI |
| actions/setup-dotnet | v6.1.0, pinned by commit | Installs the .NET 10 SDK in CI |
| actions/upload-artifact | v7.0.2, pinned by commit | Keeps builds, screenshots and release zips between jobs |
| actions/download-artifact | v8.0.2, pinned by commit | Collects the release zips in the release job |
| GitHub CLI (`gh`, on the runner) | runner's version | Creates the GitHub Release |
| vpk (Velopack's command line, a .NET tool) | 1.2.161, pinned in release.yml | Packs each release: Setup.exe, the portable zip, full and delta packages, the update feed. Same version as the Velopack package |

## Windows features used, not packages

None of these is a dependency to install; they ship with Windows. Listed so reviewers can see every outside surface
the app touches: UI Automation (UIAutomationCore, through Interop.UIAutomationClient), `Shell_NotifyIconGetRect`,
`EnumWindows` and message-only windows, `SendInput` and `SetCursorPos` (clicking an app's own icon, Windows+V),
`RegisterHotKey`, `SetThreadExecutionState`, the registry values HKCU\Control Panel\NotifyIconSettings\*\IsPromoted
and HKCU\...\Explorer\EnableAutoTray, the StartupTask API (Store build), the `ms-settings:` and `ms-screenclip:`
addresses, and `NetworkInformation` (whether the connection is metered, before an automatic update check).

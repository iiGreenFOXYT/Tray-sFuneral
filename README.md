![Tray's Funeral](assets/brand/banner.png)

# Tray's Funeral

[![Build](https://github.com/iiGreenFOXYT/Tray-sFuneral/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/iiGreenFOXYT/Tray-sFuneral/actions/workflows/build.yml)
[![Licence: MIT](https://img.shields.io/github/license/iiGreenFOXYT/Tray-sFuneral)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/iiGreenFOXYT/Tray-sFuneral?include_prereleases&sort=semver)](https://github.com/iiGreenFOXYT/Tray-sFuneral/releases)

Tray's Funeral puts every app in your Windows notification area into one list you open with a click or
**Windows+Alt+A**. Click an app to open it, or use its row to open its menu, end it, restart it or pin it to the top.
Eight tiles above the list do the rest: show all icons on the taskbar, keep the PC awake, and open the volume mixer,
Snipping Tool, clipboard history, Task Manager, startup apps and the apps using the most memory.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/hub-en-us-dark.png">
  <img alt="The Tray's Funeral flyout: a search box, eight quick tool tiles, and a list of tray apps with their memory use" src="docs/screenshots/hub-en-us-light.png" width="400">
</picture>

It does this from outside Explorer: nothing is injected into Windows, and closing the app leaves Windows as it was.
English and Arabic, following the Windows display language.

## The hub

- **Every tray app, by name**, including the hidden ones. On Windows 11 the app works out which program owns each
  icon from the records Windows keeps for them, and checks each one is really there with `Shell_NotifyIconGetRect`.
  Each row shows the memory used by all of that program's processes together.
- **Click a row** (or press Enter on it) and the app gets the same click as its own icon, usually opening its window.
  **Open its menu** on the row menu gives the app's own right-click menu. The flyout closes first, then the app's
  icon is clicked, opening the hidden icons flyout when the icon is in there.
- **End task** or **Start** on each row; **Restart**, **Pin to top** and **Open file location** on the row menu
  (right-click, Shift+F10 or the Menu key). Pinned apps stay at the top, and stay listed when they are not running so
  you can start them from here.
- **End selected**, **Start selected** and **End all** work on several apps at once, only on the rows the list
  shows, and ask first.
- **Search** filters apps and tools together. Enter runs the first match; Down moves into the results.
- Never listed or ended: Windows components (`explorer.exe`, `dwm.exe`, `svchost.exe` and the rest of
  `src/TraysFuneral.Core/Safety/ExclusionList.cs`), anything that runs from the Windows folder, services, other
  users' apps and Tray's Funeral itself. Apps running as administrator are listed, but Windows does not let a normal
  app end them.
- An icon whose program cannot be identified is listed so you can click it, without End task.

## Quick tools

| Tile | What it does |
| --- | --- |
| All icons | Shows every app's icon on the taskbar instead of in hidden icons. On Windows 11 it sets the same per-app switch as Settings, Taskbar, for every app, and for new ones while it is on. Turning it off writes back what each icon had. On Windows 10 it turns on "Always show all icons" and turns it back |
| Keep awake | The PC and screen do not sleep until you turn it off or exit the app. The power plan is not changed |
| Volume | Opens the Windows volume mixer, with a slider per app |
| Screenshot | Starts Snipping Tool's capture bar |
| Clipboard | Opens clipboard history (the same as Windows+V) |
| Task Manager | Opens Task Manager |
| Startup | Opens the startup apps page |
| Memory | Lists the ten apps using the most memory, each app's processes added up, with End task |

## Startup apps

- Entries from the registry (this user and all users) and from both Startup folders, with a search box.
- Enable or disable this user's entries. Tray's Funeral writes the same switch as Task Manager and Settings, so
  nothing is deleted and you can undo a change in any of the three. A disabled entry shows the date Windows recorded.
- All-users entries and Windows components are shown read only.

## Settings

- **Keyboard shortcut**: Windows, Ctrl, Alt and Shift boxes and a key. A shortcut another app already uses is refused
  and the old one stays. Turn it off if you only use the icon.
- **Show all icons on the taskbar**: the same switch as the tile.
- **Start with Windows**: off until you turn it on. The zip version writes its own entry under this user's Run key;
  the Store version uses its startup task. Both show in Task Manager.

## Keyboard

| Keys | What they do |
| --- | --- |
| `Windows+Alt+A` | Open or close the flyout from anywhere (changeable) |
| Typing | Search apps and tools; `Enter` runs the first match, `Down` moves into the results |
| `Enter` on a row | Click the app's icon (or start it, when it is stopped) |
| `Shift+F10` or Menu key | Row menu |
| `Ctrl+F` | Back to the search box |
| `F5` | Refresh the page |
| `Ctrl+A` | Select all rows, or clear the selection (outside the search box) |
| `Delete` | End the selected apps, or disable the selected startup entries (asks first) |
| `Esc` | Clear the search, then go back, then close |

Narrator reads each row and tile by name (and a switch's state) and announces the status line when it changes.

Right-click the Tray's Funeral icon for **Open Tray's Funeral** and **Exit**.

## What Windows does not allow

Tray's Funeral does not patch Explorer, so it cannot hide the Windows tray, change what the hidden icons arrow opens,
reorder the taskbar's icons, show the tray on every monitor or edit Quick Settings. Tools that do those things load
code into Explorer. The research is in [docs/research/tray-replacement-2026-12.md](docs/research/tray-replacement-2026-12.md);
the plan is in [docs/VISION.md](docs/VISION.md).

## Install

Releases are on the [Releases page](https://github.com/iiGreenFOXYT/Tray-sFuneral/releases).

- **Setup:** download `TraysFuneral-win-x64-Setup.exe` (most PCs) or `TraysFuneral-win-arm64-Setup.exe` (Windows on
  Arm) and run it. It installs for your Windows account only, with no administrator prompt, and adds Tray's Funeral
  to the Start menu. Remove it from Settings, Apps; that also puts back the icon settings "All icons" changed.
- **Portable:** download `TraysFuneral-win-x64-Portable.zip` (or the arm64 one), extract it to a folder and run
  `TraysFuneral.exe`. To remove it, choose **Exit** from its tray icon and delete the folder.

Both update themselves from the Releases page. A little after start-up and then once a day the app checks quietly,
skipping metered connections, and downloads a new version in the background; **Restart to update** in Settings
installs it, or it installs the next time the app starts. Settings, Updates also has Check for updates, automatic
checks on or off, and Stable or Pre-release. Updates are HTTPS only, and each download is checked against the SHA-256
in the release's update feed. This is the only time the app uses the network. How it works:
[docs/RELEASING.md](docs/RELEASING.md).

The builds are not code signed yet, so SmartScreen may warn the first time you run Setup or the app. Check the
download against `SHA256SUMS` (`Get-FileHash .\TraysFuneral-win-x64-Setup.exe`) before choosing **More info** and
**Run anyway**. A signed Microsoft Store version is being prepared ([docs/STORE.md](docs/STORE.md)); it is updated by
the Store and has no updater of its own.

It runs on Windows 10 version 2004 (build 19041) or later and Windows 11, on x64 or ARM64.

If the app crashes, it writes a report on your PC (Settings, Crash reports, Open the log folder). Attach it to an
[issue](https://github.com/iiGreenFOXYT/Tray-sFuneral/issues) or send it to karemyossry147@gmail.com.

## Build

WinUI 3 compiles its XAML only on Windows. You need the .NET 10 SDK; Visual Studio 2022 or later with the "Windows application development" workload is needed for Store packages.

```powershell
git clone https://github.com/iiGreenFOXYT/Tray-sFuneral.git
cd Tray-sFuneral
.\build-windows.ps1                    # Release, x64
.\build-windows.ps1 -Platform arm64    # Release, ARM64
```

The script makes an unpackaged build you can run directly from `src\TraysFuneral\bin\<platform>\Release\`. In VS Code, press F5 to build and run the x64 Debug version.

Run the unit tests for the services, view models and safety rules (they run on any OS):

```powershell
dotnet test tests/TraysFuneral.Core.Tests/TraysFuneral.Core.Tests.csproj
```

Warnings fail the build. Every push and pull request runs the tests and builds Release for x64 and ARM64 on GitHub Actions and uploads each build as an artifact named `TraysFuneral-Release-<platform>`. Pull requests that change `src/` also get every screen redrawn with sample data in both languages and themes, and a tray report from a real Windows 11 taskbar ([docs/SCREENSHOTS.md](docs/SCREENSHOTS.md)).

For the Microsoft Store package, see [docs/STORE.md](docs/STORE.md).

## Project layout

| Path | What |
| --- | --- |
| `src/TraysFuneral.Core/` | Everything that is not Windows UI, so it builds and is tested on any OS |
| `src/TraysFuneral.Core/Abstractions/` | Interfaces for the parts of Windows the app uses: tray icons, processes, the registry, the shortcut, keep awake, Windows tools, dialogs, text |
| `src/TraysFuneral.Core/Services/` | Working out which program owns each tray icon; ending and starting apps; show all icons; memory; the shortcut; settings; startup entries. All work runs off the UI thread |
| `src/TraysFuneral.Core/ViewModels/` | The hub, the startup, memory and settings pages, and the window that holds them (CommunityToolkit.Mvvm) |
| `src/TraysFuneral.Core/Safety/` | `ProcessGuard` and `ExclusionList`: what the app may never touch |
| `src/TraysFuneral.Core/Presentation/` | Search matching, memory amounts, path checks and Arabic plural forms |
| `src/TraysFuneral/` | The WinUI 3 app: views, the tray icon, `AppServices.cs` (wires everything together) |
| `src/TraysFuneral/Icons/` | `SaqrIcon` and the generated Saqr Icons path data (`scripts/sync-icons.mjs`) |
| `src/TraysFuneral/Screenshots/` | Screenshot mode and its sample data; see [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) |
| `src/TraysFuneral/Platform/` | The Windows side of each interface, one API each: UI Automation, Shell_NotifyIconGetRect, processes, the registry, RegisterHotKey, SetThreadExecutionState, dialogs, resources, the tray report |
| `src/TraysFuneral/Strings/en-US`, `ar` | Every user-facing string |
| `src/TraysFuneral/Assets/` | Icons and tiles, generated from `assets/brand/` by `scripts/make-icons.py` |
| `tests/TraysFuneral.Core.Tests/` | Unit tests, with fakes for every interface |
| `docs/` | The plan (`VISION.md`), research, Store and release steps, listing text, donations, dependencies, icon licences |

To remake the app icon and tiles after changing the brand art: `pip install pillow`, then `python scripts/make-icons.py`. To add an interface icon, see [docs/ICON-LICENSES.md](docs/ICON-LICENSES.md).

## When something doesn't work

- **An app is missing from the list.** Apps on the exclusion list never appear. Clear the search box and select
  Refresh. If it is still missing, run `TraysFuneral.exe --tray-report report.txt` and attach the file to a bug
  report; it shows what Windows reported and what the app made of it.
- **An app shows "Can't tell which program this is".** Windows had no record linking that icon to a program. You can
  still click it; End task needs the program, so use Task Manager.
- **Clicking an app does nothing.** Some apps only react to a double click on their icon. Use "Open its menu".
- **The memory differs from Task Manager.** The figure is the working set of every process running from the app's
  program file; Task Manager groups some apps differently.
- **"Couldn't end" an app.** It is probably running as administrator. Windows components are refused on purpose.
- **A startup entry can't be changed.** All-users entries need administrator rights; change them in Task Manager.

## Contributing

Issues and pull requests are welcome, including Arabic wording fixes and new languages. Start with
[CONTRIBUTING.md](CONTRIBUTING.md); [docs/CONTRIBUTING-IDEAS.md](docs/CONTRIBUTING-IDEAS.md) lists small tasks to begin
with. Everyone taking part follows the [code of conduct](CODE_OF_CONDUCT.md). Report security problems privately as
described in [SECURITY.md](SECURITY.md).

## Support

Tray's Funeral is free and made in spare time by one person. If it saves you time, you can support it through GitHub
Sponsors, with the **Sponsor** button at the top of this repository. The Sponsors profile is being set up; until it is
approved the button does not show. Money goes to time spent on fixes and to the Microsoft Store and code signing
work. Reporting bugs, fixing a translation or telling someone about the app helps as much.

<!-- After the Ko-fi page exists (docs/DONATE.md): Or leave a one-off tip on [Ko-fi](https://ko-fi.com/YOUR-KO-FI-NAME). -->

## Licence

MIT License, copyright (c) 2026 Karim Yossry ([LICENSE](LICENSE)). You may use, copy, change and share the app and
its code, including in other projects, as long as the licence and copyright notice go with it. Third-party packages
and the Saqr Icons artwork keep their own licences, listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

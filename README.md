![Tray's Funeral](assets/brand/banner.png)

# Tray's Funeral

Tray's Funeral is a small Windows app that lives in the system tray. Click its icon to see the apps that have an icon in your tray, end the ones you do not need, and start them again later. A second page lists the apps that start with Windows and lets you switch this user's entries on or off.

The app is in English and Arabic. It follows the Windows display language, and the Arabic layout runs right to left.

## What it does

**Tray apps**

- Lists the apps that show an icon in the notification area, including hidden (overflow) icons.
- Ends one app from its row, or several at once with **End selected** or **End all**.
- Starts an ended app again from its row or with **Start selected**.
- Asks before **End selected** and **End all**, and lists the apps it is about to end.

**Startup apps**

- Lists startup entries from the registry (this user and all users) and from both Startup folders.
- Enables or disables this user's entries. It uses the same switch as Task Manager and Settings, so nothing is deleted and a change can be undone from any of them.
- Shows all-users entries as read only, because changing them needs administrator rights.
- Asks before disabling, and lists the entries it is about to disable.

**Safety**

- Windows components are never listed and never ended: `explorer.exe`, `csrss.exe`, `dwm.exe`, `svchost.exe` and the others in `src/TraysFuneral.Core/Safety/ExclusionList.cs`, plus anything that runs from the Windows folder.
- Services, other users' processes and Tray's Funeral itself are never listed.
- Before ending a process the app checks that the process ID still belongs to the same program, so a reused ID never ends the wrong app.
- Startup entries that point at Windows components are read only.

## Keyboard shortcuts

These work while the Tray's Funeral window is open.

| Keys | Tray apps page | Startup apps page |
| --- | --- | --- |
| `Ctrl+A` | Select all, or clear the selection | Select all entries you can change, or clear the selection |
| `Delete` | End the selected apps (asks first) | Disable the selected entries (asks first) |
| `Esc` | Close the window | Go back to the tray apps page |

## Using it

- **Left-click** the tray icon to open or close the window.
- **Right-click** the tray icon for **Open Tray's Funeral** and **Exit**.
- The gear button opens the startup page; the back arrow returns. The refresh button reloads the page you are on.
- The window closes when you click elsewhere, like the other tray flyouts in Windows.

## Requirements

- Windows 10 version 2004 (build 19041) or later, or Windows 11.
- x64 or ARM64. (The project also builds for x86, but CI does not test it.)

## Building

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

Warnings fail the build. Every push and pull request runs the tests and builds Release for x64 and ARM64 on GitHub Actions and uploads each build as an artifact named `TraysFuneral-Release-<platform>`.

For the Microsoft Store package, see [docs/STORE.md](docs/STORE.md).

## Project layout

| Path | What |
| --- | --- |
| `src/TraysFuneral.Core/` | Everything that is not Windows UI, so it builds and is tested on any OS |
| `src/TraysFuneral.Core/Abstractions/` | Interfaces for the parts of Windows the app uses: tray icons, processes, the registry, dialogs, text |
| `src/TraysFuneral.Core/Services/` | Finding, ending and starting tray apps; reading and switching startup entries. All work runs off the UI thread |
| `src/TraysFuneral.Core/ViewModels/` | The tray page, the startup page and the window that holds them (CommunityToolkit.Mvvm) |
| `src/TraysFuneral.Core/Safety/` | `ProcessGuard` and `ExclusionList`: what the app may never touch |
| `src/TraysFuneral/` | The WinUI 3 app: views, the tray icon, `AppServices.cs` (wires everything together) |
| `src/TraysFuneral/Platform/` | The Windows side of each interface: UI Automation, processes, the registry, dialogs, resources |
| `src/TraysFuneral/Strings/en-US`, `ar` | Every user-facing string |
| `src/TraysFuneral/Assets/` | Icons and tiles, generated from `assets/brand/` by `scripts/make-icons.py` |
| `tests/TraysFuneral.Core.Tests/` | Unit tests, with fakes for every interface |
| `docs/` | Store steps and dependencies |

To remake the icons after changing the brand art: `pip install pillow`, then `python scripts/make-icons.py`.

## Troubleshooting

- **An app is missing from the tray list.** Some apps draw their icon in a way UI Automation cannot read, and apps hidden by the exclusion list never appear. Press refresh.
- **"Could not end" an app.** Apps running as administrator cannot be ended from a normal app, and Windows components are refused on purpose.
- **A startup entry cannot be changed.** All-users entries need administrator rights; change them in Task Manager instead.

## Contributing

Issues and pull requests are welcome; see [CONTRIBUTING.md](CONTRIBUTING.md). Report security problems privately as described in [SECURITY.md](SECURITY.md).

## License

Tray's Funeral is open source under the [MIT License](LICENSE), copyright (c) 2026 Karim Yossry. Third-party packages keep their own licenses, listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

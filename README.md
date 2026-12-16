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

- Windows components are never listed and never ended: `explorer.exe`, `csrss.exe`, `dwm.exe`, `svchost.exe` and the others in `Helpers/ExclusionList.cs`, plus anything that runs from the Windows folder.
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

The script makes an unpackaged build you can run directly from `bin\<platform>\Release\`. In VS Code, press F5 to build and run the x64 Debug version.

Run the tests (they run on any OS):

```powershell
dotnet test tests/TraysFuneral.Tests/TraysFuneral.Tests.csproj
```

Every push and pull request builds Release for x64 and ARM64 on GitHub Actions and uploads each build as an artifact named `TraysFuneral-Release-<platform>`.

For the Microsoft Store package, see [docs/STORE.md](docs/STORE.md).

## Project layout

| Path | What |
| --- | --- |
| `App.xaml`, `MainWindow.xaml` | App start and the hidden window that owns the tray icon |
| `Views/FlyoutPanel.xaml` | The window with both pages, the shortcuts and the confirmation dialog |
| `ViewModels/` | Commands and state for each page (CommunityToolkit.Mvvm) |
| `Services/` | Tray detection (UI Automation), ending and starting processes, startup entries, the safety gate |
| `Helpers/ExclusionList.cs` | Which processes and startup entries are protected or hidden |
| `Strings/en-US`, `Strings/ar` | Every user-facing string |
| `tests/TraysFuneral.Tests` | Tests for the safety rules, startup values and string parity |
| `docs/` | Store steps and dependencies |

## Troubleshooting

- **An app is missing from the tray list.** Some apps draw their icon in a way UI Automation cannot read, and apps hidden by the exclusion list never appear. Press refresh.
- **"Could not end" an app.** Apps running as administrator cannot be ended from a normal app, and Windows components are refused on purpose.
- **A startup entry cannot be changed.** All-users entries need administrator rights; change them in Task Manager instead.

## License

Copyright (c) 2026 iiGreenFOXYT. All rights reserved. This is proprietary software; see [LICENSE](LICENSE). Third-party packages keep their own licenses, listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

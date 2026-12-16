![Tray's Funeral](assets/brand/banner.png)

# Tray's Funeral

Tray's Funeral lists the apps in your Windows notification area and lets you end them or start them again. A second
page turns startup apps on and off.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/tray-en-us-dark.png">
  <img alt="The Tray's Funeral flyout listing six apps from the notification area" src="docs/screenshots/tray-en-us-light.png" width="380">
</picture>

It opens from its own icon in the notification area and closes when you click somewhere else, like the volume and
network flyouts. It is in English and Arabic and follows the Windows display language.

## Tray apps

- One row for each app with an icon in the notification area, including icons in the overflow menu.
- **End task** on a running app's row ends it; **Start** on an app you ended opens it again. **End selected**,
  **Start selected** and **End all** work on several apps at once.
- **End selected** and **End all** list the apps and ask first, since unsaved work in them is lost.
- Never listed: Windows components (`explorer.exe`, `dwm.exe`, `svchost.exe` and the rest of
  `src/TraysFuneral.Core/Safety/ExclusionList.cs`), anything that runs from the Windows folder, services, other
  users' apps, and Tray's Funeral itself.
- Before ending an app it checks that the process ID still belongs to the same program, so a reused ID never ends
  the wrong one.
- Apps running as administrator can't be ended from here.

## Startup apps

- Entries from the registry (this user and all users) and from both Startup folders.
- Enable or disable this user's entries. Tray's Funeral writes the same switch as Task Manager and Settings, so
  nothing is deleted and you can undo a change in any of the three.
- All-users entries and Windows components are shown read only; changing them needs administrator rights.
- Disabling lists the entries and asks first.

## Keyboard

While the window is open:

| Keys | Tray apps | Startup apps |
| --- | --- | --- |
| `Ctrl+A` | Select all, or clear the selection | Select every entry you can change, or clear the selection |
| `Delete` | End the selected apps (asks first) | Disable the selected entries (asks first) |
| `Esc` | Close the window | Back to tray apps |

Left-click the icon in the notification area to open or close the window; right-click it for **Open Tray's Funeral**
and **Exit**. The gauge button opens startup apps and the arrow goes back. Refresh reloads the page you're on.

## Install

There is no release yet. Build it from source as below; a Microsoft Store listing is being prepared
([docs/STORE.md](docs/STORE.md)). It runs on Windows 10 version 2004 (build 19041) or later and Windows 11, on x64 or
ARM64.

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

Warnings fail the build. Every push and pull request runs the tests and builds Release for x64 and ARM64 on GitHub Actions and uploads each build as an artifact named `TraysFuneral-Release-<platform>`. Pull requests that change `src/` also get the screenshots in `docs/screenshots/`, redrawn with sample data ([docs/SCREENSHOTS.md](docs/SCREENSHOTS.md)).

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
| `src/TraysFuneral/Icons/` | `SaqrIcon` and the generated Saqr Icons path data (`scripts/sync-icons.mjs`) |
| `src/TraysFuneral/Screenshots/` | Screenshot mode and its sample data; see [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) |
| `src/TraysFuneral/Platform/` | The Windows side of each interface: UI Automation, processes, the registry, dialogs, resources |
| `src/TraysFuneral/Strings/en-US`, `ar` | Every user-facing string |
| `src/TraysFuneral/Assets/` | Icons and tiles, generated from `assets/brand/` by `scripts/make-icons.py` |
| `tests/TraysFuneral.Core.Tests/` | Unit tests, with fakes for every interface |
| `docs/` | Store steps and listing text, dependencies, icon licences, design research |

To remake the app icon and tiles after changing the brand art: `pip install pillow`, then `python scripts/make-icons.py`. To add an interface icon, see [docs/ICON-LICENSES.md](docs/ICON-LICENSES.md).

## When something doesn't work

- **An app is missing from the list.** Some apps draw their icon in a way UI Automation can't read, and apps on the
  exclusion list never appear. Select refresh.
- **"Couldn't end" an app.** It is probably running as administrator. Windows components are refused on purpose.
- **A startup entry can't be changed.** All-users entries need administrator rights; change them in Task Manager.

## Contributing and license

Issues and pull requests are welcome; see [CONTRIBUTING.md](CONTRIBUTING.md). Report security problems privately as
described in [SECURITY.md](SECURITY.md).

MIT License, copyright (c) 2026 Karim Yossry ([LICENSE](LICENSE)). Third-party packages and the Saqr Icons artwork
keep their own licenses, listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

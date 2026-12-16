# AGENTS.md: Tray's Funeral

A short map for anyone (person or agent) changing this repository.

## What this is

A WinUI 3 tray app (.NET 10, Windows App SDK 1.6, CommunityToolkit.Mvvm, H.NotifyIcon.WinUI). It lists the apps in the system tray so the user can end or restart them, and manages startup apps. Proprietary, all rights reserved (`LICENSE`). Meant for the Microsoft Store (`docs/STORE.md`).

## Commands

| Task | Command |
| --- | --- |
| Build (Windows only) | `.\build-windows.ps1` or `.\build-windows.ps1 -Platform arm64` |
| Tests (any OS) | `dotnet test tests/TraysFuneral.Tests/TraysFuneral.Tests.csproj` |
| Store package | Visual Studio, see `docs/STORE.md` |

CI (`.github/workflows/build.yml`) runs the tests and builds Release for x64 and arm64, uploading each build as an artifact.

## Layout

| Path | What |
| --- | --- |
| `Views/FlyoutPanel.xaml(.cs)` | Both pages, keyboard shortcuts, confirmation dialog, right-to-left layout |
| `ViewModels/` | Page state and commands |
| `Services/ProcessSafety.cs` | The one gate for listing, ending or starting a process |
| `Services/StartupService.cs` | Startup entries through the StartupApproved values Task Manager uses |
| `Helpers/ExclusionList.cs` | Protected Windows processes and the owner's hidden apps |
| `Strings/en-US`, `Strings/ar` | Every user-facing string |

## Rules

- **Safety.** Never list, end or disable a Windows component, a service, another user's process or this app. Every process goes through `ProcessSafety.CanTouch`; add names to `ExclusionList` rather than special-casing elsewhere. Anything in the Windows folder is protected. Bulk actions (end selected, end all, disable selected, the Delete key) ask first and list what they will touch.
- **Startup changes are reversible.** Write StartupApproved values; never delete or move a Run value or a shortcut. All-users entries stay read only.
- **English and Arabic are equal.** Every user-facing string lives in both `.resw` files, written natively, with the same keys and placeholders (a test checks). XAML uses `x:Uid`; code uses `Helpers/Strings.cs`. Layout direction comes from the `FlowDirection` string; use `MirroredWhenRightToLeft` on directional icons.
- **No network.** The app makes no network calls and the manifest asks for no network capability. Keep it that way.
- **Dependencies.** Every package has a line in `docs/DEPENDENCIES.md`; shipped ones also go in `THIRD-PARTY-NOTICES.md`.
- **Manifest identity** is a placeholder until the Partner Center values are filled in (`docs/STORE.md`).
- **Writing.** Plain English, no em or en dashes.

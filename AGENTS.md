# AGENTS.md: Tray's Funeral

A short map for anyone (person or agent) changing this repository.

## What this is

A WinUI 3 tray app (.NET 10, Windows App SDK 1.8, CommunityToolkit.Mvvm, H.NotifyIcon.WinUI). It lists the apps in the system tray so the user can end or restart them, and manages startup apps. Open source under the MIT License (`LICENSE`). Meant for the Microsoft Store (`docs/STORE.md`).

## Commands

| Task | Command |
| --- | --- |
| Tests (any OS) | `dotnet test tests/TraysFuneral.Core.Tests/TraysFuneral.Core.Tests.csproj` |
| Build (Windows only) | `.\build-windows.ps1` or `.\build-windows.ps1 -Platform arm64` |
| Icons | `python scripts/make-icons.py` (Pillow), after changing `assets/brand/` |
| Store package | Visual Studio, see `docs/STORE.md` |

CI (`.github/workflows/build.yml`) runs the tests and builds Release for x64 and arm64, uploading each build as an artifact.

## Layout

| Path | What |
| --- | --- |
| `src/TraysFuneral.Core/Abstractions/` | Interfaces for Windows: `ITrayIconSource`, `IProcessHost`, `IStartupStore`, `IDialogService`, `ILocalizer` |
| `src/TraysFuneral.Core/Services/` | `TrayAppService`, `StartupService`: the behaviour, run off the UI thread |
| `src/TraysFuneral.Core/ViewModels/` | `TrayAppsViewModel`, `StartupViewModel`, `ShellViewModel` (page, header, keyboard shortcuts) |
| `src/TraysFuneral.Core/Safety/` | `ProcessGuard` (the one gate), `ExclusionList`, StartupApproved values, command line parsing |
| `src/TraysFuneral/AppServices.cs` | Composition root: picks the implementation for each interface |
| `src/TraysFuneral/Platform/` | Windows implementations: UI Automation, `Process`, registry, `ContentDialog`, MRT resources |
| `src/TraysFuneral/Views/FlyoutPanel.xaml(.cs)` | The window; code-behind is wiring and window placement only |
| `src/TraysFuneral/Strings/en-US`, `ar` | Every user-facing string |
| `assets/brand/` | The owner's logo and banner, kept unchanged; `src/TraysFuneral/Assets/` is generated from them |
| `tests/TraysFuneral.Core.Tests/` | Unit tests and the fakes in `Fakes/` |

## Rules

- **Safety.** Never list, end or disable a Windows component, a service, another user's process or this app. Every process goes through `ProcessGuard.CanTouch`; add names to `ExclusionList` rather than special-casing elsewhere. Anything in the Windows folder is protected. Bulk actions (end selected, end all, disable selected, the Delete key) ask first and list what they will touch.
- **Startup changes are reversible.** Write StartupApproved values; never delete or move a Run value or a shortcut. All-users entries stay read only.
- **Structure.** Behaviour lives in Core behind the interfaces and has tests. `Platform/` classes stay thin wrappers. Blocking work runs off the UI thread; Core uses `ConfigureAwait(false)` in services, never in view models.
- **Code quality.** Nullable is on and warnings are errors (`Directory.Build.props`). Public types and members have XML docs. Style follows `.editorconfig`.
- **English and Arabic are equal.** Every user-facing string lives in both `.resw` files, written natively, with the same keys and placeholders (a test checks). XAML uses `x:Uid`; code uses `ILocalizer`. Layout direction comes from the `FlowDirection` string; use `MirroredWhenRightToLeft` on directional icons.
- **No network.** The app makes no network calls and the manifest asks for no network capability. Keep it that way.
- **Dependencies.** Every package has a line in `docs/DEPENDENCIES.md`; shipped ones also go in `THIRD-PARTY-NOTICES.md`. New packages must have a licence compatible with MIT distribution.
- **Icons.** Never edit `src/TraysFuneral/Assets/` by hand; change `scripts/make-icons.py` or the brand art and rerun it.
- **Manifest identity** is a placeholder until the Partner Center values are filled in (`docs/STORE.md`).
- **Writing.** Plain English, no em or en dashes.

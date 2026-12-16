# AGENTS.md: Tray's Funeral

A short map for anyone (person or agent) changing this repository.

## What this is

A WinUI 3 app (.NET 10, Windows App SDK 1.8, CommunityToolkit.Mvvm, H.NotifyIcon.WinUI) that replaces the trip
through the Windows notification area with one flyout, opened from its tray icon or a global shortcut (Win+Alt+A by
default): every tray app by name (click to open it, row menu for its own menu, pin, restart, end), eight quick tools
(show all icons, keep awake, volume mixer, Snipping Tool, clipboard history, Task Manager, startup apps, memory), and
pages for startup apps, memory use and settings. Open source under the MIT License (`LICENSE`). Meant for the
Microsoft Store (`docs/STORE.md`). The plan is `docs/VISION.md`; the research behind it is
`docs/research/tray-replacement-2026-12.md`.

Product rule from the owner: every feature must cut steps for a real task. No filler, no marketing text in the app,
keyboard first, one click to the common actions.

## Commands

| Task | Command |
| --- | --- |
| Tests (any OS) | `dotnet test tests/TraysFuneral.Core.Tests/TraysFuneral.Core.Tests.csproj` |
| Build (Windows only) | `.\build-windows.ps1` or `.\build-windows.ps1 -Platform arm64` |
| What the app sees in the tray | `TraysFuneral.exe --tray-report report.txt` (reads only; opens the hidden icons flyout once) |
| Screenshots | `TraysFuneral.exe --screenshot <en-US or ar> <Light or Dark> <folder>` (`docs/SCREENSHOTS.md`) |
| Icons | `python scripts/make-icons.py` (Pillow), after changing `assets/brand/` |
| Interface icons | add the name to `scripts/sync-icons.mjs`, run `node scripts/sync-icons.mjs` |
| Store package | Visual Studio, see `docs/STORE.md` |
| Release | set the version in the csproj and manifest, push a `v*` tag; `.github/workflows/release.yml` packs with Velopack (`docs/RELEASING.md`) |

CI: `build.yml` runs the tests and builds Release for x64 and arm64; `screenshots.yml` draws every screen in both
languages and themes and runs `--tray-report` against a test icon on `windows-2025`; `release.yml` packs Setup.exe,
the portable zip, update packages and feeds with Velopack and publishes them on tags. Actions are pinned by commit and every workflow starts with `permissions: {}`.

Checking app code on Linux: the WinUI project cannot build there (the XAML compiler is a Windows program), but its
C# can be type-checked with a scratch project that compiles `Platform/`, `Converters/`, `Icons/`, `Screenshots/`,
`Views/*.cs` and the code-behind against the same packages, with a stub partial class per XAML file holding the
`x:Name` fields, and `-p:AppxGeneratePriEnabled=false`. Define `DISABLE_XAML_GENERATED_MAIN` and `UPDATER` (and
reference Velopack) to check the updater; check once more without `UPDATER` for the Store build. XAML itself is only
checked by CI.

## Layout

| Path | What |
| --- | --- |
| `src/TraysFuneral.Core/Abstractions/` | Interfaces for Windows: tray icons (`ITrayIconSource`, `ITrayShell`, `INotifyIconStore`, `ITrayIconInvoker`), `IProcessHost`, `IStartupStore`, `IShellService`, `ISystemLauncher`, `IKeepAwake`, `IHotkeyRegistrar`, `ISelfStartup`, `ISettingsFile`, `IDialogService`, `ILocalizer` |
| `src/TraysFuneral.Core/Services/` | `TrayIconResolver` (which program owns each icon), `TrayAppService`, `ShowAllIconsService`, `MemoryService`, `HotkeyService`, `KeepAwakeService`, `SettingsService`, `StartupService`, `UpdateService` (when to check, metered connections, channel, Restart to update) |
| `src/TraysFuneral.Core/ViewModels/` | `TrayAppsViewModel` (the hub: tools, pins, search, clicks), `MemoryViewModel`, `SettingsViewModel`, `UpdatesViewModel` (Settings, Updates; disposed with its flyout), `StartupViewModel`, `ShellViewModel` (pages, header, shortcuts), `QuickToolItem` |
| `src/TraysFuneral.Core/Safety/` | `ProcessGuard` (the one gate), `ExclusionList`, StartupApproved values, command line parsing |
| `src/TraysFuneral.Core/Presentation/` | Search matching, memory amounts, Windows path rules, Arabic plural keys (`Plural`) |
| `src/TraysFuneral/Program.cs` | `Main`: crash handlers, Velopack's install and uninstall steps, one copy per session (`SingleInstance`), then WinUI |
| `src/TraysFuneral/AppServices.cs` | Composition root: one instance per app, picks the implementation for each interface |
| `src/TraysFuneral/Platform/` | Windows implementations, one API each: UI Automation (`UiaTrayIconSource`), `Shell_NotifyIconGetRect` (`WindowsTrayShell`), the registry, `RegisterHotKey`, `SetThreadExecutionState`, `Process`, ms-settings and ms-screenclip, `TrayReport`, Velopack (`VelopackUpdater`, `NoUpdater`, `UninstallCleanup`), `NetworkInformation` (`WindowsNetworkStatus`), `AppLog`, `AppData` |
| `src/TraysFuneral/Views/FlyoutPanel.xaml(.cs)` | The flyout; code-behind is wiring and window placement only |
| `src/TraysFuneral/MainWindow.xaml(.cs)` | Hidden window that owns the tray icon and receives the shortcut |
| `src/TraysFuneral/Strings/en-US`, `ar` | Every user-facing string |
| `assets/brand/` | The owner's logo and banner, kept unchanged; `src/TraysFuneral/Assets/` is generated from them |
| `tests/TraysFuneral.Core.Tests/` | Unit tests and the fakes in `Fakes/` |
| `docs/` | `VISION.md`, research, Store and release steps, listing text, donations, dependencies, icon licences, screenshots |

## How tray detection works

1. `UiaTrayIconSource` reads the taskbar's app icons (Windows 11: AutomationId `NotifyItemIcon`) with their names and
   positions. It never opens the hidden icons flyout while scanning, so it never takes focus from the hub.
2. `RegistryNotifyIconStore` reads HKCU\Control Panel\NotifyIconSettings: one record per icon ever shown.
3. `TrayIconResolver` asks `Shell_NotifyIconGetRect` for each record whose program runs, once per window of that
   program; a yes confirms the icon is live and names the exact process. Live names replace recorded ones where the
   positions match. Icons still without a program are matched by name only when exactly one program matches; the
   rest are listed as click-only.
4. Clicking (`ITrayIconInvoker`): the hub closes first, then the icon is clicked where Windows says it is (opening
   the hidden icons flyout first if needed), or by name through UI Automation. Left click can use Invoke; right click
   is a real click at the icon (SendInput).

## Rules

- **Safety.** Never list, end or disable a Windows component, a service, another user's process or this app. Every
  process goes through `ProcessGuard.CanTouch`, including the memory page's; add names to `ExclusionList` rather than
  special-casing elsewhere. Anything in the Windows folder is protected. Bulk actions (end selected, end all, disable
  selected, the Delete key, ending an app on the memory page) ask first and list what they will touch.
- **Never inside Explorer.** No code injection, no DLL loaded into another process, no reading or writing another
  process's memory, no patched system files. Only documented calls (UI Automation, Shell_NotifyIconGetRect,
  EnumWindows, SendInput, RegisterHotKey, the registry values Settings uses). This rules out features that need
  Explorer's internals; list them in the research instead of working around it.
- **Changes are reversible.** Startup: write StartupApproved values; never delete or move a Run value or a shortcut
  (the one exception is the app's own Run value "TraysFuneral" for Start with Windows). All-users entries stay read
  only. Show all icons: save every IsPromoted (or EnableAutoTray) value before writing it, write them back when
  turned off, and never re-promote an icon the user hid again.
- **Structure.** Behaviour lives in Core behind the interfaces and has tests. `Platform/` classes stay thin wrappers.
  Blocking work runs off the UI thread; Core uses `ConfigureAwait(false)` in services, never in view models.
- **Code quality.** Nullable is on and warnings are errors (`Directory.Build.props`). Public types and members have
  XML docs. Style follows `.editorconfig`.
- **English and Arabic are equal.** Every user-facing string lives in both `.resw` files, written natively, with the
  same keys and placeholders (tests check, including the quick tools' keys and the four plural forms). XAML uses
  `x:Uid`; code uses `ILocalizer`. Counted text uses `Plural.Key` (One, Two, Few, Many). Arabic punctuation in
  Arabic strings («،»). Layout direction comes from the `FlowDirection` string; use `MirroredWhenRightToLeft` on
  directional icons.
- **Network: the updater only.** The one network use is the updater (`Platform/VelopackUpdater.cs`): this
  repository's GitHub Releases, HTTPS only (`HttpsOnlyDownloader`), every package checked against the SHA in the
  feed. Automatic checks are off on metered connections and when the user turns them off; the Store build has no
  updater at all (`UPDATER` is defined, and Velopack referenced, only when `WindowsPackageType` is `None`), and its
  manifest asks for no network capability. Add no other network call.
- **Crashes and logs.** Errors go to `AppLog` (`%LOCALAPPDATA%\TraysFuneralData\logs`): `app.log` and one
  `crash-*.txt` per crash. Never log what the user typed, window titles or anything sent anywhere; logs never leave
  the PC. App data lives in `TraysFuneralData`, not `TraysFuneral`, which Setup.exe owns and empties on reinstall.
- **Dependencies.** Every package has a line in `docs/DEPENDENCIES.md`; shipped ones also go in
  `THIRD-PARTY-NOTICES.md`. New packages must have a licence compatible with MIT distribution. Never copy GPL code.
- **Icons.** Never edit `src/TraysFuneral/Assets/` by hand; change `scripts/make-icons.py` or the brand art and rerun
  it. Interface icons are Saqr Icons only, drawn with `<icons:SaqrIcon Icon="name" />` or from a quick tool's icon
  name: add the name to `scripts/sync-icons.mjs`, run `node scripts/sync-icons.mjs`, never edit `SaqrIcons.g.cs`
  (`docs/ICON-LICENSES.md`). No font glyph codes.
- **Look.** Follow the Windows flyout style in `docs/research/design.md`: the window's acrylic backdrop, the type ramp
  styles (Caption, Body, Body Strong), theme brushes for every colour, one accent button per page, status as
  secondary text and never as a coloured badge. A quick tool switch that is on shows "On" and a short accent line,
  the way Quick Settings marks state. Check a visual change with the `Screenshots` workflow (`docs/SCREENSHOTS.md`)
  and update `docs/screenshots/`.
- **Manifest identity** is a placeholder until the Partner Center values are filled in (`docs/STORE.md`).
- **Writing.** Plain English, no em or en dashes. Say what the app does and only what the code backs; numbers and
  shortcuts written out. Never: seamless, effortless, powerful, unlock, elevate, empower, cutting-edge, robust,
  "whether you're", "designed to", "in today's digital world", rhetorical questions, runs of three adjectives, emoji.
  Arabic is written for Arabic readers with the terms Windows uses («منطقة الإعلامات», «بدء التشغيل», «إنهاء المهمة»,
  «إدارة المهام», «أداة القطع»). The rules and the reasons are in `docs/research/design.md`; the Store text is
  `docs/STORE-LISTING.md`.
- **Personal project.** Karim Yossry's own app: no company name or branding in the app, the docs or the listing.

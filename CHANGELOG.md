# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Tray hub
- One flyout for the whole notification area, opened from the tray icon or Win+Alt+A (changeable in Settings; a
  shortcut another app already has is refused and the old one stays). The search box has focus: type, Enter runs the
  first match, Down moves into the results.
- Every tray app by name, hidden ones included. On Windows 11 the owning program comes from the NotifyIconSettings
  records, confirmed with `Shell_NotifyIconGetRect`, instead of the window handle UI Automation does not have; the old
  scan listed nothing on Windows 11 because of that. Icons whose program cannot be told are listed for clicking only.
- Click a row (or Enter) and the app gets its own icon's click; "Open its menu" gives its right-click menu. Done with
  UI Automation and ordinary mouse input, never inside Explorer.
- Pin apps to the top; pinned apps stay listed, with Start, when they are not running.
- Memory on each row is now all of the program's processes added up.
- Quick tools: All icons (per-app IsPromoted on Windows 11, EnableAutoTray on Windows 10, with every old value saved
  and written back when turned off), Keep awake, Volume mixer, Snipping Tool, Clipboard history, Task Manager,
  Startup apps, and a Memory page listing the ten apps using the most memory, with End task.
- Settings page: the shortcut, show all icons, and Start with Windows (startup task in the Store build, this user's
  Run value in the zip build; off by default).
- Row menus open from right-click, Shift+F10 or the Menu key on the focused row.
- The flyout is sized for the display's scale instead of in physical pixels.
- `--tray-report <file>` writes what the app sees in the notification area, for bug reports; the Screenshots workflow
  runs it on Windows Server 2025 against a test icon and draws six screens in both languages and themes.
- Research and plan: `docs/research/tray-replacement-2026-12.md`, `docs/VISION.md`.

### Open-source launch
- Search box on both pages, sort by tray order, name or memory, Restart and Open file location on the row menu, the
  date a startup entry was disabled, and Narrator support (row names, announced status, separate empty, no match and
  failed states). Ctrl+F and F5.
- CI actions pinned by commit, `permissions: {}`, `windows-2025`; a release workflow that publishes unsigned x64 and
  ARM64 zips with `SHA256SUMS` on `v*` tags, with the runtime licence and notice files inside.
- Code of conduct (Contributor Covenant 2.1), donation channels that pay out to Egypt (`docs/DONATE.md`,
  `.github/FUNDING.yml`), release, SignPath and winget steps (`docs/RELEASING.md`), contributor ideas, issue forms
  and a pull request template.

### Look and copy
- Fixed: the flyout never opened. It asked for `SystemAcrylicElementBackgroundBrush`, a UWP brush WinUI 3 does not have, and failed to load.
- The flyout follows the Windows 11 flyout style: acrylic backdrop on the window, the type ramp, theme colours, one accent button, status as secondary text instead of green and grey badges, one End task or Start button per row, and a line that says why a list is empty.
- Interface icons from Saqr Icons (`scripts/sync-icons.mjs`, `SaqrIcon`), replacing Segoe glyph codes.
- README, app strings in English and Arabic, and a new Store listing (`docs/STORE-LISTING.md`) rewritten to state what the app does and nothing else. Research behind it in `docs/research/design.md`.
- Screenshot mode with sample data (`--screenshot`) and a `Screenshots` workflow that draws the flyout in English and Arabic, light and dark.
- The licence and third-party notices are copied into every build.

### Open source and code quality
- Open source under the MIT License. Added CONTRIBUTING.md, SECURITY.md (private vulnerability reporting) and issue templates.
- Split into `src/TraysFuneral.Core` (models, view models, services, safety rules, no Windows dependency) and `src/TraysFuneral` (WinUI 3 views and the Windows implementations), with services behind interfaces and one composition root (`AppServices`).
- Tray scans, process control and startup reads and writes run off the UI thread.
- Nullable reference types and warnings as errors everywhere, `.editorconfig`, XML docs on public types.
- Unit tests for the services and view models with fakes for every interface, run in CI.
- Windows App SDK 1.8; UI Automation through `Interop.UIAutomationClient` instead of the WPF framework reference.

### Branding
- Logo and banner in `assets/brand/`. Every icon and tile (scales 100 to 400, targetsize icons, the tray and exe `.ico`) is generated from them by `scripts/make-icons.py`. The banner heads the README.

### Store readiness
- English and Arabic for every user-facing string (`Strings/en-US`, `Strings/ar`), with right-to-left layout in Arabic.
- Keyboard shortcuts: Ctrl+A, Delete and Esc.
- Confirmation before End selected, End all and Disable selected.
- Safety gate for processes: Windows components, services, other users' processes, anything in the Windows folder and this app are never listed or ended; a reused process ID is never ended.
- Startup manager uses the StartupApproved values Task Manager uses; all-users entries and Windows components are read only. Startup folder entries can now really be disabled.
- Fixed build errors: missing implicit usings, missing commands bound in XAML, the tray icon click binding, and window sizing APIs that do not exist in WinUI 3.
- Manifest: placeholder Store identity, no `internetClient`, unvirtualized registry writes for the startup keys. Removed the missing publish profile reference.
- CI builds Release for x64 and arm64, runs the tests and uploads each build.
- Third-party notices, `docs/STORE.md`, `docs/DEPENDENCIES.md`, `AGENTS.md`, `.gitignore`.
- Removed: the obsolete `KillProcess`, `StartProcess`, `RestartProcess` and `SetEnabled` methods, and the unused `EnableAll` and `DisableAll` commands.

### Added
- **Comprehensive Documentation**: Added XML documentation to all public classes and methods
  - Services: ProcessControlService, StartupService, TrayDetectionService
  - Models: TrayApp, StartupEntry
  - ViewModels: FlyoutViewModel, StartupViewModel
  - Helpers: Converters, ExclusionList

- **Better Error Handling**: Replaced bare catch blocks with specific exception handling
  - Catches specific exception types (ArgumentException, InvalidOperationException, UnauthorizedAccessException, etc.)
  - Detailed debug output for troubleshooting
  - User-friendly error messages in UI status text

- **GitHub Actions CI/CD**: Added automatic build workflow
  - Builds on Windows for XAML compilation
  - Supports multiple platforms (x86, x64, ARM64)
  - Supports Debug and Release configurations
  - Artifacts uploaded for 7-day retention

- **Try/Result Pattern**: Service methods now return success/failure status
  - `TryKillProcess()` instead of `KillProcess()` (old method marked obsolete)
  - `TryStartProcess()` instead of `StartProcess()` (old method marked obsolete)
  - `TryRestartProcess()` for process restart with result
  - `TrySetEnabled()` for startup management with error status

- **UI Loading States**: Added loading indicators
  - `IsLoading` property in ViewModels
  - Better user feedback during long operations

- **Enhanced Startup Management**: New commands in StartupViewModel
  - `EnableAll()` - Enable all startup entries
  - `DisableAll()` - Disable all startup entries
  - Better feedback on success/failure counts

- **README.md**: Comprehensive project documentation
  - Feature overview
  - Installation instructions
  - Usage guide with keyboard shortcuts
  - Project architecture explanation
  - Troubleshooting section
  - Contributing guidelines

### Changed
- **Process Control Service**:
  - Now returns boolean indicating success/failure
  - Distinguishes between "process already terminated" and actual kill failures
  - Better timeout handling
  - `TryRestartProcess()` replaces async version for compatibility

- **Startup Service**:
  - Individual try/catch blocks for each registry/folder access
  - Catches UnauthorizedAccessException separately
  - Better granular error reporting

- **Tray Detection Service**:
  - Constant for overflow animation delay
  - Better exception handling for UI Automation operations
  - Catches ArgumentException for non-existent processes
  - More detailed debug output

- **ViewModels**:
  - Operations now report success/failure counts  
  - Better status text feedback
  - Loading indicator management

- **Code Style**:
  - Converted to more concise lambda expressions in converters
  - Better code organization
  - Consistent null-coalescing patterns

### Fixed
- **Compilation Errors**: Removed duplicate/orphaned code in FlyoutViewModel
- **Blank Catch Blocks**: All empty catch handlers now properly log exceptions
- **Framework Compatibility**: Removed async Task with RelayCommand (not directly supported)
- **Resource Management**: Better handling of registry key disposal
- **Error Visibility**: Debug output now captures all significant errors

### Deprecated
- `ProcessControlService.KillProcess()` - Use `TryKillProcess()` instead
- `ProcessControlService.StartProcess()` - Use `TryStartProcess()` instead
- `StartupService.SetEnabled()` - Use `TrySetEnabled()` instead

## [1.0.0] - Initial Release

### Added
- Initial project setup with WinUI 3 and .NET 10
- Tray icon detection using Windows Automation UI
- Process control (kill, start, restart)
- Startup manager (enable/disable startup apps)
- MVVM architecture with Community Toolkit
- System tray integration
- Exclusion list for system apps

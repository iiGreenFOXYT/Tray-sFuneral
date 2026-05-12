# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
  - `TryKillProcess()` instead of `KillProcess()` (old method obsolete)
  - `TryStartProcess()` instead of `StartProcess()` (old method obsolete)
  - `TryRestartProcessAsync()` for async restart operations
  - `TrySetEnabled()` for startup management with error status

- **Async/Await Support**: Added async methods for long-running operations
  - `TryRestartProcessAsync()` for non-blocking restart operations
  - Proper Task-based asynchronous patterns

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
- **Blank Catch Blocks**: All empty catch handlers now properly log exceptions
- **AsyncSync Mismatch**: Fixed async/await patterns in ViewModels
- **Resource Management**: Better handling of registry key disposal
- **Error Visibility**: Debug output now captures all significant errors

### Deprecated
- `ProcessControlService.KillProcess()` - Use `TryKillProcess()` instead
- `ProcessControlService.StartProcess()` - Use `TryStartProcess()` instead
- `ProcessControlService.RestartProcess()` - Use `TryRestartProcessAsync()` instead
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

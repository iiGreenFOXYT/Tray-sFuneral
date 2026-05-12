# Tray's Funeral 🎩⚰️

A WinUI 3 desktop application for managing system tray icons and startup applications on Windows.

## Features

### 🎯 Tray Icon Management
- **Scan & Detect**: Automatically detect all running tray applications
- **Kill Process**: Terminate selected or all tray applications
- **Restart**: Stop and restart individual tray apps
- **Bulk Operations**: Select multiple apps and perform batch actions

### ⚙️ Startup Manager
- **View Startup Apps**: List all applications configured to run on system startup
- **Enable/Disable**: Control which apps launch at startup
- **Multi-Location**: Manage apps from both HKCU and HKLM registry, plus startup folders
- **Exclusion List**: Built-in exclusion list for critical system apps

## System Requirements

- **OS**: Windows 10 21H2 or later (Build 19041+)
- **.NET**: .NET 10.0 or later
- **Architecture**: x86, x64, or ARM64

## Installation

### From Source
```bash
git clone https://github.com/iiGreenFOXYT/Tray-sFuneral.git
cd Tray-sFuneral
dotnet build --configuration Release
dotnet publish
```

### From Releases
Download the latest `.exe` from the [Releases](https://github.com/iiGreenFOXYT/Tray-sFuneral/releases) page.

## Usage

### Launch the Application
Simply run `TraysFuneral.exe` - it will minimize to the system tray immediately.

### Access the Menu
- **Left-click** the tray icon to open the flyout panel
- **Refresh**: Click "Refresh" to scan current tray applications
- **Kill Apps**: Select apps and click "Kill Selected" or "Kill All"
- **Startup Tab**: Switch tabs to manage startup applications

### Keyboard Shortcuts
| Shortcut | Action |
|----------|--------|
| `Ctrl+A` | Select/Deselect all |
| `Del` | Kill selected process |
| `Esc` | Close flyout |

## Project Structure

```
├── Models/                 # Data models (TrayApp, StartupEntry)
├── Services/              # Business logic services
│   ├── ProcessControlService.cs      # Process management
│   ├── TrayDetectionService.cs       # Tray icon detection
│   └── StartupService.cs             # Startup registry ops
├── ViewModels/            # MVVM ViewModels
│   ├── FlyoutViewModel.cs            # Tray management
│   └── StartupViewModel.cs           # Startup manager
├── Views/                 # WinUI 3 Views
│   └── FlyoutPanel.xaml            # Main flyout UI
├── Helpers/              # Utility classes
│   ├── Converters.cs               # Value converters
│   ├── ExclusionList.cs            # Excluded app names
│   └── NativeMethods.cs            # P/Invoke definitions
└── App.xaml.cs            # Application entry point
```

## Architecture

### Design Patterns
- **MVVM**: Model-View-ViewModel pattern via MVVM Community Toolkit
- **Dependency Injection**: Services are registered and injected
- **Observer Pattern**: ObservableObject for reactive UI binding
- **Relay Commands**: Command binding via RelayCommand

### Key Components

#### ProcessControlService
Manages process lifecycle operations:
- Kill process by PID
- Start process from executable path
- Restart process (kill + start)

#### TrayDetectionService
Scans and identifies tray applications:
- Uses Windows Automation UI to enumerate notification areas
- Supports overflow tray (hidden icons)
- Associates UIAutomation elements with process IDs

#### StartupService
Manages startup registry entries:
- Reads from `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`
- Reads from `HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Run`
- Scans startup folders (`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`)
- Enables/disables entries by moving between Run and Run_TraysFuneralDisabled keys

## Building & Development

> **Important:** This project uses WinUI 3. Building locally requires a Windows environment because the XAML compiler is Windows-only.

### Build
```bash
dotnet build                          # Debug build
dotnet build --configuration Release  # Release build
```

### Windows Local Build
Use the provided PowerShell script on Windows:
```powershell
.uild-windows.ps1 -Configuration Release -Runtime win-x64
```

### Run
```bash
dotnet run
```

### Debugging
- **F5**: Start debugging (with breakpoints)
- **Attach**: Attach debugger to running process
- **Console Output**: Check debug output for logging

## GitHub Actions CI/CD

Automatic builds run on:
- Push to `master`, `main`, or `develop` branches
- Pull requests to these branches
- Builds all platforms: x86, x64, ARM64

[View Workflow Status](https://github.com/iiGreenFOXYT/Tray-sFuneral/actions)

## Troubleshooting

### No tray apps detected
- Try clicking refresh multiple times
- Some apps may not appear in the standard notification area
- Check with "Customize system tray icons" in Windows Settings

### "Access Denied" when killing processes
- Some system processes cannot be terminated
- Run as Administrator for full access
- Check Process Security settings

### Startup manager shows nothing
- Run with Administrator privileges
- Some entries may be in alternate registry keys

## Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit changes (`git commit -m 'Add amazing feature'`)
4. Push to branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.WindowsAppSDK | 1.6+ | WinUI 3 framework |
| CommunityToolkit.Mvvm | 8.4+ | MVVM utilities |
| H.NotifyIcon.WinUI | 2.4+ | System tray icon control |
| Microsoft.Windows.SDK.BuildTools | 10.0+ | Windows SDK tooling |

## License

MIT License - See LICENSE file for details

## Author

**iiGreenFOXYT** - [GitHub Profile](https://github.com/iiGreenFOXYT)

## Acknowledgments

- WinUI 3 Community for excellent documentation
- MVVM Community Toolkit for productivity tools
- H.Notifyicon for tray support

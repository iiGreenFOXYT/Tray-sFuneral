# Dependencies

One line per package. Add a line here, and to THIRD-PARTY-NOTICES.md if it ships, in the same pull request that adds a package.

| Package | Version | License | Ships | Why |
| --- | --- | --- | --- | --- |
| Microsoft.WindowsAppSDK | 1.6.250108002 | Microsoft Software License Terms | Yes | WinUI 3, windowing, MRT Core resources, MSIX tooling |
| Microsoft.Windows.SDK.BuildTools | 10.0.26100.1742 | Microsoft Windows SDK terms | No (build only) | Windows SDK build tools for WinUI and MSIX |
| H.NotifyIcon.WinUI | 2.4.1 | MIT | Yes | The tray icon and its right-click menu |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | Yes | Observable properties and relay commands in the view models |
| Microsoft.WindowsDesktop.App (framework reference) | .NET 10 | MIT | Part of .NET | `System.Windows.Automation`, used to read the tray icons |
| xunit | 2.9.3 | Apache-2.0 | No (tests) | Test framework |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 | No (tests) | Runs xunit tests under `dotnet test` |
| Microsoft.NET.Test.Sdk | 18.0.1 | MIT | No (tests) | Test host for `dotnet test` |

Transitive packages that ship (pulled in by the ones above): H.NotifyIcon and H.GeneratedIcons.System.Drawing 2.4.1 (MIT), System.Drawing.Common and Microsoft.Win32.SystemEvents 10.0.0 (MIT), Microsoft.Web.WebView2 1.0.2651.64 (Microsoft BSD-style).

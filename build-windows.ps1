# Windows build script for Tray's Funeral
# This script must be run on Windows because WinUI 3 requires Windows-only XAML tooling.

param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64'
)

Write-Host "Building Tray's Funeral for Windows: Configuration=$Configuration, Runtime=$Runtime"

dotnet restore

dotnet build --configuration $Configuration --runtime $Runtime --no-restore --verbosity minimal

Write-Host "Build complete. Output folder: $(Join-Path -Path $PWD -ChildPath "bin\$Configuration")"

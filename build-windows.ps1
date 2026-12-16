# Builds Tray's Funeral on Windows. WinUI 3 needs Windows to compile its XAML.
#
#   .\build-windows.ps1                      Release build for x64
#   .\build-windows.ps1 -Platform arm64      Release build for ARM64
#
# The output is an unpackaged build for local runs. Store packages (MSIX) are built
# with Visual Studio; see docs/STORE.md.

param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [ValidateSet('x64', 'arm64', 'x86')]
    [string]$Platform = 'x64'
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

Write-Host "Building Tray's Funeral: Configuration=$Configuration, Platform=$Platform"

dotnet build src/TraysFuneral/TraysFuneral.csproj --configuration $Configuration -p:Platform=$Platform -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Build complete. Output: $(Join-Path $PSScriptRoot "src\TraysFuneral\bin\$Platform\$Configuration")"

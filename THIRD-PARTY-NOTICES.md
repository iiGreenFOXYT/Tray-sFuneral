# Third-party notices

Tray's Funeral is licensed under the MIT License (see LICENSE). It ships with the third-party packages below, which keep their own licenses. Versions match `src/TraysFuneral/TraysFuneral.csproj`; transitive packages are the ones NuGet restores with them.

## Packages that ship with the app

| Package | Version | License | Copyright |
| --- | --- | --- | --- |
| H.NotifyIcon.WinUI, H.NotifyIcon, H.GeneratedIcons.System.Drawing | 2.4.1 | MIT | Copyright (c) 2020 havendv |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | Copyright (c) .NET Foundation and Contributors |
| Interop.UIAutomationClient | 10.19041.0 | MIT | Copyright (c) 2019 Roman |
| System.Drawing.Common, Microsoft.Win32.SystemEvents (transitive) | 10.0.0 | MIT | Copyright (c) .NET Foundation and Contributors |
| Microsoft.WindowsAppSDK and its component packages | 1.8.260921001 | Microsoft Software License Terms, Microsoft Windows App SDK | Copyright (c) Microsoft Corporation |
| Microsoft.Web.WebView2 (transitive, through the Windows App SDK) | 1.0.3179.45 | Microsoft BSD-style license | Copyright (C) Microsoft Corporation |

Build-time only, not shipped: Microsoft.Windows.SDK.BuildTools (Microsoft Windows SDK license terms), pulled in by the Windows App SDK. Test-only, not shipped: xunit and xunit.runner.visualstudio (Apache-2.0), Microsoft.NET.Test.Sdk (MIT).

The Windows App SDK license lets apps redistribute its runtime on condition that end users accept terms that protect Microsoft at least as much as that license. The Microsoft Store's standard application license terms are intended to cover this; confirm before you publish with custom terms. Full text: the `license.txt` file inside the Microsoft.WindowsAppSDK NuGet package.

## MIT License

Applies to H.NotifyIcon, CommunityToolkit.Mvvm, Interop.UIAutomationClient, System.Drawing.Common and Microsoft.Win32.SystemEvents, with the copyright lines above.

```
Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Microsoft.Web.WebView2

```
Copyright (C) Microsoft Corporation. All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are
met:

   * Redistributions of source code must retain the above copyright
notice, this list of conditions and the following disclaimer.
   * Redistributions in binary form must reproduce the above
copyright notice, this list of conditions and the following disclaimer
in the documentation and/or other materials provided with the
distribution.
   * The name of Microsoft Corporation, or the names of its contributors
may not be used to endorse or promote products derived from this
software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
"AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

# Third-party notices

Tray's Funeral is licensed under the MIT License (see LICENSE). It ships with the third-party packages below, which keep their own licenses. Versions match `src/TraysFuneral/TraysFuneral.csproj`; transitive packages are the ones NuGet restores with them.

## Packages that ship with the app

| Package | Version | License | Copyright |
| --- | --- | --- | --- |
| H.NotifyIcon.WinUI, H.NotifyIcon, H.GeneratedIcons.System.Drawing | 2.4.1 | MIT | Copyright (c) 2020 havendv |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | Copyright (c) .NET Foundation and Contributors |
| Interop.UIAutomationClient | 10.19041.0 | MIT | Copyright (c) 2019 Roman |
| Velopack (Setup and portable builds only; with its Setup.exe and Update.exe) | 1.2.161 | MIT | Copyright (c) 2021 Caelan Sayler, Copyright (c) 2024 Velopack Ltd. |
| System.Drawing.Common, Microsoft.Win32.SystemEvents (transitive) | 10.0.0 | MIT | Copyright (c) .NET Foundation and Contributors |
| System.Numerics.Tensors (transitive, through Microsoft.WindowsAppSDK.ML) | 9.0.0 | MIT | Copyright (c) .NET Foundation and Contributors |
| Microsoft.WindowsAppSDK and its component packages (AI, Base, DWrite, Foundation, InteractiveExperiences, ML, Runtime, Widgets, WinUI) | 1.8.260921001 | Microsoft Software License Terms, Microsoft Windows App SDK | Copyright (c) Microsoft Corporation |
| Microsoft.Web.WebView2 (transitive, through the Windows App SDK) | 1.0.3179.45 | Microsoft BSD-style license | Copyright (C) Microsoft Corporation |
| .NET runtime (only in the self-contained zips on GitHub Releases) | 10.0 | MIT | Copyright (c) .NET Foundation and Contributors |

Some Microsoft packages carry third-party notices of their own, which apply to the copies of those components in a
self-contained build: `ThirdPartyNotices.txt` in Microsoft.WindowsAppSDK.ML (ONNX Runtime, Intel MKL and others),
`NOTICE.txt` in Microsoft.WindowsAppSDK and several of its components, `NOTICE.txt` in Microsoft.Web.WebView2, and `THIRD-PARTY-NOTICES.TXT` in the .NET runtime and in
System.Numerics.Tensors. The zips on GitHub Releases include these files, with each package's licence, under
`notices/<package>/` (`.github/workflows/release.yml`). For other builds, find them in the package folders that
`dotnet restore` downloads.

Build-time only, not shipped: Microsoft.Windows.SDK.BuildTools and Microsoft.Windows.SDK.BuildTools.MSIX (Microsoft Windows SDK license terms), pulled in by the Windows App SDK. Test-only, not shipped: xunit and xunit.runner.visualstudio (Apache-2.0), Microsoft.NET.Test.Sdk (MIT).

The Windows App SDK license lets apps redistribute its runtime on condition that end users accept terms that protect Microsoft at least as much as that license. The Microsoft Store's standard application license terms are intended to cover this; confirm before you publish with custom terms. Full text: the `license.txt` file inside the Microsoft.WindowsAppSDK NuGet package.

## Saqr Icons

The interface icons are path data from Saqr Icons at commit `c51c2452f5b4608e3c944fbc9781f37bc9731cf0`, compiled into
the app. Details in [docs/ICON-LICENSES.md](docs/ICON-LICENSES.md).

Icons provided by Saqr Icons (https://icons.saqrcorp.tech/), based on Lucide (https://lucide.dev/). Licensed under
CC BY 4.0 and ISC.

- Saqr Tech's changes (stroke width, caps and joins): Creative Commons Attribution 4.0,
  https://creativecommons.org/licenses/by/4.0/
- Lucide: ISC License, below.
- The icons Lucide derives from Feather (`activity`, `arrow-left`, `circle-play` (Feather's `play-circle`), `circle-stop` (`stop-circle`), `clipboard`, `coffee`, `eye`, `refresh-cw`, `scissors`, `settings` and `volume-2`): MIT License, copyright (c) 2013-present Cole Bemis (text in
  the MIT License section below).

```
ISC License

Copyright (c) 2026 Lucide Icons and Contributors

Permission to use, copy, modify, and/or distribute this software for any
purpose with or without fee is hereby granted, provided that the above
copyright notice and this permission notice appear in all copies.

THE SOFTWARE IS PROVIDED "AS IS" AND THE AUTHOR DISCLAIMS ALL WARRANTIES
WITH REGARD TO THIS SOFTWARE INCLUDING ALL IMPLIED WARRANTIES OF
MERCHANTABILITY AND FITNESS. IN NO EVENT SHALL THE AUTHOR BE LIABLE FOR
ANY SPECIAL, DIRECT, INDIRECT, OR CONSEQUENTIAL DAMAGES OR ANY DAMAGES
WHATSOEVER RESULTING FROM LOSS OF USE, DATA OR PROFITS, WHETHER IN AN
ACTION OF CONTRACT, NEGLIGENCE OR OTHER TORTIOUS ACTION, ARISING OUT OF
OR IN CONNECTION WITH THE USE OR PERFORMANCE OF THIS SOFTWARE.
```

## MIT License

Applies to H.NotifyIcon, CommunityToolkit.Mvvm, Interop.UIAutomationClient, System.Drawing.Common, Microsoft.Win32.SystemEvents, System.Numerics.Tensors and the .NET runtime, with the copyright lines above, and to the Feather-derived icons listed under Saqr Icons, copyright (c) 2013-present Cole Bemis.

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

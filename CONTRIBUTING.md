# Contributing

Thanks for helping. Bug reports, fixes, translations and ideas are all welcome. Everyone taking part follows the
[code of conduct](CODE_OF_CONDUCT.md).

- A bug: open a **Bug report** issue.
- An idea: open a **Feature request** issue before you write code, so we agree on the approach first.
- A wording or Arabic problem: open a **Translation** issue, or send a pull request with the fix.
- A security problem: do not open an issue; follow [SECURITY.md](SECURITY.md).
- Looking for something to start with: [docs/CONTRIBUTING-IDEAS.md](docs/CONTRIBUTING-IDEAS.md).

## Build and test

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

**Tests run on any OS** (Windows, Linux or macOS). They cover the services, view models, safety rules and the string
files, with fakes in place of Windows:

```
dotnet test tests/TraysFuneral.Core.Tests/TraysFuneral.Core.Tests.csproj
```

**The app builds only on Windows**, because WinUI 3 compiles its XAML there. Windows 10 version 2004 or later:

```powershell
.\build-windows.ps1                    # Release, x64
.\build-windows.ps1 -Platform arm64    # Release, ARM64
```

The build is in `src\TraysFuneral\bin\<platform>\Release\` and runs without installing. In VS Code, F5 builds and runs
the x64 Debug version. Visual Studio 2022 or later with the "Windows application development" workload is only
needed for Store packages ([docs/STORE.md](docs/STORE.md)).

No Windows PC? Push to your fork and open a pull request: GitHub Actions builds both platforms, runs the tests, draws
every screen of the flyout and writes a tray report from a real Windows 11 taskbar
([docs/SCREENSHOTS.md](docs/SCREENSHOTS.md)).

Working on tray detection or clicks? `TraysFuneral.exe --tray-report report.txt` writes what UI Automation and the
registry show and what the app lists. It only reads, apart from opening the hidden icons flyout once.

Warnings fail the build (`TreatWarningsAsErrors` in `Directory.Build.props`) and nullable reference types are on. Fix
a warning rather than suppressing it.

## How the code is organised

- `src/TraysFuneral.Core`: models, view models, services, safety rules and text helpers. It reaches Windows only
  through the interfaces in `Abstractions/`, which is what makes it testable on any OS.
- `src/TraysFuneral`: the WinUI 3 app. Views, the Windows implementations in `Platform/`, and `AppServices.cs`, which
  wires them together.
- New behaviour goes in Core with a test. Code in `Platform/` stays a thin wrapper around one Windows API, and the
  view's code-behind only wires events.

[AGENTS.md](AGENTS.md) has the full map of the repository.

## Rules that keep the app safe

- Every process the app lists, ends, starts or restarts passes `ProcessGuard`. Add protected names to
  `ExclusionList` instead of special-casing them elsewhere.
- Bulk actions ask first, list what they will touch, and only touch rows the list shows.
- Startup changes write the StartupApproved values Task Manager uses. Never delete or move a Run value or a shortcut.
  All-users entries stay read only.
- The app makes no network calls and its manifest asks for no network capability.
- Nothing runs inside Explorer: no injected code, no reading another process's memory, no patched system files. Use
  documented calls only (UI Automation, Shell_NotifyIconGetRect, SendInput, the registry values Settings uses).
- "Show all icons" and every other setting it writes must be undone exactly when turned off.

## Add or change a string

Every word the app shows is in two files with the same keys:

- `src/TraysFuneral/Strings/en-US/Resources.resw`
- `src/TraysFuneral/Strings/ar/Resources.resw`

1. Add a `<data>` entry with the same `name` to both files.
   - For XAML, give the element `x:Uid="SomeName"` and name the entries after the property: `SomeName.Text`,
     `SomeName.Content`, `SomeName.PlaceholderText`, or
     `SomeName.[using:Microsoft.UI.Xaml.Automation]AutomationProperties.Name` for what Narrator reads.
   - For code, call `ILocalizer.Get("Key")` or `ILocalizer.Format("Key", value)` with `{0}`, `{1}` placeholders.
2. Write each language for its own readers. Arabic is not a word-for-word copy of the English: use the terms Windows
   uses in Arabic («منطقة الإعلامات», «بدء التشغيل», «إنهاء المهمة») and natural word order.
3. Run the tests. They fail when a key is missing from one file, a value is empty, the placeholders differ, a key the
   code or the XAML uses does not exist, or the text has an em or en dash.

To add a third language, copy `Strings/en-US` to `Strings/<language tag>`, translate every value, set `FlowDirection`
for the language and add the tag to `Languages` in `tests/TraysFuneral.Core.Tests/ResourceParityTests.cs`. Open a
Translation issue first so we can find a second reader for it.

## Writing

Plain words that say what the app does and nothing it does not do. No em or en dashes. Not: seamless, effortless,
powerful, unlock, elevate, empower, cutting-edge, robust, "whether you're", "designed to". The reasons and examples
are in [docs/research/design.md](docs/research/design.md).

## Icons and look

- Interface icons are Saqr Icons only: add the name to `scripts/sync-icons.mjs`, run `node scripts/sync-icons.mjs`,
  and use `<icons:SaqrIcon Icon="name" />` ([docs/ICON-LICENSES.md](docs/ICON-LICENSES.md)).
- The app icon and tiles come from `assets/brand/` through `python scripts/make-icons.py` (needs Pillow).
- Follow the Windows flyout style in [docs/research/design.md](docs/research/design.md): theme brushes, the type
  ramp, one accent button per page.

## Propose a feature

Open a **Feature request** issue that says:

1. The problem, in your words: what you were doing and what got in the way.
2. What you would like the app to do.
3. How it stays safe: what it must never touch, and whether it needs a confirmation.

Features that need the network, a background service, or changes to other users' settings will most likely be
declined, because they break the rules above.

## Pull request checklist

- [ ] One change per pull request, with a short description of why.
- [ ] Tests added or updated in `tests/TraysFuneral.Core.Tests`; `dotnet test` passes.
- [ ] Every new string is in both `en-US` and `ar`.
- [ ] No new warnings; public types and members have XML docs.
- [ ] New packages are in `docs/DEPENDENCIES.md`, and in `THIRD-PARTY-NOTICES.md` if they ship.
- [ ] Visual changes checked with the Screenshots workflow; `docs/screenshots/` updated if the look changed.
- [ ] User-visible changes noted in `CHANGELOG.md` under Unreleased.

By contributing you agree that your contribution is licensed under the [MIT License](LICENSE).

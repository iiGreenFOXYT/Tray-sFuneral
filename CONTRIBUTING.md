# Contributing

Thanks for helping. Bug reports, fixes and translations are all welcome.

## Before you start

- For a bug or an idea, open an issue first so we can agree on the approach.
- Security problems go through private reporting instead; see [SECURITY.md](SECURITY.md).

## Building and testing

You need the .NET 10 SDK. The app itself builds only on Windows; the tests run anywhere.

```powershell
dotnet test tests/TraysFuneral.Core.Tests/TraysFuneral.Core.Tests.csproj
.\build-windows.ps1
```

Warnings fail the build (`TreatWarningsAsErrors` in `Directory.Build.props`), so fix them rather than suppressing them.

## How the code is organised

- `src/TraysFuneral.Core` holds the models, view models, services and safety rules. It reaches Windows only through the interfaces in `Abstractions/`, which is what makes it testable.
- `src/TraysFuneral` is the WinUI 3 app: views, the Windows implementations in `Platform/`, and `AppServices.cs`, which wires them together.
- New behaviour goes in Core with a test. Code in `Platform/` should stay a thin wrapper around a Windows API.

## Rules that keep the app safe

- Every process the app lists, ends or starts passes `ProcessGuard`. Add protected names to `ExclusionList` instead of special-casing them elsewhere.
- Bulk actions ask first and list what they will touch.
- Startup changes write the StartupApproved values Task Manager uses; never delete or move a Run value or a shortcut.
- The app makes no network calls.

## Strings and languages

Every user-facing string lives in both `src/TraysFuneral/Strings/en-US/Resources.resw` and `src/TraysFuneral/Strings/ar/Resources.resw`, with the same keys and placeholders. A test checks this. Write each language natively rather than translating word for word.

## Icons

The icons in `src/TraysFuneral/Assets/` are generated from `assets/brand/`. Change the brand art, then run `python scripts/make-icons.py` (needs `pip install pillow`).

## Pull requests

- Keep each pull request to one change, with a short description of why.
- Add or update tests in `tests/TraysFuneral.Core.Tests`.
- Add new packages to `docs/DEPENDENCIES.md`, and to `THIRD-PARTY-NOTICES.md` if they ship.
- Note user-visible changes in `CHANGELOG.md`.

By contributing you agree that your contribution is licensed under the [MIT License](LICENSE).

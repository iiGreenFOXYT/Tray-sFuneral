## Why

<!-- The problem this solves, in a sentence or two. Link the issue: Fixes #123 -->

## What changed

<!-- The main change. Screenshots for anything visible: the Screenshots workflow attaches them to the run. -->

## Checklist

- [ ] One change in this pull request
- [ ] Tests added or updated; `dotnet test tests/TraysFuneral.Core.Tests/TraysFuneral.Core.Tests.csproj` passes
- [ ] Every new string is in both `Strings/en-US` and `Strings/ar`, written for each language's readers
- [ ] Processes still go through `ProcessGuard`; bulk actions still ask first; startup changes are still reversible
- [ ] No network calls added
- [ ] New packages listed in `docs/DEPENDENCIES.md` (and `THIRD-PARTY-NOTICES.md` if they ship)
- [ ] `CHANGELOG.md` updated under Unreleased for anything users will notice

# Ideas for contributors

Small, well-bounded tasks. The owner can turn each one into an issue (label it `good first issue` where marked) and
link back here. Each says where to start and how to know it is done. Every one keeps the rules in
[CONTRIBUTING.md](../CONTRIBUTING.md): Core with tests, strings in English and Arabic, no network, nothing unsafe.

## Good first issues

### 1. Copy path on the row menu
Add **Copy path** to the tray row menu and the startup row menu, putting the program path (or the startup command)
on the clipboard.
- Start: `OnTrayListContextRequested` and `ShowLocationMenu` in `src/TraysFuneral/Views/FlyoutPanel.xaml.cs`; the
  `TrayRowMenu` and `FileLocationMenu` resources in `FlyoutPanel.xaml`.
- Add an `IClipboard` interface in `Core/Abstractions`, a command in each view model, a fake and a test.
- Done when: both menus have the item, both strings exist in `en-US` and `ar`, and the tests pass.

### 2. Show the publisher of a startup entry
Task Manager shows a publisher column. Read the company name from the program's version information and show it on
the entry's second line.
- Start: `IProcessHost.GetFileDescription` reads version information already; add a company name read beside it,
  and use it in `StartupService`.
- Done when: entries show "Valve Corporation" or similar where the file has it, and nothing changes where it does not.

### 3. Remember the sort order
The tray page's sort box resets to tray order every time the flyout opens. Keep the user's choice.
- Start: `TrayAppsViewModel.Order`, and `AppSettings` with `SettingsService`, which already save pins and the
  shortcut.
- Done when: the order survives closing the flyout and restarting the app, with tests for the view model.

### 4. Count what the search hides
When the search box hides rows, the status line still says the total. Say "Showing 2 of 6".
- Start: `ApplyView` in both view models; new keys in both `.resw` files.
- Done when: the count updates as you type and clears with Esc.

### 5. Tooltips with the full path on the startup page
The startup row's tooltip is the raw command line. Show the resolved file path on a second line when it differs.
- Start: `StartupEntry.FilePath`, the startup `DataTemplate` in `FlyoutPanel.xaml`.

## Medium

### 6. Each app's own icon on its row
The hub shows names only. Windows keeps a PNG of each icon in the `IconSnapshot` value of its NotifyIconSettings
record; show it at 16 by 16 before the name, and fall back to the program's own icon.
- Start: read `IconSnapshot` in `RegistryNotifyIconStore` (Platform), carry the bytes on `NotifyIconRecord` and
  `TrayApp`, and draw them with a `BitmapImage` in the row template.
- Done when: rows show icons in both themes, and nothing changes for an app without a snapshot.

### 7. Volume sliders in the hub
The Volume tile opens Windows' mixer. A slider per app with audio, inside the flyout, would save that trip.
- Start: an `IAudioSessions` interface in Core; the Windows side uses Core Audio (`IAudioSessionManager2`), as
  EarTrumpet does (MIT, so its approach may be read). Group sessions by program path like the memory page.
- Watch out: keep it to the apps the hub already lists, and never change the system volume itself.

### 8. Copy the Windows App SDK notices into every build, not only release zips
`release.yml` copies the licence and notice files of the .NET runtime and the Windows App SDK packages into each zip.
Do the same in the project file so local and Store builds carry them too.
- Start: an MSBuild target in `src/TraysFuneral/TraysFuneral.csproj` that reads the resolved package folders.

### 9. A third language
French, Turkish, Urdu or another. Copy `Strings/en-US`, write every value for that language's readers, and add the
tag to the parity test. Open a Translation issue first so a second reader can check it.

## Larger

### 10. Narrator walkthrough
Go through every page with Narrator and only the keyboard, in English and Arabic, and fix what is missing: reading
order, names, the quick tools' states, the row menus (Shift+F10 or the Menu key on a row). Write what you tested in
the pull request.

### 11. UI Automation tests on Windows
A test project that starts the app in screenshot mode and drives it with UI Automation on the `windows-2025` runner:
type in the search box, press Enter, open a row menu, press Esc. The Screenshots workflow already starts a test tray
icon for `--tray-report`; a test could click it through the hub and check that the icon's window got the click.

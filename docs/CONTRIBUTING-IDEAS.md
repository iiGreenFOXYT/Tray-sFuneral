# Ideas for contributors

Small, well-bounded tasks. The owner can turn each one into an issue (label it `good first issue` where marked) and
link back here. Each says where to start and how to know it is done. Every one keeps the rules in
[CONTRIBUTING.md](../CONTRIBUTING.md): Core with tests, strings in English and Arabic, no network, nothing unsafe.

## Good first issues

### 1. Copy path on the row menu
Add **Copy path** to the tray row menu and the startup row menu, putting the program path (or the startup command)
on the clipboard.
- Start: `OnTrayRowMenuOpening` and `OnStartupRowMenuOpening` in `src/TraysFuneral/Views/FlyoutPanel.xaml.cs`; the
  menus in `FlyoutPanel.xaml`.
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
- Start: `TrayAppsViewModel.Order`. Add a small settings interface in Core; the Windows side can use
  `ApplicationData` for the Store build and a file in `%LOCALAPPDATA%` for the unpackaged one.
- Done when: the order survives closing the flyout and restarting the app, with tests for the view model.

### 4. Count what the search hides
When the search box hides rows, the status line still says the total. Say "Showing 2 of 6".
- Start: `ApplyView` in both view models; new keys in both `.resw` files.
- Done when: the count updates as you type and clears with Esc.

### 5. Tooltips with the full path on the startup page
The startup row's tooltip is the raw command line. Show the resolved file path on a second line when it differs.
- Start: `StartupEntry.FilePath`, the startup `DataTemplate` in `FlyoutPanel.xaml`.

## Medium

### 6. Launch Tray's Funeral at sign-in
A setting to start the app with Windows. The Store build needs a `StartupTask` in `Package.appxmanifest` and the
`StartupTask` API; the unpackaged build needs a Run value for this user. Both must be off by default and easy to turn
off again.
- Start: a new `ISelfStartup` interface in Core with a fake; a small settings page or a toggle in the tray icon menu.

### 7. Group helper processes under their app
Discord, Spotify and Teams run several processes; the app ends only the one that owns the icon, and memory counts only
that one. Show the total for the process tree, and say so in the row.
- Start: `IProcessHost`; Windows has no parent ID in `Process`, so this needs `NtQueryInformationProcess` or a
  toolhelp snapshot in `Platform/NativeMethods.cs`.
- Watch out: ending a tree must still pass `ProcessGuard` for every process in it.

### 8. Copy the Windows App SDK notices into every build, not only release zips
`release.yml` copies the licence and notice files of the .NET runtime and the Windows App SDK packages into each zip.
Do the same in the project file so local and Store builds carry them too.
- Start: an MSBuild target in `src/TraysFuneral/TraysFuneral.csproj` that reads the resolved package folders.

### 9. A third language
French, Turkish, Urdu or another. Copy `Strings/en-US`, write every value for that language's readers, and add the
tag to the parity test. Open a Translation issue first so a second reader can check it.

## Larger

### 10. Narrator walkthrough
Go through both pages with Narrator and only the keyboard, in English and Arabic, and fix what is missing: reading
order, names, the row menu from the keyboard (today it opens with Shift+F10 on a row's check box or button, not on the
row itself). Write what you tested in the pull request.

### 11. UI Automation tests on Windows
A test project that starts the app in screenshot mode and drives it with UI Automation on the `windows-2025` runner:
type in the search box, open a row menu, press Esc.

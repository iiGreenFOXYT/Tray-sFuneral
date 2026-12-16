# Screenshots

The app has a screenshot mode for the Store listing and for pull requests. It opens the flyout with sample apps and
sample startup entries, saves both pages as PNG files and exits. It does not read or change the real tray, processes
or startup list.

```powershell
TraysFuneral.exe --screenshot <language> <Light|Dark> <folder>
```

`<language>` is a folder name under `src/TraysFuneral/Strings` (`en-US` or `ar`). The files are named
`tray-<language>-<theme>.png` and `startup-<language>-<theme>.png`. If something fails, the error is written to
`error-<language>-<theme>.txt` in the same folder.

The `Screenshots` workflow (`.github/workflows/screenshots.yml`) runs all four combinations on every pull request that
changes `src/` and uploads the eight files as the `screenshots` artifact.

The sample data lives in `src/TraysFuneral/Screenshots/SampleServices.cs`.

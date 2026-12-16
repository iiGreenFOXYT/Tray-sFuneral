# Screenshots

The app has a screenshot mode for the Store listing and for pull requests. It opens the flyout with sample apps,
processes and startup entries, saves each screen as a PNG file and exits. It does not read or change the real tray,
processes, startup list, settings or registry.

```powershell
TraysFuneral.exe --screenshot <language> <Light|Dark> <folder>
```

`<language>` is a folder name under `src/TraysFuneral/Strings` (`en-US` or `ar`). Seven files per run, named
`<screen>-<language>-<theme>.png`:

| Screen | What it shows |
| --- | --- |
| `hub` | The hub: search, the eight quick tools, the apps (Steam pinned, Spotify stopped) |
| `search` | The hub with "st" typed: matching tools and apps |
| `tools` | The hub with All icons and Keep awake switched on |
| `memory` | The memory page |
| `startup` | The startup page |
| `settings` | The settings page |
| `updates` | The settings page scrolled to Updates: an installed 0.1.0 with 0.1.1 downloaded, its notes and Restart to update |

If something fails, the error is written to `error-<language>-<theme>.txt` in the same folder.

The `Screenshots` workflow (`.github/workflows/screenshots.yml`) runs all four combinations on every pull request that
changes `src/`, and by hand (`gh workflow run screenshots.yml --ref <branch>`), and uploads the 28 files as the
`screenshots` artifact. The PNG files have a transparent background, because the window's acrylic is drawn by
Windows and not captured; `docs/screenshots/` keeps copies laid on the theme's flyout colour (243 for light, 32 for
dark), for example with Pillow:

```python
out = Image.new("RGBA", im.size, (32, 32, 32, 255)); out.alpha_composite(im); out.convert("RGB").save(path)
```

The same workflow then runs the real app with a test tray icon and `--tray-report`, and adds `tray-report.txt` to the
artifact: what UI Automation and the registry show on that Windows build, and what the app lists.

The sample data lives in `src/TraysFuneral/Screenshots/SampleServices.cs`.

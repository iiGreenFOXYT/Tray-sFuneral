# Icon licences

## Interface icons

The icons inside the app (the header, the rows, the pin and the eight quick tools) come from **Saqr Icons**
(https://icons.saqrcorp.tech/, source https://github.com/SaqrCorp/icons.saqrtech.github.io).
`scripts/sync-icons.mjs` copies their path data into `src/TraysFuneral/Icons/SaqrIcons.g.cs`, and the `SaqrIcon`
control (`src/TraysFuneral/Icons/SaqrIcon.cs`) draws them with the set's stroke: 1.75 on a 24 by 24 grid, square
caps, mitred joins, in the text colour.

| Name | Where |
| --- | --- |
| `arrow-left` | Back, on every page but the hub. Mirrored in Arabic |
| `settings` | Opens the settings page |
| `refresh-cw` | Refresh |
| `circle-stop` | End task, on a running app's row and on the memory page |
| `circle-play` | Start, on an ended or pinned app's row |
| `pin` | Marks a pinned app |
| `eye` | Quick tool: All icons |
| `coffee` | Quick tool: Keep awake |
| `volume-2` | Quick tool: Volume |
| `scissors` | Quick tool: Screenshot (Snipping Tool) |
| `clipboard` | Quick tool: Clipboard |
| `activity` | Quick tool: Task Manager |
| `gauge` | Quick tool: Startup |
| `memory-stick` | Quick tool: Memory |

The quick tools' icon names live in `ToolIcons` in `src/TraysFuneral.Core/ViewModels/TrayAppsViewModel.cs`; the XAML
binds to them, and `SaqrIconsTests` reads both places.

### Source and version

- The script reads Saqr Icons at one pinned commit, `c51c2452f5b4608e3c944fbc9781f37bc9731cf0` (the `COMMIT`
  constant). The same commit is named in the header of the generated file.
- Before writing anything, it checks every name against the catalogue (`metadata/icons.json`, outline style). An
  unknown name, a missing file, an element other than `path`, or an SVG with script stops the run. No placeholder
  is ever written.
- `tests/TraysFuneral.Core.Tests/SaqrIconsTests.cs` fails when the XAML names an icon that is not generated, when a
  generated icon is no longer used, or when the attribution is missing from the generated file.

### Adding an icon

1. Find it on https://icons.saqrcorp.tech/ and copy its name.
2. Add the name to `ICONS` in `scripts/sync-icons.mjs`, keeping the list sorted.
3. Run `node scripts/sync-icons.mjs` (Node 18 or later, network access to GitHub, no packages).
4. Use it as `<icons:SaqrIcon Icon="name" />` and add a row to the table above.
5. Commit the script, the regenerated `SaqrIcons.g.cs` and the XAML together. Never edit the generated file by hand.

### Attribution

As Saqr Icons asks for it:

> Icons provided by Saqr Icons (https://icons.saqrcorp.tech/), based on Lucide (https://lucide.dev/).
> Licensed under CC BY 4.0 and ISC.

- Saqr Tech's changes to the artwork (1.75 stroke, square caps, mitred joins): CC BY 4.0,
  https://creativecommons.org/licenses/by/4.0/.
- The Lucide artwork underneath: ISC, copyright (c) 2026 Lucide Icons and Contributors.
- `activity`, `arrow-left`, `circle-play` (Feather's `play-circle`), `circle-stop` (`stop-circle`), `clipboard`, `coffee`, `eye`, `refresh-cw`, `scissors`, `settings` and `volume-2` are Lucide icons derived from Feather: MIT, copyright (c) 2013-present Cole Bemis.

The full ISC and MIT texts are in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md), which ships with the app, and
in `LICENSE-LUCIDE` in the Saqr Icons repository.

## App icon and brand art

The app icon, tiles and banner (`assets/brand/`, `src/TraysFuneral/Assets/`) are the project's own art and are not
covered by these licences. They currently include the Windows logo; see the note in [STORE.md](STORE.md).

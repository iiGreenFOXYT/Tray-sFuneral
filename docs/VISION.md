# What Tray's Funeral is for

Tray's Funeral is the notification area, done properly, without touching Explorer: one flyout, opened from its icon
or a shortcut, that lists every tray app by name and gets you to the thing you came for in one step.

The rule for every feature: it must cut steps from a task people actually do. No feature exists to fill a screen, no
text in the app sells anything, and the common actions are one click or one key away.

## The tasks, and what the hub does for each

| Task | In Windows 11 today | In Tray's Funeral |
| --- | --- | --- |
| Find a tray app | Open the hidden icons flyout, hover icons until the tooltip names the right one | Every tray app, hidden or not, in one list with its name. Type to filter |
| Open it or its menu | Find it, then click or right-click it | Click the row (or Enter): the app gets the click its icon would. Its menu is on the row menu |
| Stop an app that hangs or eats memory | Task Manager, find the process, End task | End task or Restart on the row; memory on every row; a memory page that adds up each app's processes |
| See every icon on the taskbar | Settings, Personalization, Taskbar, one switch per app, again for each new app | One switch, "All icons". Turning it off puts back exactly what Windows had |
| Keep the PC awake for a while | Change the power plan and remember to change it back, or install PowerToys | One switch, "Keep awake". Ends when you turn it off or exit |
| Adjust one app's volume, take a screenshot, paste from history, open Task Manager | Different places and shortcuts | Tiles that open the Windows tool for each |
| Choose what starts with Windows | Task Manager, Startup apps | The startup page, writing the same setting |

## The flyout

- Opens from the tray icon or **Windows+Alt+A** (changeable in Settings; a shortcut another app owns is refused with a
  message). The search box has focus: type, Enter runs the first match, Down moves into the tools and the list.
- Top: search. Then the quick tools, eight tiles: All icons, Keep awake, Volume, Screenshot, Clipboard, Task Manager,
  Startup, Memory. Then the apps: pinned first, then the notification area's order (or by name, or by memory).
- Each row: name, state, memory, one button (End task or Start). Row menu: Open its menu, Pin or Unpin, Restart, End
  task or Start, Open file location.
- Pages behind the hub: Startup apps, Memory use, Settings. Esc goes back, then closes.
- Everything works from the keyboard and with Narrator; English and Arabic are equal.

## Phases

1. **Now (this release):** the hub as above, tray detection that names the owning program on Windows 11 without
   reading Explorer's memory, clicks on an app's own icon, pins, the two switches, the four Windows tools, the memory
   page, settings with the shortcut and starting with Windows.
2. **Next:** per-app volume sliders in the hub (Windows Core Audio sessions, as EarTrumpet does, MIT), so the most
   common volume task does not leave the flyout; the app's own icon picture on each row (from `IconSnapshot` or the
   program); a tooltip preview of the app's live status line.
3. **Later, only if people ask:** clipboard history of its own (Windows+V already exists), a colour picker (PowerToys
   has one), multi-monitor placement of the flyout.

## What it will not do

It never injects code into Explorer, patches system files or replaces the taskbar. That rules out hiding the stock
tray, replacing the chevron's flyout, reordering icons and showing the tray on every monitor; see
`docs/research/tray-replacement-2026-12.md`, section 3. It never ends Windows components, services or other users'
apps, and never changes a startup entry in a way Task Manager cannot undo. Its only network use is the update check
against this project's GitHub releases, in Setup and portable copies, which can be turned off; the Store build has none.

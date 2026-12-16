# Research: replacing the Windows notification area

Date: 2026-12-16. Every source below was read or searched on that date. Reddit blocked the fetcher, so Reddit
threads are cited from search results (title, link and the quoted line); their post dates could not be read and are
marked "date not shown". Pages change: check a source again before relying on a row.

Questions: what people dislike about the Windows 11 notification area, what existing tools do about it and how people
judge them, and what a separate app can do about it safely, without patching Explorer.

## 1. What people dislike about the Windows 11 notification area

| Complaint | Source | Date | What it says |
| --- | --- | --- | --- |
| "Always show all icons" is gone | r/Windows11, "Am I the only one missing 'always show all icons in the notification area'?", https://www.reddit.com/r/Windows11/comments/slc6fq/ | date not shown (26 votes, 13 comments) | "I use this especially for my parents and in-laws so they see how much crap they have installed" |
| Same | Eleven Forum, "The Always Show All icons on the Notification Area has been Removed on Windows 11?", https://www.elevenforum.com/t/the-always-show-all-icons-on-the-notification-area-has-been-removed-on-windows-11.51166/ | read 2026-12-16 | Confirms the master toggle was removed with the rebuilt taskbar; the fix offered is a PowerShell one-liner over `IsPromoted` |
| Same, people write scripts | r/Windows11, "'Always show all icons and notifications on the taskbar' fix", https://www.reddit.com/r/Windows11/comments/1g94z1u/ | date not shown | "this functionality hasn't been added (or rather, brought back) yet, so I wrote a little script" |
| The overflow itself | r/Windows11, "Please allow me to show all tray icons always in the task bar", https://www.reddit.com/r/Windows11/comments/1k2r29w/ | date not shown | "The taskbar overflow menu is trash garbage nobody wants"; a commenter wrote https://github.com/Aemony/NotifyIconPromote |
| Icons hide again on their own | Microsoft Tech Community, "windows 11 occasionally resets some tray icons to be hidden", https://techcommunity.microsoft.com/discussions/windowsinsiderprogram/windows-11-occasionally-resets-some-tray-icons-to-be-hidden/3887241 | 2023 thread | "windows forgets this occasionally and resets the icon to be hidden again every other week" |
| Same | Microsoft Tech Community, "Why Does Windows 11 Keep Hiding My System Tray Icons?", https://techcommunity.microsoft.com/discussions/windows11/why-does-windows-11-keep-hiding-my-system-tray-icons-taskbar-icons-missing/4472629 | 2025 thread | "Sometimes they show up under the taskbar overflow menu, sometimes they completely disappear" |
| No reordering, no right-click on the chevron | r/Windows11, "taskbar system tray icons - no RMB on 'show hidden icons', can't re-arrange and drag icons into view", https://www.reddit.com/r/Windows11/comments/tmwv71/ | date not shown | "No, you can't re-arrange the icons anymore. I had the same complaint. Even posted on the feedback hub." |
| Same, with a Feedback Hub item | r/Windows11, "Microsoft Removed Ability to Reorder System Tray Icons: please upvote official issue", https://www.reddit.com/r/Windows11/comments/to5vcl/ | date not shown (370 votes) | Points to the Feedback Hub item "Dragging icons in the system tray and the show hidden icons flyout" |
| Reordering came and went | Windows Latest, https://www.windowslatest.com/2022/03/28/windows-11-microsoft-may-be-planning-to-remove-another-essential-taskbar-feature/ and https://www.windowslatest.com/2022/09/06/microsoft-is-again-trying-to-modernize-the-taskbar-tray-area-of-windows-11/ | 2022-03-28, 2022-09-06 | Microsoft said drag and drop would come back in 22H2; a later tray redesign disabled reordering again |
| Developers lost the old route | Stack Overflow, "How to rearrange the list order of system tray icons on Win11?", https://stackoverflow.com/questions/78494726/ | 2024 question | "After Win11 22H2, it is no longer possible to use TB_BUTTONCOUNT to obtain any information about the system tray" |
| Quick Settings cannot be edited | Microsoft Q&A, "I cannot customize quick menu windows 11", https://learn.microsoft.com/en-us/answers/questions/3902624/ | read 2026-12-16 | "In Windows 11 24H2, the Quick Settings edit option has been removed" |
| Same | r/Windows11, "can you just NOT edit the quick settings panel now??", https://www.reddit.com/r/Windows11/comments/1snrv7n/ | date not shown (80 votes) | "24H2 and later, right clicking on any of the quick tiles only gives 'Go to Settings'. There is no customization." |
| Hidden icons are only glyphs | trailist README, https://github.com/nopnop9090/trailist | read 2026-12-16 | "a fixed grid of unlabelled 16x16 glyphs. With a few dozen icons that means hovering, waiting for tooltips, and guessing" |
| Screen readers | NVDA issue 14539, https://github.com/nvaccess/nvda/issues/14539 | 2023-01-14 | The redesigned overflow window (`TopLevelWindowForOverflowXamlIsland`) could not be explored with the mouse by NVDA |
| Too many tray icons | r/PowerToys, "Command Palette. Thanks, I hate it.", https://www.reddit.com/r/PowerToys/comments/1jrpujl/ | date not shown | "you have to completely disable Palette to get rid of that tray icon"; and on r/Windows11: "the tray overflow with the 900 other apps in there" |

What this says: the jobs people try to do are (1) see every tray app at once, by name, (2) get to one app's window or
menu without hunting through the overflow, (3) keep their choice of what shows, (4) reach a handful of controls
quickly. Reordering is wanted, but Windows keeps the order to itself (section 3).

## 2. Existing tools

Licences decide what may be learned from and what may be copied: MIT and Apache code may be read and, with notice,
reused; GPL code must not be copied into an MIT app; proprietary and freeware tools are studied for behaviour only.
Tray's Funeral copies code from none of them.

| Tool | What it does for the tray | Praise and complaints | Licence | Source |
| --- | --- | --- | --- | --- |
| Windhawk, mod "Always show all taskbar tray icons" | Shows all icons, shows new icons by default, or hides all (Windows 11) | Recommended widely (Neowin, r/Windows11). Issue 931 (2024-09-06): disabling the mod does not put icons back, because it leaves `IsPromoted` set | Windhawk mods are open source; Windhawk injects code into Explorer | https://windhawk.net/mods/taskbar-notification-icons-show-all, https://github.com/ramensoftware/windhawk-mods/issues/931 |
| Windhawk, "Taskbar tray system icon tweaks", "tray icons on all monitors" | Hides system icons, the bell, Show desktop; tray on every monitor | "one of the most common feature requests" (tray on all monitors) | as above | https://www.reddit.com/r/Windows11/comments/1ucu8wo/ |
| ExplorerPatcher | Restores the Windows 10 taskbar, with its tray and its "show all icons" | Popular; patches Explorer, breaks with Windows updates | GPL-2.0 | https://github.com/valinet/ExplorerPatcher |
| RetroBar | Replaces the taskbar with a Windows 95 to XP one, with its own tray | "The tray icons seem a bit glitchy"; issue 1378: Windows 11 removed the separate network and volume icons, "nothing you can do" | GPL-3.0 (per its site and GitHub) | https://github.com/dremin/RetroBar, https://winclassic.net/thread/869/retrobar |
| StartAllBack | Paid taskbar and Start replacement; per-icon hide in its settings | "Hiding unused icons (OneDrive, Teams, Xbox) from the tray here is one click per icon" | Proprietary, US$4.99 per PC | https://www.startallback.app/ |
| trailist | Replaces the hidden icons grid with a named, filterable list; clicks forwarded to the app | Built for "one very full tray"; its main path loads a DLL into Explorer, the fallback reads the flyout with UI Automation and replays clicks with SendInput | No licence file found | https://github.com/nopnop9090/trailist |
| NotifyIconPromote | Sets `IsPromoted` for every icon | Written by a Reddit user for the missing toggle | see repository | https://github.com/Aemony/NotifyIconPromote |
| Traymond | Minimises any window to its own tray icon (Win+Shift+Z) | Kept simple; restores windows on exit | MIT | https://github.com/fcFn/traymond |
| TrayIconBuddy | Not found: no project by that name could be located on 2026-12-16 | | | |
| PowerToys Command Palette | Launcher, Win+Alt+Space by default, keyboard first | Its own tray icon annoyed people (above) | MIT | https://learn.microsoft.com/en-us/windows/powertoys/command-palette/overview |
| PowerToys Awake | Keeps the PC awake with SetThreadExecutionState, without changing the power plan | Used for presentations and long jobs | MIT | https://learn.microsoft.com/en-us/windows/powertoys/awake |
| PowerToys Color Picker, Text Extractor | Win+Shift+C, Win+Shift+T | Text Extractor overlaps Snipping Tool's text actions | MIT | https://learn.microsoft.com/en-us/windows/powertoys/text-extractor |
| EarTrumpet | Per-app volume flyout from the tray | Praised as a better mixer; one user: "it randomly used 1GB of ram and couldn't be closed" | MIT | https://github.com/File-New-Project/EarTrumpet, https://amp.reddit.com/r/Windows10/comments/ghvwbt/ |
| ModernFlyouts | Replaces the volume and media flyouts | Archived 2025-11-15; forks continue | MIT | https://github.com/ModernFlyouts-Community/ModernFlyouts |
| TrafficMonitor | Network, CPU and memory on the taskbar | Popular in China; taskbar mode | "Anti 996" licence draft, not OSI | https://github.com/zhongyang219/TrafficMonitor |
| Rainmeter | Desktop widgets | Mature, skinnable | GPL-2.0 | https://github.com/rainmeter/rainmeter |
| Ditto | Clipboard history from a tray icon | Long lived, signed through SignPath | GPL-3.0 | https://github.com/sabrogden/Ditto |
| NirSoft, Sysinternals | Small diagnostic tools (Autoruns, Process Explorer, WhatInStartup) | Trusted for startup and process work | Freeware; Sysinternals offers no redistribution licence | https://learn.microsoft.com/en-us/sysinternals/license-faq, https://www.nirsoft.net/ |

What this says: every tool that fixes the tray itself either injects into Explorer (Windhawk, ExplorerPatcher,
trailist's main path) or replaces the taskbar (RetroBar, StartAllBack). The only non-injecting pieces are the registry
switch (`IsPromoted`) and reading and clicking through UI Automation. People praise tools that do one job with
little cost and complain about leftovers (Windhawk 931), extra tray icons (PowerToys), memory use (EarTrumpet) and
breakage after Windows updates (ExplorerPatcher).

## 3. What a separate app can and cannot do

| Question | Finding | Source |
| --- | --- | --- |
| Read the Windows 11 tray | The tray is XAML. App icons are UI Automation buttons with AutomationId `NotifyItemIcon` and class `SystemTray.NormalButton`, named by their tooltip, with the Invoke pattern; the taskbar's own buttons (hidden icons, network, volume, clock) use `SystemTrayIcon`. Invoke on an app icon is a left click | Bloom issue 277 (2026-10-17), https://github.com/SehajveerSingh2005/bloom/issues/277; PerformanceMonitor issue 9992 (2026-11-28), https://github.com/erikdarlingdata/PerformanceMonitor/issues/9992 |
| Hidden icons | They live in the window `TopLevelWindowForOverflowXamlIsland` and are only in the tree while it is open; it opens by invoking the chevron | NVDA 14539; Windhawk PR 6902, https://github.com/ramensoftware/windhawk-mods/pull/6902; https://github.com/cats-inc/cats-platform/pull/128 |
| Which program owns an icon | UI Automation does not say: the buttons have no window handle. Windows 11 keeps one record per icon under `HKCU\Control Panel\NotifyIconSettings\<id>` with `ExecutablePath`, `InitialTooltip`, `UID`, `IconSnapshot` and `IsPromoted`, including stale records for icons long gone | https://www.winhelponline.com/blog/clear-customize-notifications-tray-items-windows/, https://note.com/ben67366/n/nb9a59559fefc |
| Telling a live icon from a stale record | `Shell_NotifyIconGetRect` with the owner's window and the icon's ID succeeds only for an icon that exists, and returns where it is | https://learn.microsoft.com/windows/win32/api/shellapi/nf-shellapi-shell_notifyicongetrect; used this way in Bloom issue 277 |
| TB_GETBUTTON | The Windows 10 route (the `ToolbarWindow32` in `TrayNotifyWnd`, read with TB_GETBUTTON and TRAYDATA from Explorer's memory) no longer exists on Windows 11 22H2 and later | Stack Overflow 78494726; trailist README |
| Right click on an icon | UI Automation exposes only Invoke and ScrollItem on the icon, so the menu needs a real right click at the icon's position (SendInput) | Bloom issue 277; https://stackoverflow.com/questions/79659296/ (Invoke "only works for the left click") |
| Show all icons | `IsPromoted` = 1 per record shows the icon on the taskbar, the same value Settings, Taskbar writes; Windows 10 uses `EnableAutoTray` = 0 | Super User 1680130, https://superuser.com/questions/1680130/; Windhawk mods issue 146; Microsoft Tech Community reply, https://techcommunity.microsoft.com/discussions/windows11/show-all-icons-in-system-tray-option-in-windows11/3359877/replies/4043766 |
| Hiding the stock tray or replacing the chevron | Not possible without code inside Explorer (Windhawk, trailist's DLL) or replacing the taskbar | section 2 |
| Reordering icons | Windows keeps the order to itself (Stack Overflow 78494726 names a `UIOrderList` value, undocumented). Not done | Stack Overflow 78494726 |
| Global shortcut | `RegisterHotKey` fails when another app has the same keys, which is the conflict check. Microsoft documents shortcuts with the Windows key as reserved for the system, yet PowerToys and OneNote register Windows+Alt shortcuts | https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-registerhotkey, https://devblogs.microsoft.com/oldnewthing/20071130-00/?p=24333 |
| Keep awake | `SetThreadExecutionState(ES_CONTINUOUS \| ES_SYSTEM_REQUIRED \| ES_DISPLAY_REQUIRED)`, as PowerToys Awake; released when the thread or process ends | https://learn.microsoft.com/en-us/windows/powertoys/awake, https://den.dev/blog/new-awake/ |
| Screenshots | Snipping Tool's `ms-screenclip://capture/image?...` URI; an unpackaged app must not pass a redirect URI | https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-snipping-tool |
| Volume per app | `ms-settings:apps-volume` opens the mixer in Settings on Windows 11 | https://www.softwareok.com/?page=windows-setting-ms-settings-apps-volume |
| Store policy and safety | Injecting into Explorer or patching system files is out: it breaks with updates, looks like malware to antivirus, and SignPath refuses software that modifies the system without warning (oss-launch research, section 5) | `docs/research/oss-launch-2026-12.md` |

### Checked on a real shell

The `Screenshots` workflow runs `TraysFuneral.exe --tray-report` on GitHub's `windows-2025` runner (Windows Server
2025, build 26100, the Windows 11 24H2 taskbar) with a test icon owned by `pwsh.exe`. Run 49854825805 on 2026-12-16
showed:

- App icons on the taskbar and in the hidden icons flyout: Button, AutomationId `NotifyItemIcon`, class
  `SystemTray.NormalButton`, name = tooltip, Invoke available, no window handle.
- The hidden icons button: AutomationId `SystemTrayIcon`, class `SystemTray.NormalButton`, name "Show Hidden Icons".
  The other `SystemTrayIcon` buttons have other classes: network `SystemTray.AccentButton`, volume and notifications
  `SystemTray.OmniButtonRight`, clock `SystemTray.OmniButtonLeft`, Show desktop `SystemTray.ShowDesktopButton`. The
  app finds the button by that class, so it does not depend on the display language.
- `TopLevelWindowForOverflowXamlIsland` did not exist until the button was invoked; then it held the hidden icons.
- NotifyIconSettings records with `ExecutablePath` (known folder GUID prefixes such as
  `{6D809377-6AF0-444B-8957-A3773F02200E}` for Program Files), `UID`, `InitialTooltip`, `IconGuid`, `IsPromoted`.
- What the app listed: the test icon (pid of the `pwsh` that owns it, its window and ID) and Service Fabric Local
  Cluster Manager, both hidden in the flyout and found without opening it. Left out as Windows components: Azure Arc
  (in the Windows folder), Safely Remove Hardware (Explorer) and Tray's Funeral itself.

## 4. Choosing the default shortcut

Windows documents these Windows+Alt shortcuts: B (HDR), D (date and time), H (voice typing), K (microphone mute),
Up and Down (snap), Enter (taskbar settings), numbers (jump lists)
(https://support.microsoft.com/en-us/windows/keyboard-shortcuts-in-windows-dcc61a57-8ff0-cffe-9796-cb9706c75eec).
Xbox Game Bar takes G, R, T (recording timer, so the suggested Win+Alt+T is taken), M and Print Screen
(https://news.xbox.com/en-us/2015/07/29/windows-for-the-record-a-game-bar-how-to/). PowerToys takes Space (Command
Palette); OneNote takes N (https://www.reddit.com/r/OneNote/comments/qdzf65/). Ctrl+Alt shortcuts collide with AltGr
characters on many keyboard layouts. Default: **Windows+Alt+A**, which none of these use; it can be changed, and a
change is refused when another app already has the keys.

## 5. Decisions for Tray's Funeral

- Find icons from the NotifyIconSettings records, confirm each with `Shell_NotifyIconGetRect` against the program's
  own windows (which also names the exact process), and take live names from UI Automation. Windows 10: UI Automation
  names, matched to a program only when exactly one program's name or description matches.
- Click an app's own icon: left click by Invoke or by a click at the position Windows reports; right click by a
  click at that position, opening the hidden icons flyout first when needed. The hub closes before it clicks.
- Show all icons writes `IsPromoted` per record (the documented-in-practice switch Settings uses), saves every old
  value first, and writes them back when turned off, the opposite of Windhawk issue 931.
- Quick tools open what Windows already has (volume mixer, Snipping Tool, clipboard history, Task Manager) instead of
  reimplementing them; keep awake and the memory page are the two that the app does itself, because Windows has no
  quick way to do either.
- Not done, because a separate app cannot: hide the stock tray, replace the chevron, reorder icons, show the tray on
  every monitor, or change Quick Settings.

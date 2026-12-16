# Design and copy research

Date: 2026-12-16. Question: what do well-made Windows utilities look like, and how do they describe themselves, so
that Tray's Funeral reads as a Windows app and not as a generated one. Screenshots were taken on 2026-12-16 at
1280 x 800 and are kept in `img/` for reference only; they belong to their owners.

## What was looked at

| Product | Link | What it is |
| --- | --- | --- |
| EarTrumpet | https://eartrumpet.app/, https://github.com/File-New-Project/EarTrumpet | Per-app volume flyout in the notification area. Closest match to this app's shape |
| Twinkle Tray | https://twinkletray.com/ | Monitor brightness flyout in the notification area |
| PowerToys | https://learn.microsoft.com/windows/powertoys/, https://github.com/microsoft/PowerToys | Microsoft's open-source utilities, WinUI 3 |
| Files | https://files.community/ | Open-source file manager, WinUI 3, sold on the Store |
| ShareX | https://getsharex.com/ | Open-source screenshot tool |
| Everything | https://www.voidtools.com/ | File name search |
| Windows design guidance | https://learn.microsoft.com/windows/apps/design/ | Color, materials, typography, writing |
| Fluent 2 | https://fluent2.microsoft.design/ | Microsoft's design system |
| WinUI flyouts | https://learn.microsoft.com/windows/apps/develop/ui/controls/dialogs-and-flyouts/flyouts | When to use a flyout |

Ditto (https://ditto-cp.sourceforge.io/) was on the list; its site showed a bot check to the browser and was dropped.
The PowerToys Store page rendered blank without a signed-in session.

## The apps

### Flyouts in the notification area

![EarTrumpet's flyout above the taskbar](img/eartrumpet-flyout.jpg)

EarTrumpet. One header line (the device name) in regular weight. Each row is an app icon, a slider and a number. No
borders between rows, no coloured labels, no bold. The only accent colour is the slider fill, which is the user's
accent from Windows. Muted rows are drawn in a dimmer text colour instead of being marked with a badge.

![Twinkle Tray's flyout](img/twinkletray-flyout.jpg)

Twinkle Tray. A semibold title, two plain icon buttons on the far side (link, settings) with no background, then one
row per monitor: outline icon, name, slider, value. The whole panel uses two text sizes.

What both do:

- The panel is the window. No card inside a card, no extra frame.
- Status is carried by the content (a muted icon, a dimmer row), not by a coloured pill.
- Icons are monochrome outlines in the text colour. The only colour comes from app icons or the user's accent.
- One accent element at most, and it means something (the value you are changing).

### Full apps

![Files](img/files-app.jpg)

Files. Mica window, a light command bar with outline icons and short labels ("New", "Extract"), a list with
secondary text in a lighter grey. The one filled accent element on the page is the selected tab indicator.

![Everything](img/everything-site.jpg)

Everything. A plain list view with Name, Path, Size and Date columns. The UI has no decoration at all and the app is
still the reference for its job.

## The websites and copy

![Files website](img/files-site.jpg)

Files. Headline, one sentence of what it is, one Store button, one line of fact: "Open source. Your Store purchase
funds development." Each feature is a name and a sentence that says what you do: "Press Ctrl+Shift+E on an archive
and Files picks where it goes." Shortcuts and numbers are written out.

![ShareX website](img/sharex-site.jpg)

ShareX. Name, a six-word line ("Screen capture, file sharing and productivity tool"), three buttons, then a real
screenshot. Claims are checkable: "Over 18 years of active development", "More than 34 million downloads".

![voidtools](img/everything-site.jpg)

Everything. "Locate files and folders by name instantly." then six short facts and the download buttons. No
paragraph of marketing.

![EarTrumpet website](img/eartrumpet-site.jpg)

EarTrumpet. "Volume control for Windows" and a Store button. Its README quotes press instead of praising itself.

![PowerToys docs](img/powertoys-docs.jpg)

PowerToys is the counter-example worth keeping in mind. Its README says "a collection of utilities that help you
customize Windows", which is fine. Its docs page says "designed to help power users", "streamline workflows",
"unlock customization options" and "faster, smarter, and with more control". Those are the phrases that make text
read as filler; the README line says the same thing in nine words.

![Twinkle Tray website](img/twinkletray-site.jpg)

Twinkle Tray's feature list is mostly concrete ("Works with most laptops and DDC/CI-enabled monitors", "Supports
command line arguments") with one generic line ("Seamlessly blends in with Windows 10 & Windows 11").

## What Microsoft's guidance says

- Acrylic "is used only for transient, light-dismiss surfaces such as flyouts and context menus"; Mica is for
  long-lived windows ([Materials](https://learn.microsoft.com/windows/apps/design/signature-experiences/materials)).
  The flyout should use the acrylic backdrop on the window, not an acrylic brush painted on a grid.
- "Accent colors are used sparingly to highlight important elements" and red and green should never be the only
  difference between items ([Color](https://learn.microsoft.com/windows/apps/design/signature-experiences/color)).
  The old Running and Stopped badges were green and grey with white text: colour-only, and not the user's accent.
- Type ramp: Caption 12/16, Body 14/20, Body Strong 14/20 semibold, Subtitle 20/28. Regular for text, Semibold for
  titles, no Bold, sentence case everywhere
  ([Typography](https://learn.microsoft.com/windows/apps/design/signature-experiences/typography)).
- Writing: lead with what matters, use the active voice, address the user as "you", no period on buttons or labels,
  periods on full sentences in tooltips and dialogs, dialog buttons answer the dialog's title
  ([Writing style](https://learn.microsoft.com/windows/apps/design/style/writing-style)).
- Flyouts are light-dismiss containers attached to what opened them
  ([Flyouts](https://learn.microsoft.com/windows/apps/develop/ui/controls/dialogs-and-flyouts/flyouts)).

![WinUI flyout docs](img/fluent-flyouts-doc.jpg)

## Signs of a generated look, and what replaces them here

| Sign | Where it was | Now |
| --- | --- | --- |
| Coloured status pills with white text | Green "Running" and grey "Stopped" badge on every row; same for Enabled and Disabled | Status is a secondary caption under the name, and the row's one button switches between End task and Start |
| Accent or acrylic brush painted on the whole panel | `SystemAcrylicElementBackgroundBrush` on the root grid. That brush is from UWP and does not exist in WinUI 3, so the flyout failed to open at all (found by the screenshot run) | The window's own `DesktopAcrylicBackdrop`, the way Windows' flyouts are drawn |
| Sizes and greys picked by hand | `FontSize="11"` captions (below Windows' 12 px minimum), `FontSize="16"` header, `Opacity="0.6"` for secondary text | The type ramp styles (Caption, Body, Body Strong) and the theme's secondary text brush |
| Buttons stretched to equal widths | The footer's buttons split the width whatever their labels | Buttons sized to their labels, the main action first as in Windows dialogs, one accent button |
| Two lines of grey detail under every name | Full program path, or command line plus location, on every row | One caption line (status, or where the entry lives); the path or command is the row's tooltip |
| Mixed icon sets and glyph codes | Segoe glyphs by code point (E72B, E713...) next to the brand art | Saqr Icons outlines, one stroke width, in the text colour |
| A counter line under every list | "Tray apps found: 6" always shown under the list | The line moves into the footer in the Caption style and secondary colour; an empty list says why it is empty |
| Emoji in headings | `master` README: "Tray's Funeral 🎩⚰️", "🎯 Tray Icon Management", "⚙️ Startup Manager" | No emoji |
| Bold label, colon, restated label | "**Scan & Detect**: Automatically detect all running tray applications" | One sentence per item that says what happens |
| Claims the code does not back | "Automatically detect all running tray applications", "Restart: Stop and restart", "Download the latest `.exe` from the Releases page" (there were no releases) | Only what the code does, with its limits stated |
| Headings for everything | 34 headings in `master`'s README, many over one or two lines | Fewer headings; short paragraphs |
| Filler words | "Simply run `TraysFuneral.exe`" | Plain instructions |

## Copy rules for this repository

1. Say what the app does in the first line: it lists the apps in your notification area and ends or restarts them,
   and it turns startup apps on and off.
2. Every claim matches the code. Examples: it cannot end Windows components or apps running as administrator; it
   changes only the signed-in user's startup entries; it does not collect data.
3. Numbers and shortcuts are written out: Ctrl+A, Delete, Esc.
4. No words from the banned list in `AGENTS.md`, no rhetorical questions, no runs of three adjectives, no em or en
   dashes.
5. Arabic is written for Arabic readers, not translated word for word. It uses the terms Windows uses in Arabic
   («منطقة الإعلامات», «بدء التشغيل», «إنهاء المهمة»).
6. Buttons are verbs of one or two words. Dialog buttons repeat the verb in the dialog title.

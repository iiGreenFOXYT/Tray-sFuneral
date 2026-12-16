# Open-source launch research

Date: 2026-12-16. Every page below was read on that date. Pages change; check the source again before relying on a
row, and update this file when you do.

Questions: which improvements are worth the effort for a tray app that ends and restarts notification-area apps and
manages startup apps; how a developer in Egypt can receive donations; how to sign and publish free Windows builds of an
open-source app.

## 1. Similar tools and what users ask for

| Source | URL | What it shows |
| --- | --- | --- |
| Sysinternals Autoruns | https://learn.microsoft.com/sysinternals/downloads/autoruns | Unchecking an entry disables it; **Jump to Entry** opens the registry or file location; display filters such as hiding Microsoft entries; scans other user accounts |
| Sysinternals Process Explorer | https://learn.microsoft.com/sysinternals/downloads/process-explorer | A process list with a search for handles and DLLs. Linked from Autoruns for the running process of an entry |
| Configure startup applications in Windows (Microsoft Support) | https://support.microsoft.com/windows/configure-startup-applications-in-windows-115a420a-0bff-4a6f-90e0-1934c844e473 | Task Manager's startup page shows an impact rating measured from CPU time and disk use during startup: Low under 300 ms of CPU and 292 KB of disk, High over 1 second or 3 MB. Windows measures it; it is not a documented registry value. Also lists the Run keys and the two Startup folders the app already reads |
| NirSoft WhatInStartup | https://www.nirsoft.net/utils/what_run_in_startup.html | Disable, enable, delete, save the list to text, CSV, HTML or XML; "Process Created On" and "Process Path" columns; a "Permanent Disabling" mode that runs in the background |
| r/Windows11: closing programs that keep running in the tray | https://www.reddit.com/r/Windows11/comments/1iyx1n1/how_to_close_programs_that_keep_running_in_the/ | The user closes Zoom with its window's cross and still has to exit it from the tray |
| r/lowendgaming: kill background and tray apps at once | https://www.reddit.com/r/lowendgaming/comments/1kzyntl/any_app_that_kills_the_background_processes_and/ | Asks for one place to end background and tray apps before a game; answers point to Process Explorer |
| r/Windows11: so many tray icons | https://www.reddit.com/r/Windows11/comments/1uewbgo/so_many_system_tray_icons_what_about_you/ | Top answer: turn off startup apps; Steam named as using too many resources |
| r/pcmasterrace: items in your tray | https://www.reddit.com/r/pcmasterrace/comments/15qjor0/how_many_items_in_your_tray_do_you_usually_have/ | "The less the better it consumes RAM and CPU" |
| EarTrumpet issue 1857 | https://github.com/File-New-Project/EarTrumpet/issues/1857 | A blind user: fields in a tray flyout's settings have no accessible names for NVDA and JAWS |
| EarTrumpet issue 413 | https://github.com/File-New-Project/EarTrumpet/issues/413 | A blind developer cannot do one task in a tray flyout with a keyboard or screen reader |
| PowerToys issues 765, 19713, 23715 | https://github.com/microsoft/PowerToys/issues/765, https://github.com/microsoft/PowerToys/issues/19713, https://github.com/microsoft/PowerToys/issues/23715 | People want fewer tray icons, to the point of asking apps to hide their own |

What this says for Tray's Funeral:

- People decide what to end by what it costs them. The Reddit threads name memory ("consumes RAM"); Task Manager's
  only startup measure is resource use. Showing memory per tray app, and sorting by it, answers that directly.
- Autoruns and Task Manager both offer a way to the file behind an entry (Jump to Entry, Open file location).
- A restart for a stuck tray app is what the old README promised and never had. It is End then Start on the same
  program, both of which already pass the safety gate.
- Accessibility problems are the issues blind users file against tray flyouts. A list item with no name of its own is
  read by its `ToString`, which for the app's rows was the type name, and status changes raised no event.
- A search box: Autoruns and WhatInStartup lean on filters because startup lists get long. Cheap to add.

## 2. Improvements chosen

| Improvement | Why, from above | Effort | Safety |
| --- | --- | --- | --- |
| Search box on both pages | Long lists; Autoruns and WhatInStartup filter | Small: `ListFilter` in Core | Bulk actions touch only rows the list shows, and rows hidden by a search are unselected, so End all never ends an app the user cannot see |
| Memory per tray app and a sort box | Reddit threads judge tray apps by RAM | Small: one more field from `Process.WorkingSet64`, `MemoryFormat` in Core | Read only |
| Restart and Open file location, from a row menu | Old promise; Autoruns Jump to Entry; Task Manager Open file location | Small: `RestartAsync` reuses `EndAsync` and `StartAsync`; `IShellService` | Restart goes through `ProcessGuard` like End; nothing starts if the app could not be ended |
| "Disabled on" date for startup entries | Windows stores the time in the StartupApproved value the app already reads (bytes 4 to 11) | Small: `StartupApproval.DisabledAt` | Read only |
| Narrator and keyboard | EarTrumpet issues 1857 and 413 | Small: row names, live status, Ctrl+F, F5, separate empty, no-match and failed states | None |

Considered and left out:

- **Update check against GitHub Releases.** The app makes no network calls and its manifest asks for no network
  capability (AGENTS.md). An update check would change that. Store installs update themselves.
- **Startup impact.** Task Manager measures it from CPU and disk use at boot. It is not a documented registry value,
  and reading Windows' diagnostics would be guesswork. The disabled date is the part Windows does record.
- **CPU per app.** Needs sampling over time and a timer while the flyout is open. More work than memory for less
  signal in a flyout that is open for seconds.
- **Export the list.** WhatInStartup has it; no request found for it in a tray tool.
- **Settings page with launch at login and theme.** Useful, but launch at login works differently for the MSIX and
  unpackaged builds (a `StartupTask` against a Run value), and theme already follows Windows. Listed in
  `docs/CONTRIBUTING-IDEAS.md`.

## 3. Licence

The repository is MIT (`LICENSE`, "Copyright (c) 2026 Karim Yossry"). The name matches the README and
`Directory.Build.props`; git history shows the owner committing as KarimYossry and iiGreenFOXYT. The repository
uses no SPDX headers, so none were added.

Packages the app ships, from `dotnet list package --include-transitive` on 2026-12-16:

| Package | Version | Licence |
| --- | --- | --- |
| CommunityToolkit.Mvvm | 8.4.2 | MIT |
| H.NotifyIcon.WinUI, H.NotifyIcon, H.GeneratedIcons.System.Drawing | 2.4.1 | MIT |
| Interop.UIAutomationClient | 10.19041.0 | MIT |
| Microsoft.WindowsAppSDK and its components (AI, Base, DWrite, Foundation, InteractiveExperiences, ML, Runtime, Widgets, WinUI) | 1.8.x | Microsoft Software License Terms; the ML package carries its own third-party notices (ONNX Runtime, Intel MKL and others) and Base carries a NOTICE file |
| Microsoft.Web.WebView2 | 1.0.3179.45 | Microsoft BSD-style |
| System.Drawing.Common, Microsoft.Win32.SystemEvents | 10.0.0 | MIT |
| System.Numerics.Tensors | 9.0.0 | MIT (new in the notices; pulled in by Microsoft.WindowsAppSDK.ML) |
| .NET runtime | 10.0.x | MIT; only in the self-contained release zips |

Build only: Microsoft.Windows.SDK.BuildTools and Microsoft.Windows.SDK.BuildTools.MSIX.

## 4. Donations from Egypt

| Channel | Source | Egypt | Notes |
| --- | --- | --- | --- |
| GitHub Sponsors | https://docs.github.com/sponsors/getting-started-with-github-sponsors/about-github-sponsors | **Supported.** Egypt is on the list of supported regions; https://github.com/sponsors says 103 regions | No fee on sponsorships from personal accounts; up to 6% from organizations. Payout to a bank account in the same region through Stripe Connect, or a fiscal host. Needs 2FA, a W-8BEN tax form and a review of a few days (https://docs.github.com/sponsors/receiving-sponsorships-through-github-sponsors/setting-up-github-sponsors-for-your-personal-account) |
| Ko-fi | https://help.ko-fi.com/hc/en-us/articles/360009265834-Can-I-use-Stripe-in-my-country (summary read in search results; the page returned 403 to the fetcher) | **Through PayPal only.** Stripe does not serve Egypt; Ko-fi says creators outside Stripe's list can use PayPal | Money goes straight to the creator's PayPal |
| PayPal | https://www.paypal.com/eg/cshelp/article/how-do-i-receive-money-through-paypal-help667 (summary read in search results; the page returned 403) | **Receiving works** once the account has a confirmed email and a confirmed Visa credit card or US bank account | Liberapay also lists Egypt as a PayPal territory |
| Liberapay | https://liberapay.com/about/global | **Barely supported** (PayPal only) | Donations to Egypt cannot be grouped to lower fees |
| Buy Me a Coffee | https://help.buymeacoffee.com/en/articles/6258038-supported-countries-for-payouts-on-buy-me-a-coffee | **Not supported.** Payouts through Stripe only; Egypt is not on the list (page dated 2026-10-09) | |
| Open Collective (Open Source Collective) | https://docs.oscollective.org/for-hosted-member-projects/spending-money-and-getting-paid/expense-policies-and-limitations | **Not verified.** Pays expenses by PayPal and Wise only | A fiscal host takes a fee and asks for receipts or invoices. More process than a one-person project needs |
| Patreon | https://support.patreon.com/hc/en-us/articles/39694936541965-Payouts-guide-for-creators-outside-of-the-US (403 to the fetcher) | **Not verified.** Search summaries say Payoneer and PayPal are offered in the listed countries; the list itself could not be read | Built for memberships with rewards, not one-off tips |

Recommendation: GitHub Sponsors first (no fee, Egypt supported, already where contributors are), then Ko-fi with
PayPal for people without a GitHub account. `.github/FUNDING.yml` names only `github: [iiGreenFOXYT]`, which shows
the Sponsor button once the Sponsors profile is approved. Ko-fi and Liberapay lines are there, commented out, for the
owner to turn on after signing up. Steps in `docs/DONATE.md`.

## 5. Signing and publishing

| Option | Source | Finding |
| --- | --- | --- |
| Microsoft Store (MSIX) | https://learn.microsoft.com/windows/apps/package-and-deploy/code-signing-options | Free and worldwide; Microsoft re-signs the package; no SmartScreen warning. Individual developer registration is free (https://learn.microsoft.com/windows/apps/publish/whats-new-individual-developer) |
| Azure Artifact Signing (formerly Trusted Signing) | Same page; https://azure.microsoft.com/products/artifact-signing | About US$9.99 a month for 5,000 signatures. **Individual developers must be in the USA or Canada**, so it is not open to the owner in Egypt. Reputation still builds over time |
| OV certificate | Same page | US$150 to 300 a year, key on a hardware token or cloud HSM; worldwide |
| SignPath Foundation | https://signpath.org/terms | Free for OSI-licensed projects with no proprietary code, that are actively maintained and **already released** in the form to be signed. The certificate is issued to SignPath Foundation, which becomes the publisher. Every release needs manual approval; builds must come from CI; MFA for all team members; a "Code signing policy" section on the home page with team roles and a privacy line; signed files must carry product name and version metadata. Hacking tools are refused; "software must not modify the user's system configuration without proper warnings", which the app's confirmations and reversible StartupApproved writes satisfy |
| winget | https://learn.microsoft.com/windows/package-manager/package/repository | A pull request to microsoft/winget-pkgs with a manifest under `manifests/<letter>/<publisher>/<app>/<version>`; automated validation including antivirus scans, then manual review. Installer URLs must be the publisher's own HTTPS release location (GitHub Releases qualifies). A zip with a portable exe uses `InstallerType: zip` and `NestedInstallerType: portable` (https://github.com/microsoft/winget-pkgs/blob/master/doc/manifest/schema/1.12.0/installer.md) |

Plan: unsigned zips with SHA256SUMS on GitHub Releases now (`.github/workflows/release.yml`, said plainly in the
notes); the Store as the signed channel; apply to SignPath Foundation after the first release exists; submit to
winget after the first release. Steps in `docs/RELEASING.md`.

## 6. Contributor setup

| Topic | Source |
| --- | --- |
| Contributor Covenant 2.1 | https://www.contributor-covenant.org/version/2/1/code_of_conduct/, text from https://raw.githubusercontent.com/EthicalSource/contributor_covenant/release/content/version/2/1/code_of_conduct.md |
| FUNDING.yml syntax | https://docs.github.com/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/displaying-a-sponsor-button-in-your-repository |
| Actions versions pinned | `gh api repos/<action>/releases/latest` on 2026-12-16: actions/checkout v7.0.1, actions/setup-dotnet v6.1.0, actions/upload-artifact v7.0.2, actions/download-artifact v8.0.2 |

# Aqua Browser

**A Windows 10/11 browser built on WPF, .NET 10 and Microsoft Edge WebView2: vertical tabs, a glass interface, and ad and tracker blocking built in.**

[![CI](https://github.com/malek-hassan-ashour/Aqua/actions/workflows/ci.yml/badge.svg)](https://github.com/malek-hassan-ashour/Aqua/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/malek-hassan-ashour/Aqua)](https://github.com/malek-hassan-ashour/Aqua/releases)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4)](https://github.com/malek-hassan-ashour/Aqua/releases)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)
[![License: GPL-3.0](https://img.shields.io/badge/license-GPL--3.0-blue)](LICENSE)

> **Preview, 1.0.0.** The solution builds on Windows, all 83 unit tests pass there, and the packaged exe starts, draws its window and starts its WebView2 engine on the Windows CI runner. It has **not been used interactively on a Windows 10 or 11 desktop yet**, so treat 1.0.0 as a preview to try, not a daily driver. See [Status](#status) for the exact picture.

## Why Aqua

Protection is part of the browser, not an extension you install afterwards. Aqua ships with its own filter engine, a redirect and pop-up guard, and per-site controls, all of it running locally. There is no account, no sync and no telemetry: history, bookmarks, downloads and settings stay in one SQLite database on your machine.

The interface is a vertical sidebar shell with a light and dark theme and a right-to-left layout for Arabic.

## Features

### Browsing
- Multi-tab browsing on WebView2, one browser view per tab, with a vertical tab strip
- Address bar that takes a URL or a search: DuckDuckGo by default, plus Google, Bing, Startpage and Wikipedia
- Back, forward, reload, home; favicon and page title kept in sync; loading bar and status strip
- Private tabs (`Ctrl+Shift+N`) on a separate profile
- Optional session restore
- Custom new-tab page (`aqua://newtab`) with search and tiles that follows the current theme

### Protection (Aqua Shield)
Aqua Shield is on by default at the **Balanced** profile.

- Network-level ad blocking driven by EasyList, EasyPrivacy and a bundled starter list that works offline
- **Strict** profile also blocks first-party tracker scripts, and warns that some sites may break
- Cosmetic filtering through sanitized selector injection
- Redirect, pop-up and pop-under guard: a multi-signal verdict over navigation and new-window events (user gesture, list reputation, redirect chain, window context)
- Per-site exceptions, plus a one-click pause for the whole shield
- Counters report what was actually blocked in the session
- Filter lists refresh daily with an atomic last-known-good fallback
- Optional hosts-format threat list with a warning interstitial. No real-time protection claims

### Privacy
- No account, no telemetry, no cloud sync
- History, bookmarks and download records in a local SQLite database
- One-click clearing of history, download records, remembered permission decisions, and cookies plus cache
- Origin-aware prompts for camera, microphone, location, notifications, clipboard and autoplay, each with "remember for this site"
- Confirmation before opening external protocols, and URL redaction in logs

### Translation
- User-triggered and selection-only: the selected text goes to a LibreTranslate-compatible provider and the provider is named in the result
- Endpoint and optional API key are configurable; no keys are bundled

### Interface
- Custom window chrome and a collapsible vertical sidebar that turns into an icon rail
- Complete Light and Dark themes
- English and Arabic UI resources with live language switching
- RTL layout for Arabic and LTR layout for English; address/URL fields remain LTR
- Windows display-language detection on first launch with persisted manual-language preference
- Overlay panels for history, downloads, settings and translation results
- Keyboard: `Ctrl+T` new tab, `Ctrl+Shift+N` private tab, `Ctrl+W` close tab, `Ctrl+L` address bar, `Ctrl+R` reload, `Alt+Left` / `Alt+Right` back and forward, `Ctrl+H` history, `Ctrl+J` downloads, `Ctrl+D` bookmark, `Esc` close panel

## Status

| Area | State |
| --- | --- |
| Solution builds in Release on Windows | Yes, green on `windows-latest` in CI |
| Unit tests | 83 of 83 pass on Windows (53 Core, 30 Services) |
| Windows x64 packages | Built by CI, attached to the release |
| Starts and renders on Windows | Yes on the CI runner (Windows Server 2025): the window draws, the WebView2 engine starts, no error dialog |
| Interactive use on a Windows 10/11 desktop | **Not done yet.** This is the next milestone |
| Code signing | Not signed, so SmartScreen warns on first run |
| Installer (MSI or NSIS) | Not yet. The packages are zip archives |
| Auto-update | Not in 1.0 |
| License | GPL-3.0, see [LICENSE](LICENSE) |

Planned next: a manual QA pass on Windows 10 and 11 (launch, tab lifecycle, Shield against real pages, downloads, permission prompts), then a signed build and a proper installer.

## Install

Windows 10 or 11, x64. Download from [Releases](https://github.com/malek-hassan-ashour/Aqua/releases):

| Package | Needs | Size |
| --- | --- | --- |
| [Aqua-1.0.0-win-x64.exe](https://github.com/malek-hassan-ashour/Aqua/releases/download/v1.0.0/Aqua-1.0.0-win-x64.exe) | The WebView2 runtime, no .NET install | 164 MB |
| [Aqua-1.0.0-win-x64-selfcontained.zip](https://github.com/malek-hassan-ashour/Aqua/releases/download/v1.0.0/Aqua-1.0.0-win-x64-selfcontained.zip) | The WebView2 runtime, no .NET install | 71.6 MB |
| [Aqua-1.0.0-win-x64-frameworkdependent.zip](https://github.com/malek-hassan-ashour/Aqua/releases/download/v1.0.0/Aqua-1.0.0-win-x64-frameworkdependent.zip) | WebView2 and the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) | 9.5 MB |

[SHA256SUMS.txt](https://github.com/malek-hassan-ashour/Aqua/releases/download/v1.0.0/SHA256SUMS.txt) lists the hashes of all three.

1. Unzip the package into a folder you want to keep it in, or just run the single-file `Aqua.exe` where you saved it. The single-file build unpacks its runtime and its `NewTab` and `Resources` files into a temporary folder on first launch, so the first start takes a few seconds longer.
2. Make sure the **Microsoft Edge WebView2 Evergreen Runtime** is installed. It ships with Windows 11 and with current Windows 10 builds; if it is missing, Aqua says so at startup and links to the installer instead of crashing.
3. Run `Aqua.exe`. The build is unsigned, so SmartScreen may ask: **More info**, then **Run anyway**.
4. App data (database, filter lists, logs, WebView2 profile) lives in `%LOCALAPPDATA%\AquaBrowser`. Removing the folder removes the browser's data.

## Build from source

Requirements: .NET 10 SDK (developed against 10.0.405) and, to run, the WebView2 Evergreen Runtime.

```bash
git clone https://github.com/malek-hassan-ashour/Aqua.git
cd Aqua

dotnet restore Aqua.slnx
dotnet build Aqua.slnx -c Release
dotnet test Aqua.slnx -c Release

dotnet run --project src/Aqua.Browser.Desktop
```

Packaging for Windows x64, the same two packages the release carries:

```powershell
# self-contained, no .NET needed on the target machine
dotnet publish src/Aqua.Browser.Desktop -c Release -r win-x64 --self-contained true -o artifacts/win-x64-selfcontained

# framework-dependent, small, needs the .NET 10 Desktop Runtime
dotnet publish src/Aqua.Browser.Desktop -c Release -r win-x64 --self-contained false -o artifacts/win-x64-frameworkdependent
```

The desktop project sets `EnableWindowsTargeting`, so the solution also compiles on Linux and macOS for CI purposes. Running it still requires Windows. More detail in [BUILDING.md](BUILDING.md).

## Architecture

```
Aqua.Browser.Desktop      WPF shell, tabs, WebView2 bridging, panels, themes
Aqua.Browser.Services     SQLite data, settings, shield runtime, filter updates, translation provider
Aqua.Browser.Core         filter engine, redirect classifier, URL policy, provider contracts (no UI, no WebView2)
Aqua.Browser.Infrastructure  paths, rolling file logging, URL redaction
```

- `Aqua.Browser.Core` holds the logic worth testing on its own: the adblock engine and rule parser, the redirect classifier, URL normalization and search providers. It has no UI or WebView2 dependency.
- The shield engine is pure C#, a deliberate dependency-light alternative to native adblock bindings. The reasoning is in [ADR-0002](docs/engineering-decisions/ADR-0002-adblock-engine.md).
- The shell keeps all browser views as children of one host and swaps the host with the overlay layer, so WPF content is never drawn under the native WebView2 surface.
- The new-tab page is HTML served from a virtual host and talks to the shell over `postMessage`.

Full write-up, including the engineering decisions and the stage reports: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Testing

83 unit tests across two projects, all of them run on every push on `windows-latest`:

- `Aqua.Browser.Core.Tests` (53): adblock rule parsing and matching, cosmetic rules, redirect classification, URL normalization and search resolution
- `Aqua.Browser.Services.Tests` (30): settings store, SQLite schema and queries, shield runtime and list handling, translation provider

```bash
dotnet test Aqua.slnx -c Release
```

The tests cover the logic, not the UI. On top of them, the Windows CI job runs a smoke test on the packaged exe: it starts the app, samples the process for 32 seconds (alive, responding, window title, WebView2 child processes), captures desktop screenshots and the app's own log, then stops it. That proves the app launches and draws; it does not replace using it. See [docs/TEST_STRATEGY.md](docs/TEST_STRATEGY.md).

## Documentation

| Document | What is in it |
| --- | --- |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Component map and key decisions |
| [docs/PRODUCT_REQUIREMENTS.md](docs/PRODUCT_REQUIREMENTS.md) | The implemented feature scope |
| [docs/SECURITY_MODEL.md](docs/SECURITY_MODEL.md) | Threat model and boundaries |
| [docs/PRIVACY_DATA_FLOW.md](docs/PRIVACY_DATA_FLOW.md) | What data exists and where it goes |
| [docs/TEST_STRATEGY.md](docs/TEST_STRATEGY.md) | What the tests cover |
| [docs/RELEASE_CHECKLIST.md](docs/RELEASE_CHECKLIST.md) | Steps for a release, including the manual QA still pending |
| [docs/engineering-decisions/](docs/engineering-decisions/) | ADRs, including the target framework and the adblock engine |
| [docs/stages/](docs/stages/) | Build-out reports, stage by stage |
| [USER_GUIDE.md](USER_GUIDE.md) | How to use the browser |
| [INSTALLATION.md](INSTALLATION.md) | Install and data locations |
| [CHANGELOG.md](CHANGELOG.md) | Release history |

## License

Aqua Browser is free software under the **GNU General Public License v3.0**. The full text is in [LICENSE](LICENSE). You may use, study, share and modify it; anything you distribute that is built on it has to stay under the same license.

Every third-party component Aqua links is permissive and compatible with GPL-3.0: MIT for .NET, WPF, the WebView2 SDK, CommunityToolkit.Mvvm and Microsoft.Extensions.*, Apache-2.0 for Microsoft.Data.Sqlite and the test stack, public domain for SQLite. EasyList and EasyPrivacy are GPLv3 filter lists, fetched at runtime from their official sources and never bundled. Details in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and [docs/DEPENDENCY_LICENSE_AUDIT.md](docs/DEPENDENCY_LICENSE_AUDIT.md).

## Third-party

Aqua is built on .NET 10, WPF, the Microsoft Edge WebView2 SDK, CommunityToolkit.Mvvm, Microsoft.Extensions.*, Microsoft.Data.Sqlite and, for tests, xUnit. Filter lists are downloaded at runtime from their official sources and are not redistributed with the app: EasyList and EasyPrivacy from [easylist.to](https://easylist.to/). Licenses and attributions are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and [docs/DEPENDENCY_LICENSE_AUDIT.md](docs/DEPENDENCY_LICENSE_AUDIT.md).

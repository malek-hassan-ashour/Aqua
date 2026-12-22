# Aqua Browser — Performance Report

No benchmark figures are fabricated. All Windows runtime metrics are marked `NOT TESTED` because this execution environment is Linux without the .NET 10 SDK, Windows desktop stack, or WebView2 Evergreen Runtime.

| Metric | Status | Measured Value | Target / Verification Action |
| --- | --- | --- | --- |
| Cold startup time | `NOT TESTED` | — | Measure on Windows 10/11 Release build |
| Warm startup time | `NOT TESTED` | — | Measure on Windows 10/11 Release build |
| Idle memory after startup | `NOT TESTED` | — | Measure after `aqua://home` loads |
| Memory with 5 / 10 tabs | `NOT TESTED` | — | Measure multi-tab WebView2 footprint |
| Idle CPU / Navigation CPU | `NOT TESTED` | — | Profile with Windows Task Manager / PerfView |
| Filter evaluation latency | `NOT TESTED` | — | Run `Aqua.Browser.Core.Tests` benchmark on target hardware |
| Filter list load & update time | `NOT TESTED` | — | Measure EasyList + EasyPrivacy refresh |
| SQLite query latency | `NOT TESTED` | — | Measure with populated history/bookmarks DB |
| Reader Mode extraction time | `NOT TESTED` | — | Pure in-memory regex extraction; profile on large (>500 KB) pages |

## Architectural Performance Safeguards Present in Code
- SQLite runs in WAL mode (`PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL;`).
- Filter list updates run asynchronously in the background (once daily) with atomic file replacement.
- `NewTab/newtab.html` uses pre-rendered static compressed wallpapers (`aqua-bg.jpg`, `aqua-bg-dark.jpg`) instead of heavy SVG Gaussian blur filters.
- `ReaderPanel` renders strictly on demand only when the user triggers Reader Mode.

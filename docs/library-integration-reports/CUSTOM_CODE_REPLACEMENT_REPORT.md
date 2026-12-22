# Custom Code Replacement Report

| Area | Replaced by | Status |
| --- | --- | --- |
| Ads network matching + site-specific cosmetics | `brave/adblock-rust` 0.14.0 through `native/aqua-adblock-ffi` | `PASS` on Linux x64; Windows DLL built by CI (`BLOCKED` in this run) |
| Reader Mode HTML parsing | `AngleSharp` **1.11.3** (MIT) in `ArticleExtractor` | `PASS` — all three extractor tests pass, including Arabic RTL and the honest non-article failure |
| SQLite persistence | `Microsoft.Data.Sqlite` 10.0.16 | already a library |
| DI / hosting / logging | `Microsoft.Extensions.*` 10.0.16 | already a library |
| MVVM + tests | `CommunityToolkit.Mvvm` 8.4.2, xUnit 2.9.3 | already libraries |

## What is deliberately kept
1. The managed `AdblockEngine` (`Shield/Engine/*`) stays as the **fallback** when the native DLL is absent, and it
   still supplies generic class/id cosmetic selectors. Removing it would mean Aqua silently loses ad blocking on a
   machine where the native library failed to load, which is worse than keeping a smaller engine.
2. `FilterListUpdater` (HTTPS fetch, validation, atomic replace, last-known-good) — app-specific orchestration.
3. `RedirectClassifier`, `DownloadManager`, `PermissionService`, `BrowserTab`/`TabsSession` — app-specific.

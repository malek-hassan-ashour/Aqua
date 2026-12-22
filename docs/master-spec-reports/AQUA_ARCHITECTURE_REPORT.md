# Aqua Browser — Architecture Report

## 1. Solution Structure & Target Stack
- **Primary Stack:** C# / WPF / WebView2 on `.NET 10` (`net10.0-windows10.0.19041.0` for Desktop, with `EnableWindowsTargeting=true`).
- **Solution File:** `Aqua.slnx`
- **Version:** `1.0.0` (`Directory.Build.props`).
- **CI/CD Workflows:** `.github/workflows/ci.yml` — preserved unchanged.

## 2. Project Boundaries
| Project | Responsibility | Key Types |
| --- | --- | --- |
| `Aqua.Browser.Core` | Pure domain logic with zero Windows/UI dependencies | `AdblockEngine`, `FilterRuleParser`, `NetworkFilterRule`, `CosmeticFilterRule`, `RedirectClassifier`, `HostsListParser`, `UrlNormalizer`, `UrlSafety`, `SearchProviders`, `AtomicFile`, `ITranslationProvider`, `ArticleExtractor` (Reader Mode) |
| `Aqua.Browser.Infrastructure` | App paths, rolling file logging, URL redaction | `AppPaths`, `LoggingSetup`, `RollingFileLoggerProvider`, `UrlRedactor` |
| `Aqua.Browser.Services` | Persistence, settings, filter list updates, translation provider | `AppDatabase`, `SchemaMigrations`, `BookmarkService` (incl. Netscape HTML Export/Import), `HistoryService`, `DownloadStore`, `AppSettings`, `SettingsStore`, `SiteExceptionService`, `FilterListUpdater`, `ShieldRuntime`, `LibreTranslateProvider` |
| `Aqua.Browser.Desktop` | WPF shell, MVVM views, WebView2 hosting, permissions, downloads, Reader Mode UI | `MainWindow`, `BrowserTab`, `TabsSession`, `ShieldIntegration`, `DownloadManager`, `PermissionService`, `PrivacyService`, `TranslationService`, `ThemeService`, `FaviconService`, `ExternalProtocolService`, `ReaderPanel`, `HistoryPanel`, `DownloadsPanel`, `SettingsPanel`, `TranslateResultPanel` |
| `Aqua.Browser.Core.Tests` | xUnit tests for Core engine & Reader Mode | `AdblockEngineTests`, `RedirectClassifierTests`, `UrlNormalizerTests`, `ArticleExtractorTests` |
| `Aqua.Browser.Services.Tests` | xUnit tests for persistence, Shield runtime, translation | `SqliteTests`, `ShieldRuntimeTests`, `TranslationProviderTests`, `SettingsStoreTests`, `BookmarkExportImportTests` |

## 3. Protection & Privacy Boundaries
- **Default Protection Mode:** Aqua Shield **Balanced** (opt-in **Strict**).
- **Network Filtering:** Managed C# `AdblockEngine` + `FilterRuleParser` hooked into WebView2 resource interception (`ShieldIntegration`), backed by built-in rules plus daily HTTPS updates from EasyList and EasyPrivacy with atomic last-known-good fallback.
- **Native Rust Interop:** Brave `adblock-rust` is **not** linked as a native binary in this build; the managed rule engine handles compatible rule subsets and reports actual loaded/rejected counts without fabricating native-engine coverage.
- **Reader Mode (`ArticleExtractor`):** Strictly local/offline HTML extraction inside memory. Zero page content is sent to any external server. Supports Arabic RTL and English LTR automatically.
- **Translation (`LibreTranslateProvider`):** Opt-in online translation of selected text only. No API key is bundled in source code.

## 4. Data Storage & Migrations
- **Engine:** SQLite via `Microsoft.Data.Sqlite` (`10.0.16`) with WAL mode, `PRAGMA foreign_keys = ON`, parameterized queries, and versioned `SchemaMigrations`.
- **Entities:** History, bookmarks (with folder hierarchy + Netscape HTML export/import), download records, settings, site exceptions.
- **WebView2 Cache:** Stored separately in `%LOCALAPPDATA%\AquaBrowser`, never inside SQLite.

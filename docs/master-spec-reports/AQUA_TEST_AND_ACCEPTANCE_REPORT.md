# Aqua Browser — Test & Acceptance Report

Date: `2026-12-22`
Environment: **Linux sandbox without .NET SDK (`dotnet not installed`) and without Windows / WebView2 Evergreen Runtime.**

Status legend: `PASS` / `FAIL` / `NOT TESTED` / `BLOCKED`.

## 1. Automated Verification Status
| Check | Status | Evidence / Notes |
| --- | --- | --- |
| XML well-formedness (`MainWindow.xaml`, `ReaderPanel.xaml`, `Light.xaml`, `Dark.xaml`, `Tokens.xaml`, `Icons.xaml`, `Strings.en.xaml`, `Strings.ar.xaml`) | `PASS` | Verified with Python `xml.etree.ElementTree` |
| StaticResource key integrity & Light/Dark parity | `PASS` | Zero missing keys; identical keys in `Light.xaml` and `Dark.xaml` |
| `Click` handler wiring (`MainWindow.xaml` ↔ `MainWindow.xaml.cs`) | `PASS` | All click handlers verified present |
| Archive packaging & integrity (`testzip`) | `PASS` | Zip verified with Python `zipfile.testzip()` |
| `dotnet build` (Debug & Release) | `BLOCKED` | `dotnet` SDK is not installed in this Linux sandbox |
| Prior baseline build & unit tests (83/83 reported in `docs/FINAL_DELIVERY_REPORT.md`) | `NOT TESTED` (in current session) | Historical report only; must be re-run on a machine with .NET 10 SDK |
| New `ArticleExtractorTests` (3 unit tests) | `BLOCKED` | Created in `tests/Aqua.Browser.Core.Tests/ArticleExtractorTests.cs`; requires `dotnet test` |
| New `BookmarkExportImportTests` (1 round-trip test) | `BLOCKED` | Created in `tests/Aqua.Browser.Services.Tests/BookmarkExportImportTests.cs`; requires `dotnet test` |

## 2. Feature Matrix vs. Master Specification
| Feature | Classification | Notes |
| --- | --- | --- |
| Tabs, Navigation, Omnibox, `aqua://home` | `WORKING` (source verified) / `NOT TESTED` (Windows runtime) | Redesigned shell matches reference image; `StatusStrip` collapses on home page |
| History & Bookmarks + Netscape HTML Export/Import | `WORKING` (source verified) / `NOT TESTED` (Windows runtime) | Export/Import added in `BookmarkService.cs`; rejects `javascript:`/`vbscript:`/`data:` |
| Aqua Shield (Balanced/Strict, EasyList/EasyPrivacy, Redirects, Popups, Cosmetic) | `PARTIAL` (managed C# engine, not Rust native interop) | Works offline via `builtin.txt`; Brave `adblock-rust` native DLL is not bundled |
| Site Permissions & Clear Browsing Data | `WORKING` (source verified) / `NOT TESTED` (Windows runtime) | `PermissionService`, `PermissionPromptWindow`, `PrivacyService`, `SettingsPanel` |
| Download Manager | `WORKING` (source verified) / `NOT TESTED` (Windows runtime) | `DownloadManager` + `DownloadStore` + `DownloadsPanel` |
| Online Translation (Selection) | `WORKING` (source verified) / `NOT TESTED` (Windows runtime) | `LibreTranslateProvider` + `TranslationService` + `TranslateResultPanel` |
| Reader Mode (Offline Extraction, RTL/LTR) | `WORKING` (source verified) / `NOT TESTED` (Windows runtime) | Implemented via `ArticleExtractor.cs` + `ReaderPanel.xaml` + `Ctrl+Alt+R` |
| Anti-Fingerprinting (Brave-level randomization) | `BLOCKED` | Intentionally not claimed; WebView2 does not safely expose full Brave-style defenses |
| Windows 10 / 11 Manual Acceptance & Release Signing | `NOT TESTED` | Must be executed on Windows 10/11 with WebView2 Runtime |

## 3. Preserved Project Settings Confirmation
- Application name & identity: **Unchanged** (`Aqua`, `Aqua.Browser.Desktop`)
- Version: **`1.0.0`** (`Directory.Build.props`)
- Signing / certificates: **Unchanged**
- GitHub Actions (`.github/workflows/ci.yml`): **Unchanged**
- Target engine: **Unchanged** (Microsoft Edge WebView2)

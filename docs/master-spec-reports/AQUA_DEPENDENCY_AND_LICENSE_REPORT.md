# Aqua Browser — Dependency & License Report

All package versions below are pinned in `Directory.Packages.props` and preserved unchanged. No new NuGet packages were added in this pass (Reader Mode `ArticleExtractor` and Netscape HTML bookmark export/import use pure .NET BCL APIs).

## 1. Runtime & Application Dependencies
| Package | Pinned Version | Purpose |
| --- | --- | --- |
| `Microsoft.Web.WebView2` | `1.0.4402.50` | Embedded Chromium-based browser engine, navigation, downloads, permissions, web messaging |
| `CommunityToolkit.Mvvm` | `8.4.2` | MVVM observable models and commands |
| `Microsoft.Extensions.Hosting` | `10.0.16` | Application lifecycle & composition root |
| `Microsoft.Extensions.DependencyInjection` | `10.0.16` | Dependency injection container |
| `Microsoft.Extensions.Logging` | `10.0.16` | Structured logging abstractions |
| `Microsoft.Extensions.Http` | `10.0.16` | Managed HTTP client factory for filter-list updates and opt-in translation |
| `Microsoft.Data.Sqlite` | `10.0.16` | Local SQLite database access |

## 2. Test-Only Dependencies (Not Shipped in Production)
| Package | Pinned Version | Purpose |
| --- | --- | --- |
| `xunit` | `2.9.3` | Unit testing framework |
| `xunit.runner.visualstudio` | `4.0.2` | xUnit test runner |
| `Microsoft.NET.Test.Sdk` | `18.13.0` | .NET test host |

## 3. External Filter Lists & Services
- **Built-in Starter List:** `src/Aqua.Browser.Desktop/Resources/filters/builtin.txt` (offline-safe).
- **EasyList & EasyPrivacy:** Configured via official HTTPS sources in `FilterListUpdater` (daily refresh with atomic fallback).
- **Translation:** `LibreTranslateProvider` (user-configurable endpoint and optional user-supplied API key; zero embedded keys or paid mandatory services).

## 4. License & Attribution Files
- `LICENSE`
- `THIRD_PARTY_NOTICES.md`
- `docs/DEPENDENCY_CATALOG.md`
- `docs/DEPENDENCY_LICENSE_AUDIT.md`

## 5. Secrets & Telemetry Check
- **Embedded API Keys / Secrets:** None.
- **Telemetry / Analytics / Ads / Cloud Sync:** None.

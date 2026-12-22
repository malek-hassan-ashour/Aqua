# Open-Source Dependency Inventory

Categorized strictly per Section 3 of the integration specification.

## A. Open-Source Libraries (Pinned in `Directory.Packages.props` / `Cargo.toml`)
| Library | Identity | Version | License | Purpose in Aqua | Status |
| --- | --- | --- | --- | --- | --- |
| `CommunityToolkit.Mvvm` | NuGet | `8.4.2` | MIT | MVVM observables & commands | Already integrated |
| `Microsoft.Data.Sqlite` | NuGet | `10.0.16` | MIT | .NET SQLite provider (WAL mode) | Already integrated |
| `Microsoft.Extensions.DependencyInjection` | NuGet | `10.0.16` | MIT | Dependency injection container | Already integrated |
| `Microsoft.Extensions.Hosting` | NuGet | `10.0.16` | MIT | App lifecycle & hosting | Already integrated |
| `Microsoft.Extensions.Logging` | NuGet | `10.0.16` | MIT | Structured logging abstractions | Already integrated |
| `Microsoft.Extensions.Http` | NuGet | `10.0.16` | MIT | Managed HTTP client factory | Already integrated |
| `xunit` / `xunit.runner.visualstudio` / `Microsoft.NET.Test.Sdk` | NuGet (test-only) | `2.9.3` / `4.0.2` / `18.13.0` | Apache-2.0 / MIT | Automated unit testing | Already integrated |
| **`brave/adblock-rust` (`adblock` crate)** | crates.io (`native/aqua-adblock-ffi/Cargo.toml`) | **0.14.0** (`Cargo.lock` pins the resolved tree) | MPL-2.0 | Native network & cosmetic ad-blocking engine | **Integrated**: Linux x64 build + interop tests `PASS`; Windows DLL built by CI (`BLOCKED` in the Linux run) |
| **`serde_json`** | crates.io (`native/aqua-adblock-ffi/Cargo.toml`) | **1.0.157** | MIT OR Apache-2.0 | Serialize cosmetic resources across C ABI | `PASS` |
| `AngleSharp` | NuGet (`Directory.Packages.props`) | **1.11.3** | MIT | HTML5 parser for Reader Mode | **Installed and used by `ArticleExtractor`; tests `PASS`** |

## B. Filter-List Data Files (DATA, Not Libraries)
- `Resources/filters/builtin.txt` (offline starter rules)
- EasyList (`https://easylist.to/`) — fetched via HTTPS by `FilterListUpdater`
- EasyPrivacy (`https://github.com/easylist/easylist`) — fetched via HTTPS by `FilterListUpdater`

## C. Online Services (External APIs, Not Open-Source Libraries)
- **LibreTranslate** (`LibreTranslateProvider.cs`): User-configurable optional endpoint for selected-text translation. No API key bundled; availability depends on chosen server.

## D. Microsoft Platform Components (Not Open-Source Libraries)
- `Microsoft.Web.WebView2` (`1.0.4402.50`) SDK & Microsoft Edge WebView2 Evergreen Runtime — preserved as Aqua's browser engine.
- SQLite native engine (public domain) bundled transitively by `Microsoft.Data.Sqlite`.

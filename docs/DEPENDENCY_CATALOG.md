# Dependency catalog (all versions pinned in Directory.Packages.props)

| Package | Version | License | Role | Windows 10/11 | Verified |
| --- | --- | --- | --- | --- | --- |
| Microsoft.Web.WebView2 | 1.0.4402.50 | MIT (SDK) | browser engine (WPF control + Core) | supported platforms per Microsoft docs | API surface verified by reflection against the exact assembly in this environment |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | ObservableObject/commands | yes | build + tests |
| Microsoft.Extensions.Hosting | 10.0.16 | MIT | Generic Host, DI | yes | build |
| Microsoft.Extensions.Logging (+Abstractions) | 10.0.16 | MIT | logging | yes | build |
| Microsoft.Extensions.DependencyInjection | 10.0.16 | MIT | container | yes | build |
| Microsoft.Extensions.Http | 10.0.16 | MIT | IHttpClientFactory, named clients | yes | build |
| Microsoft.Data.Sqlite | 10.0.16 | Apache-2.0 | local DB | yes | 30 tests incl. SQLite |
| xunit / xunit.runner.visualstudio / Microsoft.NET.Test.Sdk | 2.9.3 / 4.0.2 / 18.13.0 | Apache-2.0 / MIT | tests | n/a | 83 tests pass |

Transitives of note: e_sqlite3 (SQLitePCLRaw bundle, Public Domain core) — native, x64 supported.
Rejected candidates recorded in ADR-0002 (Brave adblock-rust) and ADR-0006 (SDK implicit usings).

Runtime (not a NuGet dependency): Microsoft Edge WebView2 Evergreen Runtime — must be present on the machine; detected at startup.

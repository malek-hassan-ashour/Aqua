# Building Aqua

## Prerequisites
- .NET 10 SDK (tested with 10.0.405)
- To **run**: Windows 10 or 11 with the Microsoft Edge WebView2 Evergreen Runtime
- To **compile only**: any OS — the WPF project sets `EnableWindowsTargeting=true`

## Build
```bash
dotnet restore Aqua.slnx
dotnet build Aqua.slnx -c Debug
dotnet build Aqua.slnx -c Release
```

Output: `src/Aqua.Browser.Desktop/bin/Release/net10.0-windows10.0.19041.0/Aqua.exe`
(contains `Aqua.exe`, `NewTab/`, `Resources/filters/builtin.txt`, dependencies)

## Tests
```bash
dotnet test Aqua.slnx
```
83 tests (Aqua.Browser.Core.Tests: 53, Aqua.Browser.Services.Tests: 30).

## Publishing (self-contained, Windows x64 — run on Windows)
```powershell
dotnet publish src/Aqua.Browser.Desktop -c Release -r win-x64 --self-contained true
```
Note: a self-contained .NET publish does **not** embed the WebView2 Runtime; it is still required on the machine (Evergreen) — see INSTALLATION.md.

## Repo layout
```
Aqua.slnx                        solution (Core, Infrastructure, Services, Desktop + 2 test projects)
Directory.Build.props            shared build settings (nullable, central packages)
Directory.Packages.props         pinned package versions
src/Aqua.Browser.Core/           engine-agnostic logic (shield engine, URL/scheme policy, translation contract)
src/Aqua.Browser.Services/       data + settings + shield runtime (SQLite, filter updates, providers)
src/Aqua.Browser.Infrastructure/ logging + paths
src/Aqua.Browser.Desktop/        WPF app (shell, tabs, services bridging WebView2)
tests/                           xUnit test projects
docs/                            engineering documentation
```

# Aqua UI Test Report

## Automated environment
- Linux host.
- .NET SDK: 11.0.101.
- A local .NET 10.0.405 SDK/runtime was installed for validation.
- `dotnet test Aqua.slnx --nologo`: 83 tests passed (53 core + 30 services).
- Debug build: succeeded with 0 warnings and 0 errors.
- Release build: succeeded with 0 errors; one existing xUnit analyzer warning in `SettingsStoreTests.cs`.
- Windows WPF/WebView2 UI checks cannot run in this environment.

## Required Windows matrix
To be marked passed, run on Windows 10 and Windows 11:
- Light/Dark main window.
- Expanded/collapsed sidebar.
- Tabs, New Tab, History, Downloads, Settings.
- English and Arabic switches with restart.
- Arabic RTL and technical-LTR address fields.
- Navigation, bookmark, download, and Aqua Shield regressions.

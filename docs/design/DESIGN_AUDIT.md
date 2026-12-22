# Aqua Design Audit

## Repository state
- The application is a .NET 10 WPF / WebView2 browser targeting Windows 10 and Windows 11.
- Main implementation: `src/Aqua.Browser.Desktop`.
- Browser services are separated into Core, Services, and Infrastructure projects.
- Core behavior includes tab hosting, WebView2, history, bookmarks, downloads, Aqua Shield, translation, privacy, and persisted settings.

## Initial concrete defects
1. The interface had extensive English-only strings in XAML and code-behind; there was no resource-dictionary localization system or live language update.
2. The settings model persisted `UiLanguage`, but the UI only switched `FlowDirection` and did not detect Windows display language or persist explicit user choice.
3. The title bar, sidebar, tabs, and panels existed, but many tooltips and status messages were hard-coded and RTL fallback was incomplete.
4. Light and dark theme dictionaries existed, but theme resources were not fully coordinated with the panel and dialog styles.
5. Address-bar text inherited the window direction; URLs need an explicit LTR flow.
6. Several feature panels used dynamic code-created controls and hard-coded English labels, empty states, confirmations, and download states.
7. Overlay panels hide the WebView2 host, which is an appropriate local workaround for WPF/WebView2 airspace constraints.

## Existing assets and controls
- Aqua drop/wave logo is implemented in XAML.
- Existing vertical collapsible sidebar, vertical tabs, title-bar controls, and status strip are real and connected to `TabsSession`.
- Existing feature overlays: History, Downloads, Settings, and Translation.
- Existing themes: `Themes/Light.xaml`, `Themes/Dark.xaml`, `Themes/Tokens.xaml`, and `Themes/Panels.xaml`.

## Baseline validation
- `dotnet test Aqua.slnx --nologo` restored all projects successfully, but test execution aborted because this Linux host only has Microsoft.NETCore.App 11.0.1 while the solution targets .NET 10.
- WPF projects target `net10.0-windows10.0.19041.0` and can only be exercised fully on Windows.

## Core files not rewritten
- `MainWindow.xaml.cs` tab/WebView2 hosting behavior.
- `Browsing/BrowserTab.cs`
- `Browsing/TabsSession.cs`
- Core navigation, Shield, download, history, bookmark, and translation services.

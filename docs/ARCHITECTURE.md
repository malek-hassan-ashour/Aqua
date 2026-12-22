# Architecture

```
Aqua.Browser.Desktop (WPF, net10.0-windows, EnableWindowsTargeting)
 ├─ App.xaml / AppBootstrapper / AquaHostBuilder   Generic Host + DI + runtime check
 ├─ MainWindow.xaml(.cs)                            shell: sidebar, address bar, tabs, overlays, shortcuts
 ├─ Browsing/BrowserTab.cs                          per-tab WebView2: events -> shield/history/downloads/permissions
 ├─ Browsing/TabsSession.cs                        tab collection, active tab, session restore
 ├─ Services/*                                     DownloadManager (WebView2 download engine), Theme,
 │                                                  Translation, Privacy, Permissions, Favicons, ExternalProtocol
 ├─ Shield/ShieldIntegration.cs                    bridge: WebView2 events <-> ShieldRuntime
 ├─ Views/*Panel.xaml(.cs)                          overlay panels (History, Downloads, Settings, Translate)
 └─ Themes/{Tokens,Light,Dark,Icons,Panels}.xaml   design system from the approved reference

Aqua.Browser.Services
 ├─ Data/{AppDatabase,SchemaMigrations,HistoryService,BookmarkService,DownloadStore}   SQLite (Microsoft.Data.Sqlite)
 ├─ Settings/{SettingsStore,AppSettings,SiteExceptionService}
 ├─ Shield/{ShieldRuntime,FilterListUpdater}      engine compile/reload, profile application, counters
 └─ Translation/LibreTranslateProvider            ITranslationProvider implementation

Aqua.Browser.Core (no UI, no WebView2 dependency)
 ├─ Shield/Engine/{AdblockEngine,FilterRuleParser,NetworkFilterRule,CosmeticFilterRule}   filter matching
 ├─ Shield/Policy/RedirectClassifier             multi-signal navigation verdicts
 ├─ Shield/Threat/HostsListParser                hosts-format threat lists
 ├─ Browsing/{UrlNormalizer,UrlSafety,SearchProviders}
 └─ Translation/ITranslationProvider             provider contract

Aqua.Browser.Infrastructure
 └─ IO/AppPaths, Logging/{RollingFileLoggerProvider,UrlRedactor,LoggingSetup}
```

## Key decisions
- MVVM where observable state matters (CommunityToolkit.Mvvm `ObservableObject` for tabs/session); direct code-behind for the shell (single-window app, no framework bloat).
- One airspace-safe host: all WebViews are children of `PART_TabHost`; visibility switches on tab change. Overlay panels swap `PART_TabHost` ↔ `PART_OverlayHost` so WPF content is never rendered *under* the native WebView2 (airspace limitation).
- New Tab is an HTML page (`NewTab/newtab.html`) served from a virtual host `aqua.internal` mapped to the app output folder; it talks to the shell via `postMessage` ("navigate|…", "search|…") and receives theme changes via `PostWebMessageAsJson`.
- The shield engine is pure C# (AdblockEngine) — a deliberate dependency-light alternative to native adblock-rust bindings (see ADR-0002).
- Desktop compiles on Linux via `EnableWindowsTargeting` so the whole solution builds in CI anywhere; running still requires Windows.

# Remaining Custom Code Report

The following Aqua-specific code remains intentionally because no general-purpose library owns app-specific orchestration:

1. **WebView2 Hosting & Airspace Management** (`BrowserTab.cs`, `TabsSession.cs`, `MainWindow.xaml.cs`): Aqua-specific tab lifecycle and overlay panel switching.
2. **Filter-List Update Coordinator** (`FilterListUpdater.cs`): Aqua-specific HTTPS fetch, validation, atomic replacement, and last-known-good rollback.
3. **Redirect Decision Policy** (`RedirectClassifier.cs`): Conservative app-level policy distinguishing ad redirects from user-initiated navigations/downloads.
4. **Download & Permission UX** (`DownloadManager.cs`, `PermissionService.cs`, `PermissionPromptWindow.xaml`): Binding WebView2 events to Aqua's UI and SQLite storage.
5. **Fallback managed Shield** (`AdblockEngine.cs`): retained as the fallback used only when the native library is absent, and as the source of generic class/id cosmetic selectors that brave/adblock-rust resolves from the live DOM. `ArticleExtractor` is no longer custom: it now runs on AngleSharp 1.11.3.

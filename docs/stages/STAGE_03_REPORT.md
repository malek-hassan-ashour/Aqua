# Stage 03 — Browser core and WebView2 engine

**Work done this session**
- Fixed every hallucinated WebView2 API in `BrowserTab` after verifying the pinned SDK surface by reflection (`aqua/diag`):
  - `CoreWebView2CreationProperties` is in `Microsoft.Web.WebView2.Wpf` (not `.Core`);
  - `DefaultBackgroundColor` is `System.Drawing.Color`;
  - `IsDefaultDownloadDialogOpen` is read-only → removed; the default dialog is suppressed via `Handled=true` in `DownloadStarting`;
  - `SetVirtualHostNameToFolderMapping` (synchronous, this SDK version) for the `aqua.internal` New Tab host;
  - `PermissionRequested` → `e.State`; `WebMessageReceived` → `TryGetWebMessageAsString()` (no out-arg);
  - enum members corrected (`Websocket`, no `SubDocument`/`Sensors`/`Midi` members in 1.0.4402.50);
  - `GoBack/GoForward/Reload/Stop` return void; no `WebView2.Close()` on the WPF control (Dispose suffices).
- Navigation policy wiring (scheme safety, external protocols, redirect classification) was already written and now actually compiles and runs the intended paths.

**Tests**: build + suite pass; API surface verified against the real SDK assembly (reflection dump recorded).

**Gate**: PASS (compile-level). Live browsing test on Windows pending.

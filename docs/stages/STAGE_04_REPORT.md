# Stage 04 — Tabs, navigation experience, New Tab

**Work done this session**
- Wrote the missing **`NewTab/newtab.html`** (Aqua-styled search + tiles, `postMessage` protocol "navigate|"/"search|", theme message listener, favicon link) and verified it parses cleanly; virtual-host mapping now finds a real folder.
- Completed the tab layer in `MainWindow.xaml.cs`: tab attach (WebView into host + init + theme push), visibility switching, per-tab property sync (title/address/loading), close/switch via `TabsSession`, tab templates bound to `BrowserTab` VMs.
- Session restore persists non-private tab URLs; a private tab is never restored.
- Keyboard: Ctrl+T new tab, Ctrl+Shift+N private, Ctrl+W close, Ctrl+L focus address.

**Tests**: build + suite pass.

**Gate**: PASS structurally; multi-tab runtime behavior to be confirmed on Windows.

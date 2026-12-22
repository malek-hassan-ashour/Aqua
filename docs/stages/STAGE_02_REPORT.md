# Stage 02 — Aqua design system and UI shell

**Objective**: real Aqua visual identity and reusable shell.

**Work done this session**
- Completed the shell by writing the missing **`MainWindow.xaml.cs`** (~500 lines): DI constructor, `ActiveTitle` DependencyProperty, window chrome handlers, address bar (resolve via `UrlNormalizer`, https lock icon, focus surface switch), sidebar collapse to icon rail (settings-persisted), shield badge with real session counters, status strip, keyboard shortcuts (Ctrl+T/Shift+N/W/L/R/D, Ctrl+H/J, Alt+Left/Right, Esc).
- Added the missing **`Themes/Panels.xaml`** (shared panel styles) and merged it in `App.xaml`.
- Created **`Views/OverlayPanelBase` + HistoryPanel, DownloadsPanel, SettingsPanel ("Protection and Settings"), TranslateResultPanel** as real overlay panels; airspace handled by swapping `PART_TabHost` ↔ `PART_OverlayHost` (never rendering WPF content under the native WebView).
- The theme dictionaries (Tokens/Light/Dark/Icons) measured from the approved reference PDF were already present and now compile and are referenced correctly.
- `ThemeService` swaps Light/Dark dictionaries, persists the choice, applies RTL when UI language is Arabic, and pushes the theme into every New Tab page.

**Tests**: build + full test suite (unchanged) pass; XAML compiles to BAML.

**Gate**: PASS structurally; visual review on Windows pending (limitation as above).

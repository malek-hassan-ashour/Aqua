# Changelog

## 1.0.0 (2026-12-21)
- First public release of Aqua Browser for Windows 10/11, version 1.0.0.
- Arabic and English UI: the interface strings now come from `Strings.en.xaml` and `Strings.ar.xaml` resource dictionaries instead of hard-coded text in the shell and the panels.
- A language picker in Settings switches the UI at runtime; `ThemeService` swaps the dictionary and the flow direction, so Arabic lays out right-to-left and English left-to-right, with the address field kept left-to-right.
- On first launch Aqua follows the Windows display language, and the language the user picks is remembered.
- New documents in `docs/design`: design system, design audit and decisions, implementation plan, UI test report, localization completeness report and the Arabic localization glossary.
- README package table corrected: every package needs the Microsoft Edge WebView2 Evergreen Runtime, and the framework-dependent zip also needs the .NET 10 Desktop Runtime.
- Windows CI builds the solution in Release on `windows-latest` and runs the test suite: 93 of 93 pass.
- Three packages: a single-file `Aqua.exe` (self-contained), a self-contained zip, and a small framework-dependent zip for machines that already have the .NET 10 Desktop Runtime.
- Known limitation, unchanged from the initial baseline: the app has not been run interactively on Windows yet. The build and the unit tests are verified; interactive behaviour is not.

### Initial baseline
- Full product shell (sidebar/tabs/address bar/status), multi-tab WebView2 browsing, history/bookmarks/downloads on SQLite, New Tab page, Aqua Shield (ad blocking, tracker protection, redirect/pop-up guard, cosmetic filtering), online translation (selection, LibreTranslate-compatible), privacy controls, permission prompts, session restore, light/dark themes, RTL support for Arabic UI.
- Known limitation: not yet run on Windows in the build environment (compile + tests only).

# Localization Completeness Report

## Implemented
- English and Arabic resource dictionaries.
- Live language swapping through `ThemeService.SetUiLanguage`.
- First-launch Windows UI-culture detection for Arabic versus English.
- Persisted explicit language preference in `AppSettings.UiLanguageExplicit`.
- Main-window RTL/LTR root FlowDirection updates.
- Explicit LTR FlowDirection for the address/search field.
- Language selector in the real Settings overlay.

## Remaining inventory
Code-behind status messages and confirmation dialogs are not all routed through resource dictionaries. A follow-up completion pass is required for every dynamic string. No English-only state should be considered complete until that pass is verified on Windows.

# Aqua Browser 1.0.0 — Release Notes

## Highlights
- **Refreshed Aqua Glass UI:** Frosted ice-blue window chrome, glowing active sidebar navigation pill, floating rounded omnibox, seamless full-bleed `aqua://home` canvas with liquid-glass wave wallpapers for Light and Dark themes, and the glossy 3D Aqua `A` logo.
- **Offline Reader Mode (New):** Click the book icon in the address bar (or press `Ctrl+Alt+R`) to extract articles locally in memory with automatic Arabic RTL / English LTR direction, adjustable text size (`A-` / `A+`), and copy-to-clipboard support. No page content is sent to any external service.
- **Bookmarks Export & Import (New):** `BookmarkService` now supports standard Netscape Bookmark HTML export and import with folder preservation, duplicate suppression, and rejection of unsafe URL schemes.
- **Aqua Shield (Balanced & Strict):** Built-in offline starter rules plus daily HTTPS updates from EasyList and EasyPrivacy with atomic last-known-good rollback, conservative popup/redirect protection, per-site exceptions, and transparent counters.
- **Privacy & Productivity:** Local SQLite persistence (WAL mode), site permission prompts, clear browsing data controls, Download Manager, and opt-in online selection translation via LibreTranslate-compatible endpoints (no bundled API keys).

## Requirements
- Windows 10 or Windows 11
- Microsoft Edge WebView2 Evergreen Runtime
- .NET 10 SDK (for building from source; see `BUILDING.md`)

## Verification Note
See `docs/master-spec-reports/AQUA_TEST_AND_ACCEPTANCE_REPORT.md` and `AQUA_KNOWN_LIMITATIONS.md` for full status. Do not ship until `dotnet build -c Release`, `dotnet test`, and Windows 10/11 manual QA pass on a Windows environment.

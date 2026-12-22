# Product requirements (implemented scope)

Product: Aqua — Windows 10/11 browser, WPF + WebView2, water/glass identity, vertical sidebar shell, no accounts, no telemetry.

1. **Browsing** — multi-tab, address bar (URL or search), back/forward/reload/home, private tabs, session restore (opt-in), favicon+title sync.
2. **Aqua Shield (on by default, Balanced)** —
   - ad blocking via EasyList + built-in list;
   - tracker protection via EasyPrivacy (Strict: also first-party tracker scripts, explicitly warned);
   - redirect/pop-up guard: multi-signal verdict engine over WebView2 `NavigationStarting` / `NewWindowRequested` (user-gesture, ad/tracker/threat reputation, redirect chains, new-window context); video-page clicks keep the original page;
   - cosmetic filtering via sanitized selector injection;
   - per-site exceptions; real counters only.
3. **History / bookmarks / downloads** — SQLite, search, delete/clear; downloads real (pause/resume/cancel through WebView2 `DownloadOperation`), destination choice, deduplicated filenames.
4. **Online translation** — user-triggered, selection-only, LibreTranslate-compatible endpoint + optional user key (stored locally), language list probe, provider disclosure.
5. **Privacy & permissions** — clear history/download records/grants/cookies+cache; explicit origin-aware prompts (camera/mic/location/notifications/clipboard/autoplay) with remember; private tabs isolated profile.
6. **Threat protection (opt-in)** — hosts-format list, warning interstitial, no real-time claims.
7. **Identity** — Light/Dark themes, RTL when UI language is Arabic, custom New Tab, app icon from the user-provided "الثورة المنفردة" artwork.

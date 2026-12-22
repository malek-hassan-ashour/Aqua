# Privacy

- No account, no sign-in, no telemetry, no advertising SDK, no cloud backend.
- All browsing data (history, bookmarks, downloads, settings, favicons, WebView2 profile data) stays in `%LOCALAPPDATA%\AquaBrowser`.
- Private tabs (`Ctrl+Shift+N`) use an isolated WebView2 profile and never record history/bookmarks/session state.
- Remote requests the browser itself makes:
  - navigation you request (to the sites you visit);
  - the New Tab search (to the selected search engine);
  - favicon fetch from the site origin (no third-party icon service);
  - Aqua Shield filter-list updates (EasyList / EasyPrivacy official sources, once a day, last-known-good fallback);
  - translation — **only the selected text**, only when you click Translate, to the provider you configured (default endpoint libretranslate.com). The provider is disclosed in the UI.
- Logs redact URLs (host only) by default.

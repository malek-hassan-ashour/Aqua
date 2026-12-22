# Aqua Browser — Known Limitations

1. **Linux Build Sandbox Constraints:** This update was authored and structurally validated on Linux without `dotnet` SDK or Windows. Before releasing to end users, run `dotnet build -c Release` and `dotnet test` on Windows 10/11 with .NET 10 SDK and WebView2 Evergreen Runtime.
2. **Managed Filter Engine vs. Native `adblock-rust`:** Aqua Shield uses a managed C# rule engine (`AdblockEngine` + `FilterRuleParser`) rather than linking native `adblock-rust` binaries. Complex uBlock Origin extended syntax and procedural cosmetic rules are not fully supported.
3. **WebView2 Request & Redirect Signals:** WebView2 does not expose every low-level Chromium extension API (exact redirect-chain internals or all gesture tokens). Redirect and popup protection therefore remains intentionally conservative to avoid breaking legitimate video playback and downloads.
4. **Anti-Fingerprinting:** Full Brave-style randomized fingerprint defenses are not implemented or claimed, because inconsistent spoofing inside WebView2 can break websites or increase uniqueness.
5. **Reader Mode Extraction:** `ArticleExtractor` uses semantic HTML heuristics (`<article>`, `<main>`, `<body>`) with zero external dependencies. JavaScript-heavy single-page apps or unusual non-semantic layouts may return the honest "Reader Mode unavailable" fallback.
6. **Online Translation Availability:** `LibreTranslateProvider` depends on user-configured endpoints. Public LibreTranslate instances may enforce rate limits or require an API key supplied by the user.
7. **Windows 10/11 Runtime & Code Signing:** Runtime QA across Windows 10/11 and production code-signing verification have not been performed in this sandbox.

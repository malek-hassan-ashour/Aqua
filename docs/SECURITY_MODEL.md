# Security model

- **URL intake**: `UrlSafety.Classify` splits schemes into Safe / ExternalProtocol / Dangerous. Dangerous schemes never navigate. External protocols go through a Yes/No confirmation (`ExternalProtocolService`), distinguishing user-initiated clicks from script-initiated opens.
- **Main-frame navigation**: `BrowserTab.OnNavigationStarting` → `RedirectClassifier` multi-signal verdict (Allow / BlockAndStay / BlockNewWindow / WarnUser). Threat verdicts render an interstitial instead of a silent block.
- **Subresources**: `WebResourceRequested` across Script/Stylesheet/Image/Media/Font/XHR/Fetch/Ping/Other with a `*` filter → `ShieldRuntime.EvaluateSubresource` (ads + trackers, balanced/strict, per-site exceptions) → blocked requests answered with a local 204 (no network).
- **New windows**: `NewWindowRequested` always handled — Aqua is single-window; ads are refused, legit links open as tabs; user-gesture signal respected.
- **Downloads**: default dialog suppressed; destination chosen by user or settings; filenames deduplicated; the real engine performs pause/resume/cancel.
- **Permissions**: per-origin prompts with remembered decisions in SQLite; private tabs deny-by-default persist rules are not shared.
- **Storage**: parameterized SQL only; migrations versioned; corrupt settings fall back to defaults.
- **Logging**: `UrlRedactor` keeps hosts, drops query strings.
- **Claims policy**: fingerprinting resistance is NOT claimed; threat protection is periodic-list-based and labeled as such.

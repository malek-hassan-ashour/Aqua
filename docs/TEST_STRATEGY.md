# Test strategy and results (environment: Linux, .NET 10.0.405)

## Automated (all executed 2026-12-21, all passing)

**Aqua.Browser.Core.Tests — 53 tests**
- `AdblockEngineTests`: network rule parsing/matching (domain, wildcard, regex), resource types, third-party classification, cosmetic selectors, malformed rules, multi-source compile.
- `RedirectClassifierTests`: Allow / BlockAndStay / BlockNewWindow / WarnUser verdicts across gesture, ad-list, tracker-list, threat-list and redirect-chain signal combinations.
- `UrlNormalizerTests`: URL vs search resolution, bare hosts, ports, localhost, display strings, registrable domains.

**Aqua.Browser.Services.Tests — 30 tests**
- `SqliteTests`: migrations, parameterized queries, meta/settings tables, bookmark uniqueness, download records.
- `SettingsStoreTests`: load/save/mutate/roundtrip + defaults.
- `ShieldRuntimeTests`: engine compile from lists, evaluate allow/block, exceptions, counters, balanced vs strict, update fallback (uses a temp data dir).
- `TranslationProviderTests`: request shape, error mapping, language list parsing (offline mock handler).

## Manual/visual (NOT performed — no Windows environment)
Everything requiring a live WebView2: page rendering, real ad-block verification on live sites, pop-under reproduction, download pause/resume UX, permission dialogs, theme rendering, DPI/resize. The stage reports list the exact procedures to run on a Windows machine.

## Regression policy
Each defect fixed in this session (wrong WebView2 API usage, namespace shadowing) is covered either by an existing test or by the build itself (compile-time API surface verified against the pinned SDK via the reflection dump in `aqua/diag`).

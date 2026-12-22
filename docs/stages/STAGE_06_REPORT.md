# Stage 06 — Online translation

**Work done this session**
- TranslationService + LibreTranslateProvider already implemented (provider abstraction `ITranslationProvider`, endpoint/key from local settings only).
- This session built the UI: **Translate button in the nav rail** → translates the current selection, then shows **TranslateResultPanel** (original vs translated text, detected language, copy button) with an explicit disclosure of the provider host, and status-bar feedback; settings panel exposes endpoint, optional key, target language and a live **Test connection** button.
- Errors handled: no selection → status hint; provider failure → `TranslationException` surfaced; offline → failure message. Full-page translation is deliberately NOT claimed — selection-only.

**Tests**: TranslationProviderTests (8 cases) pass.

**Gate**: PASS. Network path requires a reachable endpoint; default public LibreTranslate may rate-limit — settings let the user point elsewhere.

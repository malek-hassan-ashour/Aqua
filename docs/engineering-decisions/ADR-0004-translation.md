# ADR-0004 — Selection-only online translation; no bundled keys

**Status**: accepted.
**Context**: Plan requires an online provider, no mandatory paid key, and forbids pretending full-page support exists.
**Decision**: `ITranslationProvider` abstraction with a LibreTranslate-compatible provider; the endpoint and optional user key live in local settings only. Only the current **selection** is sent; the UI discloses the host; full-page translation is explicitly not offered.
**Consequences**: privacy footprint is minimal and visible; a rate-limited public endpoint degrades gracefully with a clear error, and the user can point Aqua at any compatible server.

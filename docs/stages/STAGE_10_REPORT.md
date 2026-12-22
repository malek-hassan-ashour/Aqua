# Stage 10 — Cosmetic filtering and anti-fingerprinting

Cosmetic filtering: sanitized selectors per host injected as a `<style>` element after navigation completes (no MutationObserver loops; re-injection per navigation). AdblockEngineTests cover selector parsing. Anti-fingerprinting: **no spoofing implemented, none claimed** — only WebView2-default behavior; documented as out of scope rather than pretended (see ADR-0005). Gate: PASS for cosmetic; anti-fingerprinting honestly documented as not provided.

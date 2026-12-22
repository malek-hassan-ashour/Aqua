# ADR-0005 — No spoofing-based anti-fingerprinting

**Status**: accepted.
**Context**: Arbitrary spoofing via injected scripts can break sites and *increase* uniqueness; WebView2 has no Brave-level fingerprint resistance.
**Decision**: Implement nothing, claim nothing. The docs state that fingerprinting resistance is out of scope for 1.0.0.
**Consequences**: honest limitation vs. fake protection.

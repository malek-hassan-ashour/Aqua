# ADR-0002 — Own C# adblock engine instead of native bindings

**Status**: accepted.
**Context**: Plan prefers Brave adblock-rust if integration is feasible; it also allows a verified alternative.
**Decision**: Use the self-contained `Aqua.Browser.Core.Shield.Engine.AdblockEngine` (network + cosmetic rule parsing/matching, already covered by 53 Core tests). It has no native ABI, no Rust toolchain, no cross-compilation risk, and compiles everywhere the solution builds.
**Consequences**: rule-format coverage is narrower than adblock-rust (no $csp/$redirect priorities, etc.); effectiveness is bounded but honest, and the acceptance tests cover allow/block/exception/malformed-rule/update-failure. Rejected: adblock-rust (unmaintained official .NET binding path; native build burden in CI), AdGuard libs (license/bulk).

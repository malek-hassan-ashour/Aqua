# Stage 07 — Aqua Shield: core ad blocking

**State on arrival**: engine + runtime + builtin list + tests already written.

**Verified this session**: builds green; `ShieldRuntimeTests` (compile from lists, evaluate allow/block, exceptions, counters, fallback) pass; integration points in `BrowserTab` now use real SDK APIs (subresource filter contexts corrected to the actual enum members).

**Design kept**: own `AdblockEngine` in Core (see ADR-0002), EasyList/EasyPrivacy downloaded from official sources once per day with last-known-good fallback; ad blocking ON by default; per-site exceptions; counter increments only on actual blocked requests.

**Gate**: PASS at unit level; live-site effectiveness measurement needs Windows + internet.

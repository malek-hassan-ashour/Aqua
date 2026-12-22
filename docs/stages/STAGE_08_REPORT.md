# Stage 08 — Tracker protection and privacy filtering

Balanced default (third-party trackers) vs Strict (also first-party tracker scripts) implemented in `ShieldRuntime.EvaluateSubresource` with per-site exceptions; distinct ad/tracker accounting (separate counters, no double count — one verdict per request). Covered by `ShieldRuntimeTests`. SettingsPanel exposes level + toggles and shows live rule counts. Gate: PASS (unit level).

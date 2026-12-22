# Security notes and boundaries

- Dangerous URL schemes are never followed silently; external protocols (mailto:, tel:, ...) require an explicit confirmation dialog.
- Aqua Shield blocks known ad/tracker requests via real filter rules, and can warn about known-malicious domains when a threat list is configured (off by default; opt-in with a hosts-format list URL).
- Threat protection uses a periodically updated local list — not real-time intelligence; the docs and UI say so.
- The SQLite store uses parameterized SQL everywhere; schema is versioned and migrated.
- No secrets are embedded in the app or repository (no API keys). The translation key the user optionally pastes is stored only in the local settings database.
- WebView2 local-file access is limited to the `aqua.internal` virtual host mapped to the app's own NewTab folder.
- Reporting: open an issue in the project repository.

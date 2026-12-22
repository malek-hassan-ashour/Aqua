# Dependency license audit

Direct dependencies and their obligations:
- MIT: Microsoft.Web.WebView2 SDK, CommunityToolkit.Mvvm, all Microsoft.Extensions.* — permissive; no attribution obligation beyond notice retention.
- Apache-2.0: Microsoft.Data.Sqlite — notice + license copy reference retained in THIRD_PARTY_NOTICES.md.
- Public Domain core / MIT-like: SQLite + SQLitePCLRaw e_sqlite3 native binaries.
- Apache-2.0/MIT: xUnit stack (test-only, not distributed).

Runtime-downloaded data (not bundled): EasyList & EasyPrivacy — GPLv3 lists whose official terms permit use in ad blockers; they are fetched at runtime from their official sources with attribution here, never redistributed inside the app or repository. The bundled starter list `Resources/filters/builtin.txt` is self-authored.

App icon: derived from the user-supplied artwork ("الثورة المنفردة") at the user's explicit request; used with permission by the requester.

No third-party copyleft code is compiled into the product binaries: every linked dependency is MIT, Apache-2.0 or public domain, all of which are compatible with the project's own license, GPL-3.0 (see LICENSE at the repository root). The only GPL-licensed material involved is the EasyList and EasyPrivacy filter data, which is fetched at runtime and not distributed with the app.

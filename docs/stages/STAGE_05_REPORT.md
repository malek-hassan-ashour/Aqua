# Stage 05 — Everyday browser features

**Work done this session**
- History/Bookmarks/Downloads were already service-implemented; this session built their **real UI** (HistoryPanel with search/delete/clear; DownloadsPanel with live progress, pause/resume/cancel, open file/folder, remove, clear-list) and fixed the storage APIs.
- **DownloadManager rewritten against the real API**: `Handled=true` suppresses the default dialog, `e.Cancel` aborts when the user cancels the save dialog, records keyed by the actual `CoreWebView2DownloadOperation`, `StateChanged` → state mapping (incl. a user-pause reported as `interrupted` with CanResume), `BytesReceivedChanged` → progress rows, `TotalBytesToReceive` (ulong?) cast properly; new `DownloadStore.UpdateBytes` keeps totals.
- Pause/Resume/Cancel call the engine's `DownloadOperation` methods — never simulated; UI actions only appear for live operations.
- Bookmark star button adds the current page; duplicate URLs are prevented by the service.

**Tests**: 30 Services tests (incl. SqliteTests, DownloadStore coverage) pass; build passes.

**Gate**: PASS at logic level; real download flows need Windows.

# Baseline audit (Stage 00 — recorded 2026-12-21)

## Workspace found on arrival
- An in-progress Aqua Browser repository at `/aqua/AquaBrowser` with:
  - `Aqua.slnx` containing Core, Infrastructure, Services + two xUnit test projects (Desktop project present on disk but NOT in the solution).
  - ~5,500 lines of C# + XAML written in the previous session, plus theme tokens, tests, and resources (app-icon.ico, logo-sphere.png, favicon.png, filters/builtin.txt).
  - Empty folders: `Controls/`, `Shell/`, `Tabs/`, `Views/` under Desktop; empty `docs/stages/` and `docs/engineering-decisions/`.
- Uploaded references: `AQUA_GLM_AUTONOMOUS_MASTER_EXECUTION_PLAN (1).txt` (execution contract), `Aqua-Design-Reference.pdf` (Arabic design reference, 14 pages), `image_179e167c.jpg` (the "الثورة المنفردة" icon artwork).

## Baseline state
- The **library projects compiled and 83 tests passed** (53 Core + 30 Services) after `dotnet restore`.
- The **Desktop (WPF) project could not compile**: `MainWindow.xaml.cs` was missing entirely, the NewTab folder was empty, several C# files used unresolvable short namespace usings (`using Services.Data;` shadowed by `Aqua.Browser.Desktop.Services`), and multiple WebView2 APIs did not exist in SDK 1.0.4402.50 (`CoreWebView2CreationProperties` in the wrong namespace, `IsDefaultDownloadDialogOpen` read-only, `TryGetWebMessageAsString(out …)` wrong signature, invented enum members `WebSocket`/`SubDocument`/`Sensors`/`Midi`, `DownloadOperation.Id`/`PropertyChanged` missing).
- No stage reports, ADRs, or user-facing docs existed.

## Environment
- .NET SDK 10.0.405 installed in the sandbox (Linux). No Windows environment available, so WPF/WebView2 runtime testing is impossible here — flagged as the standing limitation for all stage reports.

## Verdict
Treat the work as: libraries = verified; Desktop = unverified code in progress. Stages 01–12 below record what was actually completed and re-verified during this session.

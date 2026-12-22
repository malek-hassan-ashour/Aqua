# ADR-0001 — .NET 10, WPF, WebView2; Linux compile via EnableWindowsTargeting

**Status**: accepted.
**Context**: Windows 10/11 target; plan mandates WPF + WebView2. The build sandbox is Linux-only.
**Decision**: Target `net10.0` for libraries and `net10.0-windows10.0.19041.0` for the Desktop project with `EnableWindowsTargeting=true`, which downloads the Windows reference packs and compiles WPF to IL on Linux. Running still requires Windows; we never claim the Linux build "runs" the app.
**Consequences**: whole solution builds (and unit tests run) on any OS; the Desktop runtime remains untested until a Windows box is available (documented limitation).

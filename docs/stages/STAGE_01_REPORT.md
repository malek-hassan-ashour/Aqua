# Stage 01 — Architecture, foundation, build

**Objective**: reliable Windows browser foundation.

**Work done this session**
- Reinstalled .NET SDK 10.0.405 (sandbox had lost it), restored and built the solution.
- Fixed Desktop project integration: added it to `Aqua.slnx`, kept `EnableWindowsTargeting=true`, added `Microsoft.Extensions.Http` 10.0.16 (needed for `AddHttpClient`/`IHttpClientFactory`).
- Startup path verified in code: `App.OnStartup` → Generic Host (`AquaHostBuilder`) → `AppBootstrapper.VerifyWebView2Runtime()` → clear MessageBox + exit when the WebView2 Evergreen Runtime is missing → `MainWindow` from DI.
- Global exception handlers (UI thread / AppDomain / task scheduler) report instead of silently swallowing. Rolling file logging with URL redaction.

**Tests**: build (Debug + Release, zero warnings) + 53 Core tests + 30 Services tests pass.

**Gate**: PASS for everything verifiable in this environment (startup *execution* on Windows is deferred — documented limitation).

**Limitation**: no Windows machine in this environment; runtime launch is compile-time verified only.

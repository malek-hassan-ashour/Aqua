# ADR-0006 — Explicit usings after the .NET 10 implicit-using change

**Status**: accepted.
**Context**: The inherited Desktop sources relied on implicit usings; .NET 10 removed `System.IO`/`System.Net.Http` from the default set (this project also gains no WPF global usings), so `Path`/`IHttpClientFactory` failed to resolve. Short namespace usings (`using Services.Data;`) were also shadowed by the sibling namespace `Aqua.Browser.Desktop.Services`.
**Decision**: Fully qualify every cross-project using (`using Aqua.Browser.Services.Data;` etc.) via a one-time sweep script kept in `scripts/fix_usings_sweep.py`; add explicit `using System.IO;`/`System.Net.Http;` where used.
**Consequences**: files compile identically on any SDK; no reliance on SDK using-set changes.

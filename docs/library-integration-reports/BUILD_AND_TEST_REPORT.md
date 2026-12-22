# Build and Test Report

Environment used for this run: Ubuntu 22.04 x64 (Linux sandbox), .NET SDK **10.0.405**, Rust/cargo **1.100.1**,
`adblock` crate **0.14.0**, `serde_json` **1.0.157**, AngleSharp **1.11.3**. No Windows machine was
available to this run, so everything Windows-only is marked `NOT TESTED` or `BLOCKED` rather than assumed.

| Item | Status | Evidence |
| --- | --- | --- |
| `dotnet build -c Debug` (whole solution, incl. the WPF Desktop project with `EnableWindowsTargeting`) | `PASS` | `Build succeeded. 1 Warning(s) 0 Error(s)` — the single warning is the pre-existing xUnit2013 in `SettingsStoreTests.cs` |
| `dotnet build -c Release` (whole solution) | `PASS` | `Build succeeded. 0 Warning(s) 0 Error(s)` |
| `dotnet test` Debug | `PASS` | 56 Core + 37 Services = **93 passed, 0 failed** |
| `dotnet test` Release | `PASS` | 93 passed, 0 failed (run with the Linux build of the native library present, so the interop tests exercised the real engine) |
| Rust crate `cargo build --release` (host: x86_64-unknown-linux-gnu) | `PASS` | `target/release/libaqua_adblock_ffi.so`, 4,637,072 bytes |
| Rust crate `cargo build --release --target x86_64-pc-windows-msvc` | `BLOCKED` here | No MSVC linker on Linux. CI now builds it on `windows-latest` (see `.github/workflows/ci.yml`, step "Build native brave/adblock-rust bridge") |
| `aqua_adblock_ffi.dll` copied to `src/Aqua.Browser.Desktop/native/win-x64/` | `BLOCKED` here / produced by CI | `Aqua.Browser.Desktop.csproj` copies `native\win-x64\*.dll` to the output folder; CI puts the DLL there before `dotnet build` |
| Native load + block/allow + cosmetic selectors | `PASS` on Linux x64 with the `.so`; `NOT TESTED` on Windows | `NativeShieldInteropTests` (3 tests) ran against the real library |
| Corrupt filter list keeps the last valid copy | `PASS` | `FilterListUpdaterTests.CorruptBodyIsRejectedAndLastValidCopyIsKept`, `ShieldRuntimeTests.CorruptDownloadedListDoesNotBreakStartupAndBuiltinStillBlocks` |
| Manual Windows walkthrough (app, tabs, light/dark, Arabic RTL, waves background, Ctrl+Alt+R, list update) | `NOT TESTED` | No Windows session in this run |
| Windows UI smoke test (launch, screenshot, log, artifacts) | `NOT TESTED` | Step added to CI; it has never executed because the repository has no commits yet |

Nothing in this table is a claim about Windows behaviour. The Debug and Release builds above compile the WPF
project, they do not run it.

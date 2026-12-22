# Build and Test Report

Environment: the code work ran on Ubuntu 22.04 x64 with .NET SDK **10.0.405** and cargo **1.100.1**; the Windows
half was verified by CI on `windows-latest` (Windows Server 2025, 10.0.26100) in
[run 51056446023](https://github.com/malek-hassan-ashour/Aqua/actions/runs/51056446023), conclusion `success`.
Pinned versions: `adblock` **0.14.0**, `serde_json` **1.0.157**, AngleSharp **1.11.3**.

| Item | Status | Evidence |
| --- | --- | --- |
| `dotnet build -c Debug` (whole solution, incl. the WPF Desktop project with `EnableWindowsTargeting`) | `PASS` | `Build succeeded. 1 Warning(s) 0 Error(s)` — the single warning is the pre-existing xUnit2013 in `SettingsStoreTests.cs` |
| `dotnet build -c Release` (whole solution) | `PASS` | `Build succeeded. 0 Warning(s) 0 Error(s)` |
| `dotnet test` Debug | `PASS` | 56 Core + 37 Services = **93 passed, 0 failed** |
| `dotnet test` Release | `PASS` | 93 passed, 0 failed (run with the Linux build of the native library present, so the interop tests exercised the real engine) |
| Rust crate `cargo build --release` (host: x86_64-unknown-linux-gnu) | `PASS` | `target/release/libaqua_adblock_ffi.so`, 4,637,072 bytes |
| Rust crate `cargo build --release --target x86_64-pc-windows-msvc` | `PASS` in CI | `aqua_adblock_ffi.dll`, 3,222,016 bytes, built by step "Build native brave/adblock-rust bridge" (no MSVC linker exists on the Linux box, so this half is CI-only) |
| `aqua_adblock_ffi.dll` copied to `src/Aqua.Browser.Desktop/native/win-x64/` | `PASS` in CI | `Aqua.Browser.Desktop.csproj` copies `native\win-x64\*.dll` to the output folder |
| Native load + block/allow + cosmetic selectors | `PASS` on Linux x64 and on Windows | `NativeShieldInteropTests` (3 tests) ran against the real library on both; the running app logged "Engine: brave/adblock-rust native engine loaded (84543 filter lines)" |
| `dotnet test` on Windows (CI) | `PASS` | 93 passed, 0 failed (56 Core + 37 Services) |
| Corrupt filter list keeps the last valid copy | `PASS` | `FilterListUpdaterTests.CorruptBodyIsRejectedAndLastValidCopyIsKept`, `ShieldRuntimeTests.CorruptDownloadedListDoesNotBreakStartupAndBuiltinStillBlocks` |
| Manual Windows walkthrough (app, tabs, light/dark, Arabic RTL, waves background, Ctrl+Alt+R, list update) | `NOT TESTED` | No Windows session in this run |
| Windows UI smoke test (launch, screenshot, log, artifacts) | `PASS` in CI | alive=True responding=True window='Aqua' webview2_procs=6; screenshot 1024x768, 1501 distinct colours, blank=False; artifacts `aqua-ui-smoke` (screenshot, `ui-smoke.txt`, app log) |

The Windows rows come from CI run 51056446023, which launched the built app and captured its window. They prove
launch, render, and that the native engine loaded. They do not prove the interactive behaviour listed in the
"Manual Windows walkthrough" row, which nobody has exercised by hand yet.

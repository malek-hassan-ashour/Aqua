# Native Interop Report — brave/adblock-rust (`aqua_adblock_ffi`)

## 1. What changed in this run
- `native/aqua-adblock-ffi/Cargo.toml`: `adblock = "0.14"` (latest stable on crates.io at build time,
  verified with `cargo search adblock`), `serde_json = "1"`. `Cargo.lock` is generated and committed by the build.
- `native/aqua-adblock-ffi/src/lib.rs` was rewritten for the 0.14 API. The previous source did not compile:
  `Engine::from_filter_set` no longer exists, `Request::new` takes a method argument, `BlockerResult` has no
  `matched` field, and `catch_unwind` needs `AssertUnwindSafe` because `Engine` holds interior mutability.
- `src/Aqua.Browser.Services/Shield/ShieldRuntime.cs` now actually uses the native engine:
  - ads network matching goes through `BraveAdblockNative.CheckNetwork` when the library loaded;
  - destination/popup reputation uses the same path;
  - site-specific cosmetic selectors come from `aqua_adblock_cosmetic_resources`;
  - the managed `AdblockEngine` stays as the fallback and still supplies generic class/id selectors, which
    brave/adblock-rust can only produce from the live DOM class list.
- `NativeShieldStatus` (new) carries `Loaded`, `Error` and `FilterLines`. `ShieldRuntime.NativeStatus`,
  `ShieldRuntime.ActiveNetworkEngine`, `ShieldIntegration.NativeStatus` and the Settings panel's engine line all
  report the real state. If the DLL is missing, the panel says "native library not loaded" with the reason; it
  never shows native protection as active.

## 2. Exported C-ABI
| Function | Purpose |
| --- | --- |
| `aqua_adblock_create(rules_utf8, out_handle)` | Build an engine from filter-list text |
| `aqua_adblock_check_network(handle, url, source_url, request_type, out_result)` | Network decision (`matched`, `important`, `redirect`) |
| `aqua_adblock_cosmetic_resources(handle, url, out_json)` | JSON: `hide_selectors`, `procedural_actions`, `injected_script`, `generichide` |
| `aqua_adblock_free_string(ptr)` | Free strings allocated by the library |
| `aqua_adblock_destroy(handle)` | Free an engine handle |

Error codes: `0` OK, `1` null argument, `2` invalid UTF-8, `3` request parse failure, `4` panic (every entry
point is wrapped in `catch_unwind`).

## 3. Test status
- Linux x64 `cargo build --release`: `PASS`.
- `NativeShieldInteropTests` against the Linux build: `PASS` — a matching ad request is blocked, a normal request
  and an `@@` exception are allowed, site-specific cosmetic selectors are returned, garbage rules do not crash.
- Windows `x86_64-pc-windows-msvc` build: `PASS` in CI. `aqua_adblock_ffi.dll`, 3,222,016 bytes, built on
  `windows-latest` before `dotnet build`; the Services test project copies it into its output so the same interop
  tests run against the real DLL. Run: https://github.com/malek-hassan-ashour/Aqua/actions/runs/51056446023
- Windows runtime load: `PASS`. The launched app logged
  "Aqua Shield engines ready. Ads: 58804 rules, Trackers: 56198 rules, Threat: 0 rules, Engine:
  brave/adblock-rust native engine loaded (84543 filter lines)" for the single-file, self-contained and
  framework-dependent packages.

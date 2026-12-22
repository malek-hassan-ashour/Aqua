# License and Redistribution Report

| Component | Version | License | Redistribution note |
| --- | --- | --- | --- |
| `brave/adblock-rust` (`adblock` crate) | 0.14.0 | **MPL-2.0** | MPL is file-level copyleft. Shipping `aqua_adblock_ffi.dll` is allowed; the source of the MPL-covered files (the crate, unmodified, plus `native/aqua-adblock-ffi/src/lib.rs`) must remain available. Aqua does not modify the crate, and the bridge source ships in this repository. Keep the MPL notice with the binaries. |
| `serde_json` | 1.0.157 | MIT OR Apache-2.0 | Attribution in `THIRD_PARTY_NOTICES.md` |
| `AngleSharp` | 1.11.3 | MIT | Attribution in `THIRD_PARTY_NOTICES.md` |
| `CommunityToolkit.Mvvm`, `Microsoft.Data.Sqlite`, `Microsoft.Extensions.*` | 8.4.2 / 10.0.16 | MIT | Attribution |
| `Microsoft.Web.WebView2` | 1.0.4402.50 | Microsoft SDK/runtime terms (not OSI) | Platform component, unchanged |
| EasyList / EasyPrivacy | data, fetched at runtime | EasyList terms | Not redistributed with the app; downloaded by the user's machine |
| LibreTranslate | optional external endpoint | service | No key or paid service bundled |

MPL-2.0 compliance checklist for a release that contains `aqua_adblock_ffi.dll`:
1. ship the MPL-2.0 text and state which files it covers (the crate and the bridge);
2. keep the corresponding source of those files publicly available (this repository);
3. do not relicense the DLL or the crate files under different terms.

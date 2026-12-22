# Third-party notices

Aqua Browser itself is licensed under the GNU General Public License v3.0 (see [LICENSE](LICENSE)). Everything below is permissively licensed and compatible with GPL-3.0; none of it adds a conflicting term.

Aqua Browser is built on:

| Component | License | Use |
| --- | --- | --- |
| .NET 10 (Microsoft) | MIT | runtime + BCL |
| WPF (Microsoft) | MIT | desktop UI |
| Microsoft Edge WebView2 SDK 1.0.4402.50 | WebView2 Runtime license / SDK MIT terms | browser engine |
| CommunityToolkit.Mvvm 8.4.2 | MIT | MVVM helpers |
| Microsoft.Extensions.* 10.0.16 (Hosting, Logging, DI, Http) | MIT | app composition |
| Microsoft.Data.Sqlite 10.0.16 (+ SQLitePCLRaw bundle) | Apache-2.0 / Public Domain (SQLite) | local storage |
| xUnit 2.9.3, runner 4.0.2, Microsoft.NET.Test.Sdk 18.13.0 | Apache-2.0 / MIT | tests |
| AngleSharp 1.11.3 | MIT | HTML5 parsing for Reader Mode |
| brave/adblock-rust (`adblock` 0.14.0) | MPL-2.0 (GPL-3.0 compatible) | native ad/tracker matching, shipped as `aqua_adblock_ffi.dll` |
| serde_json 1.0.157 | MIT OR Apache-2.0 | JSON across the Rust C ABI |

The native ad-blocking library is MPL-2.0: its source (the unmodified `adblock` crate and this repository's
`native/aqua-adblock-ffi`) stays available, and the DLL is not relicensed. MPL-2.0 is compatible with the
GPL-3.0 that covers Aqua.

Filter lists (downloaded at runtime from their official sources, not redistributed inside the app or the repository):
- EasyList — https://easylist.to/ (GPLv3; its terms allow use in ad blockers; attribution kept here)
- EasyPrivacy — https://easylist.to/ (same terms)
- Aqua built-in starter list (self-authored, in `Resources/filters/builtin.txt`)

The bundled app icon was derived from the user-supplied artwork "الثورة المنفردة" (image_179e167c.jpg) at the user's request.

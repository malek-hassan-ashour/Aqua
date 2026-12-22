# aqua-adblock-ffi (Native Brave Adblock Rust Bridge)

Minimal C-ABI `cdylib` exposing the official [`brave/adblock-rust`](https://github.com/brave/adblock-rust) engine (`MPL-2.0`) to Aqua Browser (`src/Aqua.Browser.Core/Shield/Native/BraveAdblockNative.cs`).

## Build on Windows (x64)
1. Install Rust (`rustup`) with the MSVC toolchain (`x86_64-pc-windows-msvc`).
2. Run inside this directory:
   ```powershell
   cargo build --release --target x86_64-pc-windows-msvc
   ```
3. Copy the compiled binary to the desktop project output / native assets folder:
   ```powershell
   Copy-Item target\x86_64-pc-windows-msvc\release\aqua_adblock_ffi.dll `
     ..\..\src\Aqua.Browser.Desktop\native\win-x64\aqua_adblock_ffi.dll -Force
   ```
4. Build and test Aqua normally (`dotnet build -c Release`, `dotnet test`).

## Notes
- This crate **does not** reimplement ad blocking. It wraps `adblock::Engine` directly.
- Verify the exact MPL-2.0 license obligations for redistribution before shipping the compiled `.dll`.
- If `aqua_adblock_ffi.dll` is missing, `BraveAdblockNative.TryCreate(...)` returns `false` and reports the exact native load error — it never fakes active protection.

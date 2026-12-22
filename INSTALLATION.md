# Installing Aqua

1. Install the **Microsoft Edge WebView2 Runtime** (Evergreen) if not present:
   https://developer.microsoft.com/en-us/microsoft-edge/webview2/
   Aqua checks for it at startup and explains the missing-runtime case instead of crashing.
2. Copy the build output (or `dotnet publish` result) to a folder and run `Aqua.exe`.
3. Data lives in `%LOCALAPPDATA%\AquaBrowser` (database, lists, logs, cache, WebView2 profile data).

Aqua is not code-signed (no certificate was used); Windows SmartScreen may warn on first run.

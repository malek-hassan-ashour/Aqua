# Aqua Browser — user guide

## The shell
- **Address bar** (top of sidebar): type a URL (`example.com` becomes `https://example.com`) or words (a search). Enter navigates; Esc restores.
- **Tabs** live vertically in the sidebar; click to switch, ✕ to close. + adds a tab; Ctrl+Shift+N opens a **private tab** (never recorded).
- **Collapse icon** (bottom-left) turns the sidebar into an icon rail for maximum content space.
- **Sun/moon button** switches Light/Dark; Arabic UI language turns the whole shell RTL.

## Aqua Shield
- ON by default at **Balanced** (blocks ads and third-party trackers; keeps sites working). **Strict** also blocks first-party tracker scripts (some sites may break — it warns you).
- The badge next to the address row counts **real blocked items this session** (ads, trackers, pop-ups, redirects, warnings).
- The shield button pauses/resumes all protection in one click.
- **Site exceptions** (Settings → site exceptions): disable Shield on one site, e.g. to support a site that relies on ads.
- **Filter lists** update once a day in the background; the built-in list always works offline; failures keep the last known good list.

## History / bookmarks / downloads (Ctrl+H, Ctrl+J, star)
- History: search, delete single entries or clear everything.
- Bookmarks: star the current page; stored locally with folder support in the DB.
- Downloads: real pause/resume/cancel buttons appear while a download is live; open file or folder afterwards; "Clear list" removes records, not files.

## Translate
- Select text on a page, press the translate button in the nav rail: only that selection is sent to your configured provider (default: libretranslate.com) and the result is shown with the provider name. Settings → Translation lets you change the endpoint, add your own API key and pick the target language ("Test connection" probes it).

## Privacy
- Settings → Privacy: clear history, download records, remembered permission decisions, and cookies+cache for the current profile.
- Sites asking for camera/mic/location/notifications/clipboard get an explicit prompt with "remember for this site".

## Keyboard
Ctrl+T new tab · Ctrl+Shift+N private tab · Ctrl+W close tab · Ctrl+L address bar · Ctrl+R reload · Alt+←/→ back/forward · Ctrl+D bookmark · Ctrl+H history · Ctrl+J downloads · Esc close panel. (Ctrl+F find and Ctrl+P print come from the WebView2 engine's accelerator keys.)

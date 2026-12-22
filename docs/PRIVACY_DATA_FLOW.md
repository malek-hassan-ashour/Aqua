# Privacy data flow

Local-only by default (`%LOCALAPPDATA%\AquaBrowser`): SQLite database, filter lists, favicons, logs, WebView2 user-data folders (normal + aqua-private profile).

Outbound flows, each tied to a user-visible action:
| Flow | Trigger | Destination |
| --- | --- | --- |
| Page navigation | user address/tile/click | the visited site |
| Search | typing in address bar / New Tab | selected search engine |
| Favicon fetch | page load completes | the site's own origin (`/favicon.ico`) |
| Filter list update | once per 24h in background | official EasyList / EasyPrivacy sources |
| Translation | clicking Translate with a selection | the configured provider endpoint (default libretranslate.com) |

Never sent anywhere: history, bookmarks, tab lists, settings, permission grants.
Private tabs: no history/bookmarks/session persistence; isolated WebView2 profile.

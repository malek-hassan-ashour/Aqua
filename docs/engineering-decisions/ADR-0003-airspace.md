# ADR-0003 — Airspace-safe overlays via host swap

**Status**: accepted.
**Context**: WebView2 is an HWND host: WPF content drawn "over" it does not reliably appear (airspace).
**Decision**: One `PART_TabHost` holds every tab's WebView (visibility switching); overlay panels live in `PART_OverlayHost`, and opening one collapses the tab host so panels are never under the WebView. No decorative transparent overlays over web content.
**Consequences**: while a panel is open the web view hides (like an in-app page, e.g. history in a browser); switching is instant and reliable.

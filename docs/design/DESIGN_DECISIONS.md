# Aqua Design Decisions

- Preserve the existing vertical sidebar and vertical tab model.
- Use one WebView2 host and switch tab visibility instead of nesting separate WebView2 windows.
- Hide overlay panels rather than attempting overlays above WebView2.
- Keep Segoe UI without bundling a font.
- Use resource dictionaries for English and Arabic; no recreated WebView2 tabs on language change.
- Use explicit LTR flow for addresses and technical identifiers.

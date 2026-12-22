# Aqua Design Implementation Plan

1. Add semantic shared resources and preserve the existing WPF theme dictionaries.
2. Add English and Arabic resource dictionaries and a central ThemeService language swap.
3. Persist an explicit language preference while detecting Windows Arabic or English on first launch.
4. Switch the application root FlowDirection live; keep URL/address fields explicitly LTR.
5. Convert main navigation, panel headers, and common controls to DynamicResource keys.
6. Add a Language selector to the existing real Settings panel.
7. Keep WebView2 in the existing single-host, overlay-hide model.
8. Audit remaining hard-coded strings, add tests/build validation, and document known limitations.

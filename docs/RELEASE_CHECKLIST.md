# Release checklist

- [x] Solution builds Debug + Release with zero warnings
- [x] All 83 automated tests pass
- [x] WebView2 API usage verified against pinned SDK 1.0.4402.50 (reflection dump)
- [x] No secrets / keys in repo or app
- [x] License + attribution docs (THIRD_PARTY_NOTICES.md)
- [x] Docs set: README, BUILDING, INSTALLATION, PRIVACY, SECURITY, CHANGELOG, stage reports, ADRs, dependency catalog + license audit
- [ ] Run `dotnet publish -r win-x64 --self-contained` **on Windows**
- [ ] Launch on a clean Windows 10 and Windows 11 VM (WebView2 runtime present and missing cases)
- [ ] Manual browsing matrix (sites, media, downloads, translation, shield counters, pop-up test pages)
- [ ] Generate SHA-256 checksums for artifacts
- [ ] Cut a semantic version tag

Remaining items require a Windows environment (not available in this build sandbox).

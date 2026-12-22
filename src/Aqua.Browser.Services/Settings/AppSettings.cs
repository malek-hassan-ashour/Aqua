namespace Aqua.Browser.Services.Settings;

/// <summary>
/// User settings persisted as one JSON document locally. Values marked with
/// defaults match the product decisions: Aqua Shield on and Balanced, dark mode
/// available, no accounts, no telemetry.
/// </summary>
public sealed class AppSettings
{
    public string SearchProviderId { get; set; } = "duckduckgo";

    /// <summary>light | dark</summary>
    public string Theme { get; set; } = "light";

    /// <summary>balanced | strict</summary>
    public string ShieldLevel { get; set; } = "balanced";

    public bool AdBlockEnabled { get; set; } = true;

    public bool TrackerProtectionEnabled { get; set; } = true;

    public bool ThreatProtectionEnabled { get; set; } = false;

    /// <summary>Optional hosts-format threat list URL. Empty = no list configured.</summary>
    public string ThreatListUrl { get; set; } = string.Empty;

    /// <summary>Translation provider endpoint (LibreTranslate-compatible). No embedded keys.</summary>
    public string TranslationEndpoint { get; set; } = "https://libretranslate.com";

    /// <summary>Optional user-owned key stored only in the local settings database.</summary>
    public string TranslationApiKey { get; set; } = string.Empty;

    public string TranslationTargetLanguage { get; set; } = "en";

    public bool RestoreSessionOnStartup { get; set; } = false;

    public bool AskWhereToSaveDownloads { get; set; } = true;

    public string DownloadFolder { get; set; } = string.Empty;

    public bool SidebarCollapsed { get; set; } = false;

    public double WindowWidth { get; set; } = 1180;

    public double WindowHeight { get; set; } = 760;

    /// <summary>en | ar (UI direction switches to RTL for ar).</summary>
    public string UiLanguage { get; set; } = "en";

    /// <summary>True only after the user explicitly chooses a UI language.</summary>
    public bool UiLanguageExplicit { get; set; }
}

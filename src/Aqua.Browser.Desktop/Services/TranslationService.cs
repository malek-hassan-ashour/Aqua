namespace Aqua.Browser.Desktop.Services;

using System.Net.Http;
using System.Text.Json;
using Aqua.Browser.Core.Translation;
using Aqua.Browser.Services.Translation;
using Aqua.Browser.Services.Settings;
using Microsoft.Extensions.Logging;

/// <summary>
/// User-triggered translation of the current text selection through the
/// configured provider. Full-page translation is deliberately NOT offered as a
/// pretend feature: the provider handles text, so Aqua translates the selection.
/// </summary>
public sealed class TranslationService(SettingsStore settings, IHttpClientFactory httpClientFactory,
    ILogger<TranslationService> logger)
{
    /// <summary>Endpoint host used for the privacy disclosure in the UI.</summary>
    public string EndpointHost
    {
        get
        {
            var s = settings.Settings;
            return Uri.TryCreate(s.TranslationEndpoint, UriKind.Absolute, out var uri) ? uri.Host : "—";
        }
    }

    public string TargetLanguage => settings.Settings.TranslationTargetLanguage;

    /// <summary>Translates the current selection of a tab; returns null when nothing selected.</summary>
    public async Task<SelectionTranslation?> TranslateSelectionAsync(Browsing.BrowserTab tab,
        CancellationToken ct = default)
    {
        var selection = await tab.GetSelectionAsync();
        if (string.IsNullOrWhiteSpace(selection))
        {
            return null;
        }

        var provider = CreateProvider();
        try
        {
            var result = await provider.TranslateAsync(selection, "auto", TargetLanguage, ct);
            return new SelectionTranslation(selection, result.TranslatedText, result.DetectedSourceLanguage);
        }
        catch (TranslationException ex)
        {
            logger.LogInformation("Translation failed: {Reason} {Message}", ex.Reason, ex.Message);
            throw;
        }
    }

    public Task<IReadOnlyList<LanguageInfo>> GetLanguagesAsync(CancellationToken ct = default) =>
        CreateProvider().GetLanguagesAsync(ct);

    private LibreTranslateProvider CreateProvider()
    {
        var client = httpClientFactory.CreateClient("translation");
        var s = settings.Settings;
        return new LibreTranslateProvider(
            client,
            () => new Uri(s.TranslationEndpoint),
            () => string.IsNullOrWhiteSpace(s.TranslationApiKey) ? null : s.TranslationApiKey,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<LibreTranslateProvider>.Instance);
    }

    /// <summary>Probe used by Settings for the "Test connection" button.</summary>
    public async Task<string> TestConnectionAsync()
    {
        var languages = await GetConnectionAsync();
        return languages;
    }

    private async Task<string> GetConnectionAsync()
    {
        var provider = CreateProvider();
        var langs = await provider.GetLanguagesAsync(CancellationToken.None);
        return $"{langs.Count} languages available at {provider.Endpoint.Host}";
    }
}

public sealed record SelectionTranslation(string Source, string Translated, string? DetectedLanguage);

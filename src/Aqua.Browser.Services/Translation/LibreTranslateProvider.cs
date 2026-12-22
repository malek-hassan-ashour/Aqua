namespace Aqua.Browser.Services.Translation;

using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Aqua.Browser.Core.Translation;
using Microsoft.Extensions.Logging;

/// <summary>
/// LibreTranslate-compatible provider. The endpoint is user-configurable: a
/// self-hosted instance, a community mirror, or the public instance. No key is
/// embedded; a user-provided key (if any) stays in the local settings database.
/// </summary>
public sealed class LibreTranslateProvider(
    HttpClient httpClient,
    Func<Uri> endpoint,
    Func<string?> apiKey,
    ILogger<LibreTranslateProvider> logger) : ITranslationProvider
{
    public string Id => "libretranslate";

    public string DisplayName => "LibreTranslate (configurable endpoint)";

    public Uri Endpoint => endpoint();

    public async Task<IReadOnlyList<LanguageInfo>> GetLanguagesAsync(CancellationToken cancellationToken)
    {
        var url = new Uri(endpoint(), "/languages");
        using var response = await httpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw MapStatus(response, "languages");
        }

        var payload = await response.Content.ReadFromJsonAsync<JsonElement[]>(cancellationToken) ?? [];
        var languages = new List<LanguageInfo>();
        foreach (var item in payload)
        {
            var code = item.TryGetProperty("code", out var c) ? c.GetString() : null;
            var name = item.TryGetProperty("name", out var n) ? n.GetString() : null;
            if (!string.IsNullOrEmpty(code))
            {
                languages.Add(new LanguageInfo(code, name ?? code));
            }
        }

        return languages;
    }

    public async Task<TranslationResult> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetLanguage);

        var body = new
        {
            q = text,
            source = string.IsNullOrEmpty(sourceLanguage) ? "auto" : sourceLanguage,
            target = targetLanguage,
            format = "text",
            api_key = apiKey()
        };

        var url = new Uri(endpoint(), "/translate");
        using var response = await httpClient.PostAsJsonAsync(url, body, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw MapStatus(response, "translate");
        }

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        var translated = payload.GetProperty("translatedText").GetString();
        if (string.IsNullOrEmpty(translated))
        {
            throw new TranslationException(
                TranslationFailure.InvalidResponse, "provider returned empty text");
        }

        string? detected = null;
        if (payload.TryGetProperty("detectedLanguage", out var dl))
        {
            if (dl.ValueKind == JsonValueKind.Array && dl.GetArrayLength() > 0)
            {
                detected = dl[0].TryGetProperty("language", out var lang) ? lang.GetString() : null;
            }
            else if (dl.ValueKind == JsonValueKind.Object && dl.TryGetProperty("language", out var lang2))
            {
                detected = lang2.GetString();
            }
        }

        return new TranslationResult(translated, detected, Id);
    }

    private TranslationException MapStatus(HttpResponseMessage response, string operation)
    {
        var reason = (int)response.StatusCode switch
        {
            429 => TranslationFailure.RateLimited,
            401 or 403 => TranslationFailure.KeyRequired,
            400 => TranslationFailure.UnsupportedLanguage,
            404 => TranslationFailure.InvalidResponse,
            _ => TranslationFailure.ProviderRejected
        };

        logger.LogWarning("Translation {Operation} failed: HTTP {Status} on {Host}",
            operation, (int)response.StatusCode, endpoint().Host);
        return new TranslationException(reason,
            $"{DisplayName} {operation} returned HTTP {(int)response.StatusCode}");
    }
}

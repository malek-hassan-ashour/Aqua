namespace Aqua.Browser.Core.Translation;

/// <summary>One supported language of a translation provider.</summary>
public sealed record LanguageInfo(string Code, string Name);

/// <summary>Result of one translation call.</summary>
public sealed record TranslationResult(
    string TranslatedText,
    string? DetectedSourceLanguage,
    string ProviderId);

/// <summary>Why a translation attempt failed.</summary>
public enum TranslationFailure
{
    None = 0,
    ProviderUnreachable,
    ProviderRejected,
    RateLimited,
    KeyRequired,
    UnsupportedLanguage,
    InvalidResponse,
    Offline,
    Cancelled
}

/// <summary>Provider exception carrying a machine-readable failure kind.</summary>
public sealed class TranslationException(TranslationFailure reason, string message) : Exception(message)
{
    public TranslationFailure Reason { get; } = reason;
}

/// <summary>
/// Abstraction over an online translation provider so the implementation can be
/// changed without touching the browser UI. No secrets are embedded in code.
/// </summary>
public interface ITranslationProvider
{
    string Id { get; }

    string DisplayName { get; }

    /// <summary>The base endpoint used; surfaced to the user for privacy disclosure.</summary>
    Uri Endpoint { get; }

    Task<IReadOnlyList<LanguageInfo>> GetLanguagesAsync(CancellationToken cancellationToken);

    /// <summary>Translates text. sourceLanguage "auto" asks the provider to detect.</summary>
    Task<TranslationResult> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken);
}

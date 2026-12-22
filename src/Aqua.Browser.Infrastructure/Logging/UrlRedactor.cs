namespace Aqua.Browser.Infrastructure.Logging;

/// <summary>
/// Redacts query strings from URLs before logging, so sensitive tokens
/// (search terms, session ids) never reach log files.
/// </summary>
public static class UrlRedactor
{
    /// <summary>Keeps scheme + host + path, drops the query and fragment.</summary>
    public static string Safe(Uri? uri)
    {
        if (uri is null)
        {
            return string.Empty;
        }

        var b = new System.Text.StringBuilder();
        _ = b.Append(uri.Scheme).Append("://").Append(uri.Host);
        if (!uri.IsDefaultPort)
        {
            _ = b.Append(':').Append(uri.Port);
        }

        _ = b.Append(uri.AbsolutePath);
        if (!string.IsNullOrEmpty(uri.Query))
        {
            _ = b.Append("?…");
        }

        return b.ToString();
    }

    public static string Safe(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) ? Safe(uri) : (url ?? string.Empty);
    }
}

namespace Aqua.Browser.Core.Browsing;

/// <summary>Classifies an address-bar input as a navigation URL or a search query.</summary>
public static class UrlNormalizer
{
    /// <summary>Result of resolving raw user input.</summary>
    public sealed record Resolution(Uri? Url, string? SearchQuery, bool IsSearch)
    {
        public static Resolution Navigate(Uri url) => new(url, null, IsSearch: false);
        public static Resolution Search(string query) => new(null, query, IsSearch: true);
    }

    private static readonly string[] AllowedSchemes = ["http", "https", "aqua"];

    /// <summary>
    /// Resolves what the user typed into either a navigable URL or a search query.
    /// http/https URLs navigate directly; bare domains get https; anything else is a search.
    /// </summary>
    public static Resolution Resolve(string rawInput, SearchProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        var input = (rawInput ?? string.Empty).Trim();
        if (input.Length == 0)
        {
            return new Resolution(null, null, IsSearch: false);
        }

        // Already a scheme-qualified URL we allow
        if (Uri.TryCreate(input, UriKind.Absolute, out var absolute))
        {
            if (Array.IndexOf(AllowedSchemes, absolute.Scheme.ToLowerInvariant()) >= 0)
            {
                return Resolution.Navigate(absolute);
            }
        }

        // Bare host (e.g. "example.com", "example.com/path", "localhost:8080")
        if (LooksLikeHost(input) && Uri.TryCreate("https://" + input, UriKind.Absolute, out var withScheme))
        {
            return Resolution.Navigate(withScheme);
        }

        // Anything else: search query
        return Resolution.Search(input);
    }

    private static bool LooksLikeHost(string input)
    {
        if (input.Contains(' '))
        {
            return false;
        }

        // Must start with an alphanumeric label
        if (!char.IsAsciiLetterOrDigit(input[0]))
        {
            return false;
        }

        // A host candidate either contains a dot or is localhost with an optional port.
        var noPath = input.Split(['/', '?'], 2)[0];
        var hostPart = noPath.Split(':')[0];
        if (hostPart.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Heuristic: needs at least one dot in the host part, and no character that
        // would never appear in an address typed by a user (e.g. quotes, operators).
        if (!hostPart.Contains('.'))
        {
            return false;
        }

        foreach (var c in hostPart)
        {
            if (!(char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or ':' or '/'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Returns a normalized display string for a URL, or the empty string.</summary>
    public static string ToDisplayString(Uri? uri) => uri?.ToString() ?? string.Empty;

    /// <summary>Extracts the registrable domain (eTLD+1 approximation) from a host.</summary>
    public static string GetRegistrableDomain(string host)
    {
        if (string.IsNullOrEmpty(host))
        {
            return string.Empty;
        }

        var labels = host.TrimEnd('.').Split('.');
        if (labels.Length <= 2)
        {
            return string.Join(".", labels);
        }

        // Approximate multi-part public suffixes (co.uk, com.br, ...) with a small
        // embedded set; full accuracy requires the Public Suffix List.
        var lastTwo = labels[^2] + "." + labels[^1];
        return MultiPartSuffixes.Contains(lastTwo)
            ? string.Join(".", labels[^3..])
            : lastTwo;
    }

    private static readonly HashSet<string> MultiPartSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "co.uk", "org.uk", "ac.uk", "gov.uk", "co.jp", "or.jp", "ne.jp",
        "com.au", "net.au", "org.au", "co.nz", "net.nz", "org.nz",
        "com.br", "net.br", "org.br", "com.cn", "net.cn", "org.cn",
        "com.mx", "com.tr", "com.ar", "co.in", "net.in", "org.in",
        "co.za", "com.sg", "com.hk", "com.tw", "com.my", "co.id",
        "com.ph", "com.vn", "com.eg", "com.sa", "com.ng", "co.ke",
        "com.pk", "com.bd", "com.ua", "co.il", "com.pl", "com.co"
    };
}

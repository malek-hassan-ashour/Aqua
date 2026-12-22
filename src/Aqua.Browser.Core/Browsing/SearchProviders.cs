namespace Aqua.Browser.Core.Browsing;

using System.Globalization;

/// <summary>A search provider that turns a query into a results URL.</summary>
public sealed record SearchProvider(string Id, string Name, string SearchUrlTemplate)
{
    public Uri BuildSearchUri(string query) => new(string.Format(
        CultureInfo.InvariantCulture, SearchUrlTemplate, Uri.EscapeDataString(query)), UriKind.Absolute);
}

/// <summary>Known search providers. Users can select any of these; no provider is mandatory.</summary>
public static class SearchProviders
{
    public const string DefaultId = "duckduckgo";

    public static IReadOnlyList<SearchProvider> All { get; } =
    [
        new("duckduckgo", "DuckDuckGo", "https://duckduckgo.com/?q={0}"),
        new("google", "Google", "https://www.google.com/search?q={0}"),
        new("bing", "Bing", "https://www.bing.com/search?q={0}"),
        new("startpage", "Startpage", "https://www.startpage.com/sp/search?query={0}"),
        new("wikipedia", "Wikipedia", "https://en.wikipedia.org/w/index.php?search={0}")
    ];

    public static SearchProvider GetById(string id) =>
        All.FirstOrDefault(p => p.Id == id) ?? All[0];

    public static SearchProvider Default => GetById(DefaultId);
}

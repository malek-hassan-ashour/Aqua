namespace Aqua.Browser.Core.Shield.Lists;

/// <summary>Category of a filter list, kept distinct in diagnostics and settings.</summary>
public enum FilterListKind
{
    /// <summary>Aqua's own starter list, bundled with the app.</summary>
    Builtin,

    /// <summary>General advertising (e.g. EasyList).</summary>
    Ads,

    /// <summary>Privacy / tracker lists (e.g. EasyPrivacy).</summary>
    Trackers,

    /// <summary>Optional malicious-domain lists (hosts format or filter format).</summary>
    Threat
}

/// <summary>Describes one filter list source and its license obligations.</summary>
public sealed record FilterListDescriptor(
    string Id,
    string DisplayName,
    FilterListKind Kind,
    string? DefaultUpdateUrl,
    string License,
    bool EnabledByDefault)
{
    public bool SupportsThreatKind => Kind == FilterListKind.Threat;
}

/// <summary>Registry of known filter list sources used by Aqua Shield.</summary>
public static class KnownLists
{
    /// <summary>Aqua's starter list shipped in application resources.</summary>
    public const string BuiltinListId = "aqua-builtin";

    public static IReadOnlyList<FilterListDescriptor> All { get; } =
    [
        new(BuiltinListId, "Aqua Starter List", FilterListKind.Builtin,
            null, "MIT — content by the Aqua Browser Project", EnabledByDefault: true),
        new("easylist", "EasyList", FilterListKind.Ads,
            "https://easylist.to/easylist/easylist.txt",
            "EasyList license (free use/distribution with attribution — verify current terms)",
            EnabledByDefault: true),
        new("easyprivacy", "EasyPrivacy", FilterListKind.Trackers,
            "https://easylist.to/easylist/easyprivacy.txt",
            "EasyPrivacy license (same family terms as EasyList — verify current terms)",
            EnabledByDefault: true),
        new("threat-hosts", "Custom threat list (hosts format)", FilterListKind.Threat,
            null, "User-supplied list — terms depend on the chosen source",
            EnabledByDefault: false)
    ];

    public static FilterListDescriptor? ById(string id) =>
        All.FirstOrDefault(l => l.Id == id);
}

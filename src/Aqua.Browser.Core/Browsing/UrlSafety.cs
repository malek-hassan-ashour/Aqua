namespace Aqua.Browser.Core.Browsing;

/// <summary>How the browser should treat a URL scheme encountered in navigation.</summary>
public enum SchemeKind
{
    /// <summary>Normal web content: http and https.</summary>
    Web,

    /// <summary>Aqua internal pages (aqua://newtab, settings, ...).</summary>
    Internal,

    /// <summary>An external application protocol (mailto:, tel:, ...). Requires user confirmation.</summary>
    ExternalProtocol,

    /// <summary>A scheme that must never be navigated to from untrusted content.</summary>
    Dangerous
}

/// <summary>Classifies schemes for navigation safety.</summary>
public static class UrlSafety
{
    private static readonly HashSet<string> WebSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "http", "https"
    };

    private static readonly HashSet<string> InternalSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "aqua"
    };

    private static readonly HashSet<string> DangerousSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "file", "javascript", "data", "vbscript", "blob", "chrome", "edge", "msedge",
        "ms-settings", "devtools", "view-source", "ws", "wss", "res", "about", "chrome-extension"
    };

    private static readonly HashSet<string> KnownExternal = new(StringComparer.OrdinalIgnoreCase)
    {
        "mailto", "tel", "ftp", "ftps", "news", "nntp", "sms", "smsto", "mms", "geo",
        "market", "maps", "spotify", "steam", "zoommtg", "slack", "discord", "tg",
        "whatsapp", "skype", "callto", "webcal", "itms", "itms-services", "magnet"
    };

    public static SchemeKind Classify(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return ClassifyScheme(uri.Scheme);
    }

    public static SchemeKind ClassifyScheme(string? scheme)
    {
        if (string.IsNullOrEmpty(scheme))
        {
            return SchemeKind.Dangerous;
        }

        var s = scheme.ToLowerInvariant();
        if (WebSchemes.Contains(s)) return SchemeKind.Web;
        if (InternalSchemes.Contains(s)) return SchemeKind.Internal;
        if (DangerousSchemes.Contains(s)) return SchemeKind.Dangerous;

        // Unknown or known application protocols: treat as external (confirmation required).
        // about:blank may appear as iframe sources; top-level about navigation is blocked.
        return SchemeKind.ExternalProtocol;
    }

    public static bool IsKnownExternalProtocol(string scheme) =>
        KnownExternal.Contains(scheme.ToLowerInvariant());
}

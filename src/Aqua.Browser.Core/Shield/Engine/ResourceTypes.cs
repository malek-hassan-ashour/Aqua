namespace Aqua.Browser.Core.Shield.Engine;

using Aqua.Browser.Core.Browsing;

/// <summary>Resource type of a network request, mapped from WebView2 contexts.</summary>
public enum ResourceType
{
    Document,       // top-level navigation
    SubDocument,    // iframe
    Script,
    Stylesheet,
    Image,
    Object,
    XmlHttpRequest,
    Media,
    Font,
    WebSocket,
    Ping,
    Other
}

[Flags]
public enum ResourceTypeMask
{
    None = 0,
    Document = 1 << 0,
    SubDocument = 1 << 1,
    Script = 1 << 2,
    Stylesheet = 1 << 3,
    Image = 1 << 4,
    Object = 1 << 5,
    XmlHttpRequest = 1 << 6,
    Media = 1 << 7,
    Font = 1 << 8,
    WebSocket = 1 << 9,
    Ping = 1 << 10,
    Other = 1 << 11,
    AllExceptDocumentAndPopup = SubDocument | Script | Stylesheet | Image | Object
        | XmlHttpRequest | Media | Font | WebSocket | Ping | Other
}

public static class ResourceTypeExtensions
{
    public static ResourceTypeMask ToMask(this ResourceType type) => type switch
    {
        ResourceType.Document => ResourceTypeMask.Document,
        ResourceType.SubDocument => ResourceTypeMask.SubDocument,
        ResourceType.Script => ResourceTypeMask.Script,
        ResourceType.Stylesheet => ResourceTypeMask.Stylesheet,
        ResourceType.Image => ResourceTypeMask.Image,
        ResourceType.Object => ResourceTypeMask.Object,
        ResourceType.XmlHttpRequest => ResourceTypeMask.XmlHttpRequest,
        ResourceType.Media => ResourceTypeMask.Media,
        ResourceType.Font => ResourceTypeMask.Font,
        ResourceType.WebSocket => ResourceTypeMask.WebSocket,
        ResourceType.Ping => ResourceTypeMask.Ping,
        _ => ResourceTypeMask.Other
    };
}

/// <summary>
/// Context of a single request as observed by the browser host.
/// The document URL is the top-level page URL used for third-party and domain= evaluation.
/// </summary>
public sealed record NetworkRequestContext(
    string Url,
    string DocumentUrl,
    ResourceType Type,
    bool IsPopup = false)
{
    private string? _thirdPartyComputed;

    public bool IsThirdParty
    {
        get
        {
            if (_thirdPartyComputed is not null)
            {
                return bool.Parse(_thirdPartyComputed);
            }

            if (!Uri.TryCreate(Url, UriKind.Absolute, out var requestUri) ||
                !Uri.TryCreate(DocumentUrl, UriKind.Absolute, out var documentUri))
            {
                _thirdPartyComputed = bool.FalseString;
                return false;
            }

            var site = UrlNormalizer.GetRegistrableDomain(documentUri.Host);
            var req = UrlNormalizer.GetRegistrableDomain(requestUri.Host);
            var result = !string.IsNullOrEmpty(site)
                && !string.Equals(site, req, StringComparison.OrdinalIgnoreCase);
            _thirdPartyComputed = result.ToString();
            return result;
        }
    }

    public string DocumentHost
    {
        get
        {
            if (Uri.TryCreate(DocumentUrl, UriKind.Absolute, out var u) && !string.IsNullOrEmpty(u.Host))
            {
                return u.Host.ToLowerInvariant();
            }
            if (Uri.TryCreate(Url, UriKind.Absolute, out var u2) && !string.IsNullOrEmpty(u2.Host))
            {
                return u2.Host.ToLowerInvariant();
            }
            return string.Empty;
        }
    }
}

/// <summary>Outcome of matching one request against the filter engine.</summary>
public enum FilterDecision
{
    NoMatch = 0,
    Block = 1,
    Allow = 2 // matched an @@ exception rule
}

public sealed record NetworkMatchResult(
    FilterDecision Decision,
    string? RuleText,
    string? ListId,
    bool Important)
{
    public static readonly NetworkMatchResult NoOp = new(FilterDecision.NoMatch, null, null, false);

    public bool IsBlocked => Decision == FilterDecision.Block;
    public bool IsAllowed => Decision == FilterDecision.Allow;
}

/// <summary>Aggregated counters of a compiled engine.</summary>
public sealed record EngineStats(
    int NetworkRules,
    int ExceptionRules,
    int CosmeticRules,
    int CosmeticExceptionRules,
    int UnsupportedRules,
    int ParseErrors,
    int BadFilteredRules);

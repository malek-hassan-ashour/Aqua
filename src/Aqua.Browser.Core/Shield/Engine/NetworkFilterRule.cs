namespace Aqua.Browser.Core.Shield.Engine;

using System.Text.RegularExpressions;

/// <summary>A parsed network filter rule (blocking or @@ exception).</summary>
public sealed class NetworkFilterRule
{
    public required string RawText { get; init; }
    public required string Pattern { get; init; }
    public required string ListId { get; init; }
    public bool IsException { get; init; }
    public bool IsImportant { get; init; }
    public bool IsPopupOnly { get; init; }
    public bool IsBadfilter { get; init; }
    public bool MatchCase { get; init; }

    /// <summary>Default: all resource types except top-level document and popups.</summary>
    public ResourceTypeMask Mask { get; init; } = ResourceTypeMask.AllExceptDocumentAndPopup;

    /// <summary>Positive entries of $domain= (empty means no positive restriction).</summary>
    public IReadOnlySet<string> DomainAllow { get; init; } = new HashSet<string>();

    /// <summary>Negated (~) entries of $domain=.</summary>
    public IReadOnlySet<string> DomainDeny { get; init; } = new HashSet<string>();

    /// <summary>third-party option state.</summary>
    public PartyFilter Party { get; init; } = PartyFilter.Any;

    /// <summary>Longest plain token used for the index, or null for catch-all rules.</summary>
    public string? Token { get; internal set; }

    private Regex? _regex;

    private Regex Regex => _regex ??= BuildRegex(Pattern, MatchCase);

    /// <summary>Checks content-type, party and domain applicability for the given context.</summary>
    public bool AppliesTo(in NetworkRequestContext ctx)
    {
        if (ctx.IsPopup)
        {
            // Popups are document navigations: only popup/document rules apply.
            if (!IsPopupOnly && !Mask.HasFlag(ResourceTypeMask.Document))
            {
                return false;
            }
        }
        else
        {
            if (IsPopupOnly)
            {
                return false;
            }

            if (!Mask.HasFlag(ctx.Type.ToMask()))
            {
                return false;
            }
        }

        if (Party == PartyFilter.ThirdPartyOnly && !ctx.IsThirdParty)
        {
            return false;
        }

        if (Party == PartyFilter.FirstPartyOnly && ctx.IsThirdParty)
        {
            return false;
        }

        if ((DomainAllow.Count > 0 || DomainDeny.Count > 0) && !DomainOptionsMatch(ctx))
        {
            return false;
        }

        return true;
    }

    private bool DomainOptionsMatch(in NetworkRequestContext ctx)
    {
        var host = ctx.DocumentHost;
        if (DomainDeny.Count > 0 && DomainDeny.Any(d => HostMatches(d, host)))
        {
            return false;
        }

        if (DomainAllow.Count > 0 && !DomainAllow.Any(d => HostMatches(d, host)))
        {
            return false;
        }

        return true;
    }

    /// <summary>Matches the rule pattern against the request URL (already normalized).</summary>
    public bool MatchesUrl(string normalizedUrl) => Regex.IsMatch(normalizedUrl);

    private static Regex BuildRegex(string pattern, bool matchCase)
    {
        var options = matchCase
            ? RegexOptions.CultureInvariant
            : RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        var sb = new System.Text.StringBuilder(pattern.Length * 2);
        var i = 0;

        if (pattern.StartsWith("||", StringComparison.Ordinal))
        {
            // Domain anchor: match at the start of the URL's host part — after the
            // scheme, optionally past leading subdomain labels. Never matches
            // label-internal lookalikes ("notexample.com" for "||example.com").
            sb.Append(@"^[a-z0-9+\-.]+://(?:[a-z0-9\-]+\.)*");
            i = 2;
        }
        else if (pattern.Length > 0 && pattern[0] == '|')
        {
            sb.Append('^');
            i = 1;
        }

        var end = pattern.Length;
        var endAnchored = end > 0 && pattern[end - 1] == '|' && i < end - 1;
        if (endAnchored)
        {
            end--;
        }

        for (; i < end; i++)
        {
            var c = pattern[i];
            switch (c)
            {
                case '*':
                    sb.Append(".*");
                    break;
                case '^':
                    // Separator: anything except a letter/digit/underscore, or end of URL.
                    sb.Append("(?:[^a-zA-Z0-9_]|$)");
                    break;
                default:
                    sb.Append(Regex.Escape(c.ToString()));
                    break;
            }
        }

        if (endAnchored)
        {
            sb.Append('$');
        }

        return new Regex(sb.ToString(), options, TimeSpan.FromMilliseconds(100));
    }

    internal static string? ExtractLongestToken(string pattern)
    {
        var best = string.Empty;
        var current = new System.Text.StringBuilder();

        void Flush()
        {
            if (current.Length > best.Length)
            {
                best = current.ToString();
            }
            current.Clear();
        }

        foreach (var c in pattern)
        {
            if (char.IsAsciiLetterOrDigit(c) || c == '_')
            {
                current.Append(c);
            }
            else
            {
                Flush();
            }
        }

        Flush();
        return best.Length >= 3 ? best.ToLowerInvariant() : null;
    }

    private static bool HostMatches(string pattern, string host)
    {
        if (string.IsNullOrEmpty(pattern) || string.IsNullOrEmpty(host))
        {
            return false;
        }

        if (pattern.EndsWith(".*", StringComparison.Ordinal))
        {
            // TLD wildcard: example.* matches example.com / example.co.uk
            var prefix = pattern[..^2];
            return host.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase)
                || host.Equals(prefix, StringComparison.OrdinalIgnoreCase);
        }

        return host.Equals(pattern, StringComparison.OrdinalIgnoreCase)
            || host.EndsWith("." + pattern, StringComparison.OrdinalIgnoreCase);
    }
}

public enum PartyFilter
{
    Any,
    ThirdPartyOnly,
    FirstPartyOnly
}

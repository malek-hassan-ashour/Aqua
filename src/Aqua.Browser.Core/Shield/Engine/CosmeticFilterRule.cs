namespace Aqua.Browser.Core.Shield.Engine;

/// <summary>A parsed element-hiding (cosmetic) rule.</summary>
public sealed class CosmeticFilterRule
{
    public required string Selector { get; init; }

    /// <summary>Positive hosts the rule applies to (empty = generic).</summary>
    public IReadOnlySet<string> Hosts { get; init; } = new HashSet<string>();

    /// <summary>Negated hosts (~host).</summary>
    public IReadOnlySet<string> NegatedHosts { get; init; } = new HashSet<string>();

    public bool IsException { get; init; }

    public bool IsGeneric => Hosts.Count == 0;

    public bool AppliesToHost(string host)
    {
        if (string.IsNullOrEmpty(host))
        {
            return false;
        }

        if (NegatedHosts.Any(h => HostSuffixMatch(h, host)))
        {
            return false;
        }

        if (Hosts.Count == 0)
        {
            return true;
        }

        return Hosts.Any(h => HostSuffixMatch(h, host));
    }

    private static bool HostSuffixMatch(string pattern, string host) =>
        host.Equals(pattern, StringComparison.OrdinalIgnoreCase)
        || host.EndsWith("." + pattern, StringComparison.OrdinalIgnoreCase);

    /// <summary>Rejects selectors that cannot be safely injected as CSS.</summary>
    public static bool IsSafeSelector(string selector)
    {
        if (string.IsNullOrWhiteSpace(selector))
        {
            return false;
        }

        // Reject scriptlet injections.
        if (selector.Contains("+js("))
        {
            return false;
        }

        return true;
    }
}

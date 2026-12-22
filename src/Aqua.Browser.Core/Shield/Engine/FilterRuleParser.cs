namespace Aqua.Browser.Core.Shield.Engine;

/// <summary>Outcome of parsing a single filter-list line.</summary>
public enum ParsedLineKind
{
    Empty,
    Comment,
    NetworkRule,
    NetworkException,
    CosmeticRule,
    CosmeticException,
    Unsupported,
    BadFilter
}

public sealed record ParsedLine(ParsedLineKind Kind, NetworkFilterRule? NetworkRule = null,
    CosmeticFilterRule? CosmeticRule = null, string? Reason = null);

/// <summary>Parses EasyList-style filter syntax into rules.</summary>
public static class FilterRuleParser
{
    /// <summary>Parses one raw line of a filter list.</summary>
    public static ParsedLine ParseLine(string rawLine, string listId)
    {
        var line = rawLine.Trim();
        if (line.Length == 0)
        {
            return new ParsedLine(ParsedLineKind.Empty);
        }

        if (line[0] == '!' || line[0] == '[')
        {
            return new ParsedLine(ParsedLineKind.Comment);
        }

        // Cosmetic exception: host#@#selector
        var exceptionIdx = line.IndexOf("#@#", StringComparison.Ordinal);
        if (exceptionIdx >= 0)
        {
            return ParseCosmetic(line, exceptionIdx, listId, isException: true);
        }

        // Cosmetic rule: host##selector
        var cosmeticIdx = line.IndexOf("##", StringComparison.Ordinal);
        if (cosmeticIdx >= 0 && !line.StartsWith("##", StringComparison.Ordinal))
        {
            return ParseCosmetic(line, cosmeticIdx, listId, isException: false);
        }
        if (line.StartsWith("##", StringComparison.Ordinal))
        {
            // Pure generic selector "##sel"
            var selector = line[2..];
            return BuildCosmetic(selector, new HashSet<string>(), new HashSet<string>(), listId, isException: false);
        }

        // Network rule
        return ParseNetwork(line, listId);
    }

    private static ParsedLine ParseCosmetic(string line, int markerIndex, string listId, bool isException)
    {
        var hostPart = line[..markerIndex].Trim();
        var markerLen = isException ? 3 : 2;
        var rest = line[(markerIndex + markerLen)..];

        // Procedural / scriptlet / CSS injection forms: "##+js(...)", "#$#", "#?#"
        if (rest.StartsWith("+js(") || rest.Length == 0)
        {
            return new ParsedLine(ParsedLineKind.Unsupported, Reason: "scriptlet/empty cosmetic");
        }

        var selectorMarker = line[markerIndex..];
        if (selectorMarker.StartsWith("#$#", StringComparison.Ordinal)
            || selectorMarker.StartsWith("#?#", StringComparison.Ordinal)
            || selectorMarker.StartsWith("#@%", StringComparison.Ordinal))
        {
            return new ParsedLine(ParsedLineKind.Unsupported, Reason: "CSS-injection/procedural cosmetic");
        }

        var (positive, negated) = ParseHostList(hostPart);
        return BuildCosmetic(rest, positive, negated, listId, isException);
    }

    private static ParsedLine BuildCosmetic(string selector, IReadOnlySet<string> hosts,
        IReadOnlySet<string> negated, string listId, bool isException)
    {
        if (!CosmeticFilterRule.IsSafeSelector(selector))
        {
            return new ParsedLine(ParsedLineKind.Unsupported, Reason: "unsafe selector");
        }

        return new ParsedLine(
            isException ? ParsedLineKind.CosmeticException : ParsedLineKind.CosmeticRule,
            CosmeticRule: new CosmeticFilterRule
            {
                Selector = selector,
                Hosts = hosts,
                NegatedHosts = negated,
                IsException = isException
            });
    }

    private static ParsedLine ParseNetwork(string line, string listId)
    {
        var isException = line.StartsWith("@@", StringComparison.Ordinal);
        var body = isException ? line[2..] : line;

        if (string.IsNullOrWhiteSpace(body))
        {
            return new ParsedLine(ParsedLineKind.Unsupported, Reason: "empty body");
        }

        var pattern = body;
        string? optionsPart = null;

        var dollar = body.LastIndexOf('$');
        if (dollar > 0 && dollar < body.Length - 1)
        {
            var candidate = body[(dollar + 1)..];
            if (LooksLikeOptions(candidate))
            {
                pattern = body[..dollar];
                optionsPart = candidate;
            }
        }

        // Positive type options REPLACE the default set; negated types subtract from it.
        var mask = ResourceTypeMask.None;
        var negatedBits = ResourceTypeMask.None;
        var hasPositiveTypes = false;
        var party = PartyFilter.Any;
        var important = false;
        var badfilter = false;
        var popup = false;
        var matchCase = false;
        var unsupported = false;
        string? unsupportedReason = null;
        var domainAllow = new HashSet<string>();
        var domainDeny = new HashSet<string>();

        if (optionsPart is not null)
        {
            foreach (var rawToken in optionsPart.Split(','))
            {
                var token = rawToken.Trim();
                if (token.Length == 0)
                {
                    continue;
                }

                if (token.StartsWith("domain=", StringComparison.Ordinal))
                {
                    var list = token["domain=".Length..];
                    foreach (var d in list.Split('|'))
                    {
                        var entry = d.Trim().ToLowerInvariant();
                        if (entry.Length == 0)
                        {
                            continue;
                        }
                        if (entry.StartsWith('~'))
                        {
                            domainDeny.Add(entry[1..]);
                        }
                        else
                        {
                            domainAllow.Add(entry);
                        }
                    }
                    continue;
                }

                switch (token)
                {
                    case "important": important = true; break;
                    case "badfilter": badfilter = true; break;
                    case "match-case": matchCase = true; break;
                    case "popup": popup = true; mask |= ResourceTypeMask.Document; break;
                    case "third-party":
                    case "3rd-party": party = PartyFilter.ThirdPartyOnly; break;
                    case "~third-party":
                    case "1st-party":
                    case "first-party": party = PartyFilter.FirstPartyOnly; break;
                    case "ghide":
                    case "generichide": break; // cosmetic marker; engine tracks per-host generics
                    case "elemhide":
                    case "specifichide":
                    case "inline-font":
                    case "inline-script":
                    case "ehide":
                    case "shide": break; // cosmetic markers on network rules: no effect here
                    case "script": mask |= ResourceTypeMask.Script; hasPositiveTypes = true; break;
                    case "image": mask |= ResourceTypeMask.Image; hasPositiveTypes = true; break;
                    case "stylesheet": mask |= ResourceTypeMask.Stylesheet; hasPositiveTypes = true; break;
                    case "object":
                    case "object-subrequest": mask |= ResourceTypeMask.Object; hasPositiveTypes = true; break;
                    case "subdocument": mask |= ResourceTypeMask.SubDocument; hasPositiveTypes = true; break;
                    case "xmlhttprequest":
                    case "xhr": mask |= ResourceTypeMask.XmlHttpRequest; hasPositiveTypes = true; break;
                    case "ping": mask |= ResourceTypeMask.Ping; hasPositiveTypes = true; break;
                    case "websocket": mask |= ResourceTypeMask.WebSocket; hasPositiveTypes = true; break;
                    case "media": mask |= ResourceTypeMask.Media; hasPositiveTypes = true; break;
                    case "font": mask |= ResourceTypeMask.Font; hasPositiveTypes = true; break;
                    case "other": mask |= ResourceTypeMask.Other; hasPositiveTypes = true; break;
                    case "document":
                    case "doc": mask |= ResourceTypeMask.Document; hasPositiveTypes = true; break;
                    case "~script": negatedBits |= ResourceTypeMask.Script; break;
                    case "~image": negatedBits |= ResourceTypeMask.Image; break;
                    case "~stylesheet": negatedBits |= ResourceTypeMask.Stylesheet; break;
                    case "~object": negatedBits |= ResourceTypeMask.Object; break;
                    case "~subdocument": negatedBits |= ResourceTypeMask.SubDocument; break;
                    case "~xmlhttprequest": negatedBits |= ResourceTypeMask.XmlHttpRequest; break;
                    case "~media": negatedBits |= ResourceTypeMask.Media; break;
                    case "~font": negatedBits |= ResourceTypeMask.Font; break;
                    case "~ping": negatedBits |= ResourceTypeMask.Ping; break;
                    case "~websocket": negatedBits |= ResourceTypeMask.WebSocket; break;
                    case "~other": negatedBits |= ResourceTypeMask.Other; break;
                    default:
                        // csp=, removeparam=, redirect=, redirect-rule=, dnstype=, header=...
                        unsupported = true;
                        unsupportedReason = "unsupported option: " + token;
                        break;
                }
            }
        }

        if (unsupported)
        {
            return new ParsedLine(ParsedLineKind.Unsupported, Reason: unsupportedReason);
        }

        if (pattern.Length == 0)
        {
            return new ParsedLine(ParsedLineKind.Unsupported, Reason: "empty pattern");
        }

        // Final mask: positive options replace the default; otherwise apply the default
        // (all except top-level documents and popups) and subtract negated types.
        var effectiveMask = hasPositiveTypes
            ? mask
            : (ResourceTypeMask.AllExceptDocumentAndPopup | (mask & ResourceTypeMask.Document)) & ~negatedBits;

        return new ParsedLine(
            badfilter ? ParsedLineKind.BadFilter : isException ? ParsedLineKind.NetworkException : ParsedLineKind.NetworkRule,
            NetworkRule: new NetworkFilterRule
            {
                RawText = line,
                Pattern = pattern,
                ListId = listId,
                IsException = isException,
                IsImportant = important,
                IsPopupOnly = popup,
                IsBadfilter = badfilter,
                MatchCase = matchCase,
                Mask = effectiveMask,
                Party = party,
                DomainAllow = domainAllow,
                DomainDeny = domainDeny
            });
    }

    private static bool LooksLikeOptions(string candidate)
    {
        // Option lists carry no URL characters; a pattern containing a literal '$'
        // would have '/', ':' or '%' in its tail.
        foreach (var c in candidate)
        {
            if (c is '/' or ':' or '%' or '\\')
            {
                return false;
            }
        }

        if (candidate.Contains('='))
        {
            return true;
        }

        return candidate.Split(',').All(t => t.Trim() is
            "important" or "badfilter" or "match-case" or "popup" or "third-party" or "~third-party"
            or "1st-party" or "first-party" or "script" or "image" or "stylesheet" or "object"
            or "object-subrequest" or "subdocument" or "xmlhttprequest" or "ping" or "websocket"
            or "media" or "font" or "other" or "document" or "doc" or "ghide" or "generichide"
            or "elemhide" or "specifichide" or "ehide" or "shide");
    }

    private static (IReadOnlySet<string> positive, IReadOnlySet<string> negated) ParseHostList(string hostPart)
    {
        var positive = new HashSet<string>();
        var negated = new HashSet<string>();
        if (string.IsNullOrWhiteSpace(hostPart))
        {
            return (positive, negated);
        }

        foreach (var raw in hostPart.Split(','))
        {
            var entry = raw.Trim().ToLowerInvariant();
            if (entry.Length == 0)
            {
                continue;
            }
            if (entry.StartsWith('~'))
            {
                negated.Add(entry[1..]);
            }
            else
            {
                positive.Add(entry);
            }
        }

        return (positive, negated);
    }
}

namespace Aqua.Browser.Core.Shield.Engine;

using System.Text;

/// <summary>
/// Compiled ad/tracker filter engine supporting the practical EasyList network subset
/// plus element-hiding selectors. Immutable after compilation; safe for concurrent matching.
/// </summary>
public sealed class AdblockEngine
{
    private readonly List<NetworkFilterRule> _rules = [];
    private readonly Dictionary<string, List<NetworkFilterRule>> _tokenIndex = new(StringComparer.Ordinal);
    private readonly List<NetworkFilterRule> _catchAllRules = [];
    private readonly List<CosmeticFilterRule> _cosmeticRules = [];
    private readonly List<CosmeticFilterRule> _cosmeticExceptions = [];
    private readonly HashSet<string> _badTexts = new(StringComparer.Ordinal);
    private int _parseErrors;
    private int _unsupported;

    private AdblockEngine()
    {
    }

    /// <summary>Compiles one list.</summary>
    public static AdblockEngine Compile(string listId, IEnumerable<string> lines) =>
        Compile([(listId, lines)]);

    /// <summary>Compiles multiple lists into one engine. Rules keep their list id for diagnostics.</summary>
    public static AdblockEngine Compile(IReadOnlyList<(string listId, IEnumerable<string> lines)> sources)
    {
        var engine = new AdblockEngine();

        foreach (var (listId, lines) in sources)
        {
            foreach (var rawLine in lines)
            {
                engine.AddLine(listId, rawLine);
            }
        }

        engine.FinalizeCompile();
        return engine;
    }

    private void AddLine(string listId, string rawLine)
    {
        try
        {
            var parsed = FilterRuleParser.ParseLine(rawLine, listId);
            switch (parsed.Kind)
            {
                case ParsedLineKind.Empty:
                case ParsedLineKind.Comment:
                    break;

                case ParsedLineKind.NetworkRule:
                case ParsedLineKind.NetworkException:
                case ParsedLineKind.BadFilter:
                {
                    var rule = parsed.NetworkRule!;
                    _rules.Add(rule);
                    break;
                }

                case ParsedLineKind.CosmeticRule:
                {
                    var cosmetic = parsed.CosmeticRule!;
                    _cosmeticRules.Add(cosmetic);
                    break;
                }

                case ParsedLineKind.CosmeticException:
                {
                    var cosmetic = parsed.CosmeticRule!;
                    _cosmeticExceptions.Add(cosmetic);
                    break;
                }

                case ParsedLineKind.Unsupported:
                    _unsupported++;
                    break;
            }
        }
        catch
        {
            _parseErrors++;
        }
    }

    private void FinalizeCompile()
    {
        // Collect $badfilter texts, then drop the disabled rules and the badfilters themselves.
        foreach (var rule in _rules.Where(r => r.IsBadfilter))
        {
            var text = rule.RawText;
            var idx = text.IndexOf("badfilter", StringComparison.Ordinal);
            if (idx < 0)
            {
                _badTexts.Add(text.Trim());
                continue;
            }

            // Remove the option together with its separator comma, then a lone '$'.
            var start = idx;
            if (start > 0 && text[start - 1] == ',')
            {
                start--;
            }

            var end = idx + "badfilter".Length;
            if (end < text.Length && text[end] == ',')
            {
                end++;
            }

            var cleaned = (text[..start] + text[end..]).Trim();
            if (cleaned.EndsWith('$'))
            {
                cleaned = cleaned[..^1];
            }

            _badTexts.Add(cleaned);
        }

        var survivors = _rules
            .Where(r => !r.IsBadfilter && !_badTexts.Contains(r.RawText.Trim()))
            .ToList();

        _rules.Clear();
        _tokenIndex.Clear();
        _catchAllRules.Clear();

        foreach (var rule in survivors)
        {
            _rules.Add(rule);
            var token = NetworkFilterRule.ExtractLongestToken(rule.Pattern);
            if (token is null)
            {
                _catchAllRules.Add(rule);
            }
            else
            {
                if (!_tokenIndex.TryGetValue(token, out var bucket))
                {
                    bucket = [];
                    _tokenIndex[token] = bucket;
                }
                bucket.Add(rule);
            }
        }
    }

    /// <summary>Matches a request against all applicable rules. Thread-safe after compilation.</summary>
    public NetworkMatchResult MatchNetworkRequest(NetworkRequestContext ctx)
    {
        var url = ctx.Url.ToLowerInvariant();
        NetworkFilterRule? importantBlock = null, block = null, importantException = null, exception = null;

        foreach (var rule in CollectCandidates(url))
        {
            if (!rule.AppliesTo(ctx))
            {
                continue;
            }

            if (!rule.MatchesUrl(url))
            {
                continue;
            }

            if (rule.IsException)
            {
                if (rule.IsImportant)
                {
                    importantException ??= rule;
                }
                else
                {
                    exception ??= rule;
                }
            }
            else
            {
                if (rule.IsImportant)
                {
                    importantBlock ??= rule;
                }
                else
                {
                    block ??= rule;
                }
            }
        }

        // Precedence: important exception > important block > exception > block.
        if (importantException is not null)
        {
            return new NetworkMatchResult(FilterDecision.Allow, importantException.RawText, importantException.ListId, true);
        }
        if (importantBlock is not null)
        {
            return new NetworkMatchResult(FilterDecision.Block, importantBlock.RawText, importantBlock.ListId, true);
        }
        if (exception is not null)
        {
            return new NetworkMatchResult(FilterDecision.Allow, exception.RawText, exception.ListId, false);
        }
        if (block is not null)
        {
            return new NetworkMatchResult(FilterDecision.Block, block.RawText, block.ListId, false);
        }

        return NetworkMatchResult.NoOp;
    }

    private List<NetworkFilterRule> CollectCandidates(string url)
    {
        var result = new List<NetworkFilterRule>(_catchAllRules.Count + 8);
        var seen = new HashSet<NetworkFilterRule>();
        foreach (var rule in _catchAllRules)
        {
            result.Add(rule);
            seen.Add(rule);
        }

        // A rule can only match if its longest plain token appears in the URL.
        var current = new StringBuilder();
        foreach (var c in url)
        {
            if (char.IsAsciiLetterOrDigit(c) || c == '_')
            {
                current.Append(c);
            }
            else
            {
                Drain(current, seen, result);
            }
        }

        Drain(current, seen, result);
        return result;

        void Drain(StringBuilder token, HashSet<NetworkFilterRule> seenSet, List<NetworkFilterRule> into)
        {
            if (token.Length >= 3 && _tokenIndex.TryGetValue(token.ToString(), out var bucket))
            {
                foreach (var rule in bucket)
                {
                    if (seenSet.Add(rule))
                    {
                        into.Add(rule);
                    }
                }
            }

            token.Clear();
        }
    }

    /// <summary>
    /// All element-hiding selectors that apply to a page host: host-specific plus generic,
    /// minus the selectors whitelisted by host-specific cosmetic exceptions.
    /// </summary>
    public IReadOnlyList<string> GetCosmeticSelectors(string host)
    {
        if (string.IsNullOrEmpty(host))
        {
            return [];
        }

        host = host.ToLowerInvariant();

        var applicable = new List<string>();
        foreach (var rule in _cosmeticRules)
        {
            if (rule.AppliesToHost(host))
            {
                applicable.Add(rule.Selector);
            }
        }

        if (applicable.Count == 0)
        {
            return applicable;
        }

        var exceptions = _cosmeticExceptions
            .Where(e => e.AppliesToHost(host))
            .Select(e => e.Selector)
            .ToHashSet(StringComparer.Ordinal);

        if (exceptions.Count > 0)
        {
            applicable.RemoveAll(s => exceptions.Contains(s));
        }

        return applicable;
    }

    public EngineStats Stats => new(
        NetworkRules: _rules.Count(r => !r.IsException),
        ExceptionRules: _rules.Count(r => r.IsException),
        CosmeticRules: _cosmeticRules.Count,
        CosmeticExceptionRules: _cosmeticExceptions.Count,
        UnsupportedRules: _unsupported,
        ParseErrors: _parseErrors,
        BadFilteredRules: _rules.Count(r => r.IsBadfilter) + _badTexts.Count);
}

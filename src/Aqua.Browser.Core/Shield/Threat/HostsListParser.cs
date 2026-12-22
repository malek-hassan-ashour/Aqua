namespace Aqua.Browser.Core.Shield.Threat;

/// <summary>Parses hosts-file format lists into adblock rule lines.</summary>
public static class HostsListParser
{
    /// <summary>
    /// Converts hosts-file lines ("127.0.0.0 ads.example.com" or bare domains)
    /// into "||domain^" filter lines usable by the adblock engine.
    /// </summary>
    public static IEnumerable<string> ToFilterLines(IEnumerable<string> hostsLines)
    {
        foreach (var rawLine in hostsLines)
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line[0] == '#' || line[0] == '!')
            {
                continue;
            }

            // Strip comments at end of line.
            var hash = line.IndexOf('#');
            if (hash > 0)
            {
                line = line[..hash].Trim();
            }

            var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                var candidate = part.Trim().ToLowerInvariant();
                if (candidate.Length == 0)
                {
                    continue;
                }

                if (candidate is "localhost" or "0.0.0.0" or "127.0.0.1" or "::1" or "broadcasthost")
                {
                    continue;
                }

                if (candidate.Contains('/'))
                {
                    continue;
                }

                // Skip IP literals (IPv4 all digits/dots; IPv6 contains ':').
                if (candidate.All(c => char.IsDigit(c) || c == '.') && candidate.Contains('.'))
                {
                    continue;
                }

                if (candidate.Contains(':'))
                {
                    continue;
                }

                // A domain token (letters, digits, dots, hyphens).
                var ok = candidate.Length > 0 && candidate.All(c =>
                    char.IsAsciiLetterOrDigit(c) || c is '.' or '-');
                if (ok && candidate.Contains('.'))
                {
                    yield return "||" + candidate + "^";
                }
            }
        }
    }
}

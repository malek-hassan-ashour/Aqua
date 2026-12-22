namespace Aqua.Browser.Services.Settings;

using Data;
using Microsoft.Data.Sqlite;

public sealed record SiteException(string Host, string Scope, long CreatedAtUnixMs);

/// <summary>Per-site Aqua Shield exceptions, checked before any engine evaluation.</summary>
public sealed class SiteExceptionService(AppDatabase db)
{
    /// <summary>Scope for a full exception: ads, trackers, popups, redirects, all.</summary>
    public const string ScopeAll = "all";

    public void Add(string host, string scope)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        db.Execute(
            """
            INSERT INTO site_exceptions (host, scope, created_at) VALUES ($h, $s, $ts)
            ON CONFLICT(host) DO UPDATE SET scope = excluded.scope
            """,
            new SqliteParameter("$h", host.ToLowerInvariant()),
            new SqliteParameter("$s", scope),
            new SqliteParameter("$ts", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
    }

    public void Remove(string host) =>
        db.Execute("DELETE FROM site_exceptions WHERE host = $h",
            new SqliteParameter("$h", host.ToLowerInvariant()));

    public List<SiteException> ListAll() =>
        db.Query(
            "SELECT host, scope, created_at FROM site_exceptions ORDER BY host",
            r => new SiteException(r.GetString(0), r.GetString(1), r.GetInt64(2)));

    /// <summary>True when the host is excepted for the given category or for all.</summary>
    public bool IsExcepted(string host, string category) =>
        Convert.ToInt64(db.Scalar(
            """
            SELECT COUNT(*) FROM site_exceptions
            WHERE host = $h AND (scope = 'all' OR scope = $c)
            """,
            new SqliteParameter("$h", (host ?? string.Empty).ToLowerInvariant()),
            new SqliteParameter("$c", category)) ?? 0L) > 0;
}

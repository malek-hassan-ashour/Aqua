namespace Aqua.Browser.Services.Data;

using Microsoft.Data.Sqlite;

public sealed record HistoryEntry(long Id, string Url, string Title, long VisitedAtUnixMs);

/// <summary>Local browsing history. Private-mode visits are never recorded.</summary>
public sealed class HistoryService(AppDatabase db)
{
    private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    /// <summary>Records a page visit. Callers must skip private tabs and internal pages.</summary>
    public void AddVisit(string url, string title)
    {
        if (string.IsNullOrWhiteSpace(url) || url.StartsWith("aqua://", StringComparison.Ordinal)
            || url.StartsWith("about:", StringComparison.Ordinal))
        {
            return;
        }

        db.Execute(
            "INSERT INTO history (url, title, visited_at) VALUES ($url, $title, $ts)",
            new SqliteParameter("$url", url),
            new SqliteParameter("$title", title ?? string.Empty),
            new SqliteParameter("$ts", NowMs()));
    }

    public List<HistoryEntry> Recent(int limit = 100)
    {
        return db.Query(
            "SELECT id, url, title, visited_at FROM history ORDER BY visited_at DESC LIMIT $limit",
            Map,
            new SqliteParameter("$limit", limit));
    }

    public List<HistoryEntry> Search(string query, int limit = 100)
    {
        var like = "%" + (query ?? string.Empty).Trim() + "%";
        return db.Query(
            """
            SELECT id, url, title, visited_at FROM history
            WHERE url LIKE $q OR title LIKE $q
            ORDER BY visited_at DESC LIMIT $limit
            """,
            Map,
            new SqliteParameter("$q", like),
            new SqliteParameter("$limit", limit));
    }

    public void DeleteEntry(long id) =>
        db.Execute("DELETE FROM history WHERE id = $id", new SqliteParameter("$id", id));

    public long ClearAll()
    {
        db.Execute("DELETE FROM history");
        return Convert.ToInt64(db.Scalar("SELECT changes()") ?? 0L);
    }

    public long Count() =>
        Convert.ToInt64(db.Scalar("SELECT COUNT(*) FROM history") ?? 0L);

    private static HistoryEntry Map(SqliteDataReader r) => new(
        r.GetInt64(0), r.GetString(1), r.IsDBNull(2) ? string.Empty : r.GetString(2), r.GetInt64(3));
}

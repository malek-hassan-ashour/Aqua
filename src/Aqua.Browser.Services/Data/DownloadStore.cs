namespace Aqua.Browser.Services.Data;

using Microsoft.Data.Sqlite;

public sealed record DownloadRecord(
    long Id,
    string Url,
    string FileName,
    string FilePath,
    long TotalBytes,
    long ReceivedBytes,
    string State,
    long StartedAtUnixMs,
    long? CompletedAtUnixMs);

/// <summary>Persistent download records (real downloads handled by WebView2).</summary>
public sealed class DownloadStore(AppDatabase db)
{
    public long Add(string url, string fileName, string filePath, long totalBytes)
    {
        db.Execute(
            """
            INSERT INTO downloads (url, file_name, file_path, total_bytes, received_bytes, state, started_at)
            VALUES ($url, $name, $path, $total, 0, 'in_progress', $ts)
            """,
            new SqliteParameter("$url", url),
            new SqliteParameter("$name", fileName),
            new SqliteParameter("$path", filePath),
            new SqliteParameter("$total", totalBytes),
            new SqliteParameter("$ts", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        return db.LastInsertRowId();
    }

    public void UpdateProgress(long id, long receivedBytes) =>
        db.Execute("UPDATE downloads SET received_bytes = $bytes WHERE id = $id",
            new SqliteParameter("$bytes", receivedBytes),
            new SqliteParameter("$id", id));

    /// <summary>Updates received and (when known) total bytes for a live download.</summary>
    public void UpdateBytes(long id, long receivedBytes, long totalBytes) =>
        db.Execute(
            "UPDATE downloads SET received_bytes = $bytes, " +
            "total_bytes = CASE WHEN $total > 0 THEN $total ELSE total_bytes END WHERE id = $id",
            new SqliteParameter("$bytes", receivedBytes),
            new SqliteParameter("$total", totalBytes),
            new SqliteParameter("$id", id));

    public void UpdateState(long id, string state, long? receivedBytes = null)
    {
        var completed = state is "completed" or "interrupted" or "cancelled"
            ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            : (long?)null;

        db.Execute(
            """
            UPDATE downloads SET state = $state,
                received_bytes = COALESCE($bytes, received_bytes),
                completed_at = COALESCE($completed, completed_at)
            WHERE id = $id
            """,
            new SqliteParameter("$state", state),
            new SqliteParameter("$bytes", receivedBytes.HasValue ? receivedBytes : DBNull.Value),
            new SqliteParameter("$completed", completed.HasValue ? completed : DBNull.Value),
            new SqliteParameter("$id", id));
    }

    public List<DownloadRecord> ListAll(int limit = 200) =>
        db.Query(
            """
            SELECT id, url, file_name, file_path, total_bytes, received_bytes, state, started_at, completed_at
            FROM downloads ORDER BY started_at DESC LIMIT $limit
            """,
            Map,
            new SqliteParameter("$limit", limit));

    public void Remove(long id) =>
        db.Execute("DELETE FROM downloads WHERE id = $id", new SqliteParameter("$id", id));

    private static DownloadRecord Map(SqliteDataReader r) => new(
        r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3),
        r.GetInt64(4), r.GetInt64(5), r.GetString(6), r.GetInt64(7),
        r.IsDBNull(8) ? null : r.GetInt64(8));
}

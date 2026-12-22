namespace Aqua.Browser.Services.Data;

using Microsoft.Data.Sqlite;

/// <summary>Forward-only schema migrations driven by PRAGMA user_version.</summary>
public static class SchemaMigrations
{
    private static readonly (int Version, string[] Statements)[] Migrations =
    [
        (1, new string[]
        {
            """
            CREATE TABLE IF NOT EXISTS meta (
                key TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS history (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                url TEXT NOT NULL,
                title TEXT NOT NULL DEFAULT '',
                visited_at INTEGER NOT NULL
            );
            """,
            "CREATE INDEX IF NOT EXISTS idx_history_visited ON history(visited_at DESC);",
            "CREATE INDEX IF NOT EXISTS idx_history_url ON history(url);",
            """
            CREATE TABLE IF NOT EXISTS bookmarks (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                parent_id INTEGER REFERENCES bookmarks(id) ON DELETE SET NULL,
                title TEXT NOT NULL,
                url TEXT NOT NULL,
                position INTEGER NOT NULL DEFAULT 0,
                is_folder INTEGER NOT NULL DEFAULT 0,
                created_at INTEGER NOT NULL
            );
            """,
            "CREATE INDEX IF NOT EXISTS idx_bookmarks_parent ON bookmarks(parent_id);",
            """
            CREATE TABLE IF NOT EXISTS downloads (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                url TEXT NOT NULL,
                file_name TEXT NOT NULL,
                file_path TEXT NOT NULL,
                total_bytes INTEGER NOT NULL DEFAULT 0,
                received_bytes INTEGER NOT NULL DEFAULT 0,
                state TEXT NOT NULL DEFAULT 'in_progress',
                started_at INTEGER NOT NULL,
                completed_at INTEGER
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS settings (
                key TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS site_exceptions (
                host TEXT PRIMARY KEY,
                scope TEXT NOT NULL,
                created_at INTEGER NOT NULL
            );
            """
        })
    ];

    public static void Apply(SqliteConnection connection, object sync)
    {
        lock (sync)
        {
            var current = GetUserVersion(connection);
            foreach (var (version, statements) in Migrations)
            {
                if (version <= current)
                {
                    continue;
                }

                using var tx = connection.BeginTransaction();
                foreach (var sql in statements)
                {
                    using var cmd = connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = sql;
                    _ = cmd.ExecuteNonQuery();
                }

                using var setVersion = connection.CreateCommand();
                setVersion.Transaction = tx;
                setVersion.CommandText = $"PRAGMA user_version = {version}";
                _ = setVersion.ExecuteNonQuery();

                tx.Commit();
                current = version;
            }
        }
    }

    private static int GetUserVersion(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "PRAGMA user_version";
        return Convert.ToInt32(cmd.ExecuteScalar()!);
    }
}

namespace Aqua.Browser.Services.Data;

using Microsoft.Data.Sqlite;

/// <summary>
/// The single local database for history, bookmarks, downloads, settings and
/// per-site exceptions. One connection guarded by a lock is plenty for a browser's
/// write volume; WAL mode keeps reads and writes non-blocking.
/// </summary>
public sealed class AppDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly object _sync = new();

    public AppDatabase(string databasePath)
    {
        var directory = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString());
        _connection.Open();

        using (var pragma = _connection.CreateCommand())
        {
            pragma.CommandText = """
                PRAGMA journal_mode = WAL;
                PRAGMA synchronous = NORMAL;
                PRAGMA foreign_keys = ON;
                """;
            _ = pragma.ExecuteNonQuery();
        }

        SchemaMigrations.Apply(_connection, _sync);
    }

    public int UserVersion
    {
        get
        {
            lock (_sync)
            {
                using var cmd = _connection.CreateCommand();
                cmd.CommandText = "PRAGMA user_version";
                return Convert.ToInt32(cmd.ExecuteScalar()!);
            }
        }
    }

    public void Execute(string sql, params SqliteParameter[] parameters)
    {
        lock (_sync)
        {
            using var cmd = CreateCommand(sql, parameters);
            _ = cmd.ExecuteNonQuery();
        }
    }

    public object? Scalar(string sql, params SqliteParameter[] parameters)
    {
        lock (_sync)
        {
            using var cmd = CreateCommand(sql, parameters);
            return cmd.ExecuteScalar();
        }
    }

    public List<T> Query<T>(string sql, Func<SqliteDataReader, T> map, params SqliteParameter[] parameters)
    {
        var results = new List<T>();
        lock (_sync)
        {
            using var cmd = CreateCommand(sql, parameters);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(map(reader));
            }
        }

        return results;
    }

    public long LastInsertRowId()
    {
        lock (_sync)
        {
            using var cmd = _connection.CreateCommand();
            cmd.CommandText = "SELECT last_insert_rowid()";
            return Convert.ToInt64(cmd.ExecuteScalar()!);
        }
    }

    /// <summary>Executes several statements inside one transaction.</summary>
    public void ExecuteInTransaction(string[] statements)
    {
        lock (_sync)
        {
            using var tx = _connection.BeginTransaction();
            foreach (var sql in statements)
            {
                using var cmd = _connection.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = sql;
                _ = cmd.ExecuteNonQuery();
            }

            tx.Commit();
        }
    }

    private SqliteCommand CreateCommand(string sql, SqliteParameter[] parameters)
    {
        var cmd = _connection.CreateCommand();
        cmd.CommandText = sql;
        if (parameters is { Length: > 0 })
        {
            cmd.Parameters.AddRange(parameters);
        }

        return cmd;
    }

    public void Dispose() => _connection.Dispose();
}

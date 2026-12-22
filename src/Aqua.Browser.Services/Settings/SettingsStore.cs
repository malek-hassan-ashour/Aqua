namespace Aqua.Browser.Services.Settings;

using System.Text.Json;
using Data;
using Microsoft.Data.Sqlite;

/// <summary>Loads/saves AppSettings to the local database as JSON.</summary>
public sealed class SettingsStore
{
    private const string Key = "app-settings";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    private readonly object _sync = new();
    private readonly AppDatabase _db;

    public AppSettings Settings { get; private set; }

    public SettingsStore(AppDatabase db)
    {
        _db = db;
        Settings = Load();
    }

    /// <summary>Saves the settings document atomically (single-row upsert).</summary>
    public void Save(AppSettings settings)
    {
        lock (_sync)
        {
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            _db.Execute(
                """
                INSERT INTO settings (key, value) VALUES ($k, $v)
                ON CONFLICT(key) DO UPDATE SET value = excluded.value
                """,
                new SqliteParameter("$k", Key),
                new SqliteParameter("$v", json));
            Settings = settings;
        }
    }

    /// <summary>Persists a mutable edit and returns the stored instance.</summary>
    public AppSettings Mutate(Action<AppSettings> change)
    {
        lock (_sync)
        {
            var copy = JsonSerializer.Deserialize<AppSettings>(
                JsonSerializer.Serialize(Settings, JsonOptions), JsonOptions) ?? new AppSettings();
            change(copy);
            Save(copy);
            return Settings;
        }
    }

    private AppSettings Load()
    {
        try
        {
            var raw = _db.Scalar("SELECT value FROM settings WHERE key = $k", new SqliteParameter("$k", Key)) as string;
            if (!string.IsNullOrEmpty(raw))
            {
                return JsonSerializer.Deserialize<AppSettings>(raw, JsonOptions) ?? new AppSettings();
            }
        }
        catch
        {
            // Corrupt settings document: fall back to defaults rather than failing startup.
        }

        return new AppSettings();
    }
}

namespace Aqua.Browser.Infrastructure.IO;

/// <summary>Filesystem layout of Aqua's local data. All data stays on the user's machine.</summary>
public sealed class AppPaths
{
    public AppPaths(string baseDataDirectory)
    {
        BaseDirectory = baseDataDirectory;
        DatabasePath = Path.Combine(baseDataDirectory, "app.db");
        ListsDirectory = Path.Combine(baseDataDirectory, "lists");
        LogDirectory = Path.Combine(baseDataDirectory, "logs");
        CacheDirectory = Path.Combine(baseDataDirectory, "cache");
        FaviconsDirectory = Path.Combine(CacheDirectory, "favicons");
        WebViewDataDirectory = Path.Combine(baseDataDirectory, "webview-user-data");
        TempDirectory = Path.Combine(baseDataDirectory, "temp");
    }

    public string BaseDirectory { get; }
    public string DatabasePath { get; }
    public string ListsDirectory { get; }
    public string LogDirectory { get; }
    public string CacheDirectory { get; }
    public string FaviconsDirectory { get; }
    public string WebViewDataDirectory { get; }
    public string TempDirectory { get; }

    public string CurrentLogFilePath => Path.Combine(LogDirectory, "aqua.log");

    /// <summary>Creates the directory layout. Called once at startup.</summary>
    public void EnsureCreated()
    {
        Directory.CreateDirectory(BaseDirectory);
        Directory.CreateDirectory(ListsDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(CacheDirectory);
        Directory.CreateDirectory(FaviconsDirectory);
        Directory.CreateDirectory(TempDirectory);
    }
}

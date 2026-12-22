namespace Aqua.Browser.Desktop.Browsing;

using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Aqua.Browser.Core.Browsing;
using Aqua.Browser.Desktop.Services;
using Aqua.Browser.Desktop.Shield;
using Aqua.Browser.Services.Data;
using Aqua.Browser.Services.Settings;
using Microsoft.Extensions.Logging;

/// <summary>
/// The tab session: owns the tab collection, active tab, per-tab lifecycle and
/// session restore. All calls arrive on the UI thread (WebView2 events and
/// browser chrome both live there).
/// </summary>
public sealed partial class TabsSession : ObservableObject, IDisposable
{
    private readonly ShieldIntegration _shield;
    private readonly HistoryService _history;
    private readonly DownloadManager _downloads;
    private readonly PermissionService _permissions;
    private readonly FaviconService _favicons;
    private readonly ExternalProtocolService _externalProtocols;
    private readonly SettingsStore _settings;
    private readonly ILogger<TabsSession> _logger;

    /// <summary>Set by MainWindow: attaches the WebView into the visual tree, then initializes.</summary>
    public Func<BrowserTab, Task>? AttachTabAsync { get; set; }

    public ObservableCollection<BrowserTab> Tabs { get; } = [];

    [ObservableProperty] private BrowserTab? _activeTab;

    public string WebViewDataFolder { get; }

    public SearchProvider SearchProvider =>
        SearchProviders.GetById(_settings.Settings.SearchProviderId);

    public TabsSession(
        ShieldIntegration shield,
        HistoryService history,
        DownloadManager downloads,
        PermissionService permissions,
        FaviconService favicons,
        ExternalProtocolService externalProtocols,
        Infrastructure.IO.AppPaths appPaths,
        SettingsStore settings,
        ILogger<TabsSession> logger)
    {
        _shield = shield;
        _history = history;
        _downloads = downloads;
        _permissions = permissions;
        _favicons = favicons;
        _externalProtocols = externalProtocols;
        _settings = settings;
        _logger = logger;
        WebViewDataFolder = appPaths.WebViewDataDirectory;
    }

    // ---------- lifecycle ----------

    public BrowserTab OpenTab(string url, bool isPrivate = false, bool activate = true)
    {
        var tab = new BrowserTab(
            _shield, _history, _downloads, _permissions, _favicons, this,
            logger: _logger, isPrivate: isPrivate);

        Tabs.Add(tab);
        if (activate || Tabs.Count == 1)
        {
            ActiveTab = tab;
        }

        _ = InitializeTabAsync(tab, url);
        return tab;
    }

    public async Task InitializeTabAsync(BrowserTab tab, string url)
    {
        try
        {
            if (AttachTabAsync is not null)
            {
                await AttachTabAsync(tab);
            }

            if (!string.IsNullOrEmpty(url))
            {
                tab.Navigate(url);
            }
            else
            {
                tab.GoHome();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("Tab initialization failed: {Message}", ex.Message);
        }
    }

    public void Select(BrowserTab tab)
    {
        ActiveTab = tab;
        TabSelected?.Invoke(tab);
    }

    public void Close(BrowserTab tab)
    {
        var index = Tabs.IndexOf(tab);
        if (index < 0)
        {
            return;
        }

        Tabs.Remove(tab);
        if (ActiveTab == tab)
        {
            ActiveTab = index < Tabs.Count ? Tabs[index] : Tabs.LastOrDefault();
            if (ActiveTab is not null)
            {
                TabSelected?.Invoke(ActiveTab);
            }
        }

        tab.Dispose();
        if (Tabs.Count == 0)
        {
            // Never leave the user with an empty shell.
            _ = OpenTab(BrowserTab.NewTabAddress);
        }
    }

    public event Action<BrowserTab>? TabSelected;

    // ---------- external protocols ----------

    public Task<bool> ExternalProtocolRequestAsync(Uri uri, bool userInitiated) =>
        _externalProtocols.RequestAsync(uri, userInitiated);

    // ---------- session restore ----------

    public void RestoreSession(AppDatabase db)
    {
        if (!_settings.Settings.RestoreSessionOnStartup)
        {
            _ = OpenTab(BrowserTab.NewTabAddress);
            return;
        }

        var urls = ReadOpenTabs(db);
        if (urls.Count == 0)
        {
            _ = OpenTab(BrowserTab.NewTabAddress);
            return;
        }

        foreach (var url in urls)
        {
            _ = OpenTab(url, activate: false);
        }
    }

    /// <summary>Persists open tab URLs (never private tabs) for next startup.</summary>
    public void PersistOpenTabs()
    {
        var urls = Tabs
            .Where(t => !t.IsPrivate)
            .Select(t => t.Address)
            .Where(a => !string.IsNullOrEmpty(a))
            .ToList();
        WriteOpenTabs(urls);
    }

    private const string MetaKey = "open-tabs";

    private static List<string> ReadOpenTabs(AppDatabase db)
    {
        try
        {
            var raw = db.Scalar("SELECT value FROM meta WHERE key = $k",
                new Microsoft.Data.Sqlite.SqliteParameter("$k", MetaKey)) as string;
            if (string.IsNullOrEmpty(raw))
            {
                return [];
            }

            return System.Text.Json.JsonSerializer.Deserialize<List<string>>(raw) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private void WriteOpenTabs(List<string> urls)
    {
        try
        {
            // Write through a small hook: AppDatabase is not owned by this class.
            SessionDatabase?.Execute(
                """
                INSERT INTO meta (key, value) VALUES ($k, $v)
                ON CONFLICT(key) DO UPDATE SET value = excluded.value
                """,
                new Microsoft.Data.Sqlite.SqliteParameter("$k", MetaKey),
                new Microsoft.Data.Sqlite.SqliteParameter(
                    "$v", System.Text.Json.JsonSerializer.Serialize(urls)));
        }
        catch (Exception ex)
        {
            _logger.LogDebug("Persisting open tabs failed: {Message}", ex.Message);
        }
    }

    public AppDatabase? SessionDatabase { get; set; }

    public void Dispose()
    {
        foreach (var tab in Tabs)
        {
            tab.Dispose();
        }

        Tabs.Clear();
    }
}

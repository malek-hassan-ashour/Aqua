namespace Aqua.Browser.Desktop;

using Aqua.Browser.Desktop.Browsing;
using Aqua.Browser.Infrastructure.IO;
using Aqua.Browser.Desktop.Services;
using Aqua.Browser.Services.Data;
using Aqua.Browser.Services.Settings;
using Aqua.Browser.Desktop.Shield;
using Aqua.Browser.Core.Shield.Lists;
using Microsoft.Extensions.Logging;

/// <summary>Starts the runtime pieces (shield, downloads, session) and shut-down order.</summary>
public sealed class AppBootstrapper(
    AppPaths paths,
    AppDatabase db,
    SettingsStore settings,
    ShieldIntegration shield,
    DownloadManager downloads,
    TabsSession session,
    TranslationService translation,
    ILogger<AppBootstrapper> logger)
{
    private bool _started;

    /// <summary>Checks the WebView2 Evergreen Runtime without claiming it is embedded.</summary>
    public (bool Ok, string Message) VerifyWebView2Runtime()
    {
        try
        {
            var version = Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString();
            if (string.IsNullOrEmpty(version))
            {
                return (false, "The WebView2 Runtime is not installed on this computer.");
            }

            logger.LogInformation("WebView2 Runtime detected: {Version}", version);
            return (true, version);
        }
        catch (Exception ex)
        {
            return (false, "Runtime check failed: " + ex.Message);
        }
    }

    public void StartSession()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        logger.LogInformation("Aqua data directory: {Directory}", paths.BaseDirectory);
        logger.LogInformation("UI language: {Language}, theme: {Theme}",
            settings.Settings.UiLanguage, settings.Settings.Theme);
        logger.LogInformation("Translation provider endpoint: {Endpoint}", translation.EndpointHost);

        // Shield first: the first navigation must already be protected.
        shield.Runtime.Initialize();
        shield.Runtime.EnginesRecompiled += () => logger.LogInformation("Shield engines recompiled");

        downloads.Reload();
        session.SessionDatabase = db;
        session.RestoreSession(db);

        _ = Task.Run(() => MaybeUpdateFilterLists());
    }

    private async Task MaybeUpdateFilterLists()
    {
        try
        {
            var lastRaw = db.Scalar("SELECT value FROM meta WHERE key = $k",
                new Microsoft.Data.Sqlite.SqliteParameter("$k", "filter-updated-at")) as string;
            var last = DateTimeOffset.TryParse(lastRaw, out var parsed) ? parsed : DateTimeOffset.MinValue;
            if (DateTimeOffset.UtcNow - last < TimeSpan.FromHours(24))
            {
                return;
            }

            logger.LogInformation("Refreshing filter lists in the background");
            var results = await shield.UpdateListsAsync();
            foreach (var result in results)
            {
                logger.LogInformation("List {Id}: {Status} ({Count} rules)", result.ListId,
                    result.Success ? "updated" : result.Error, result.RuleCount);
            }

            db.Execute(
                """
                INSERT INTO meta (key, value) VALUES ('filter-updated-at', $v)
                ON CONFLICT(key) DO UPDATE SET value = excluded.value
                """,
                new Microsoft.Data.Sqlite.SqliteParameter("$v", DateTimeOffset.UtcNow.ToString("O")));
        }
        catch (Exception ex)
        {
            logger.LogWarning("Background filter update failed (using last known good lists): {Message}", ex.Message);
        }
    }

    public void Shutdown()
    {
        session.PersistOpenTabs();
        try
        {
            db.Dispose();
        }
        catch
        {
            // Best effort.
        }
    }
}

namespace Aqua.Browser.Desktop.Shield;

using System.IO;
using Aqua.Browser.Core.Shield.Engine;
using Aqua.Browser.Core.Shield.Lists;
using Aqua.Browser.Services.Shield;
using Aqua.Browser.Services.Settings;
using Microsoft.Extensions.Logging;

/// <summary>Bridge between the WebView2 events (in BrowserTab) and ShieldRuntime.</summary>
public sealed class ShieldIntegration(
    ShieldRuntime runtime,
    SettingsStore settings,
    SiteExceptionService exceptions,
    FilterListUpdater updater,
    ILogger<ShieldIntegration> logger)
{
    public ShieldRuntime Runtime => runtime;

    public Core.Shield.Engine.NetworkMatchResult EvaluateSubresource(Core.Shield.Engine.NetworkRequestContext ctx) =>
        runtime.EvaluateSubresource(ctx);

    public (bool ads, bool trackers, bool threat) DestinationReputation(string url, string doc) =>
        runtime.DestinationReputation(url, doc);

    public IReadOnlyList<string> GetCosmeticSelectors(string host) => runtime.GetCosmeticSelectors(host);

    public void CountBlockedPopup() => runtime.CountBlockedPopup();
    public void CountBlockedRedirect() => runtime.CountBlockedRedirect();
    public void CountThreatWarning() => runtime.CountThreatWarning();

    /// <summary>Session counters for the shield panel.</summary>
    public (long Ads, long Trackers, long Popups, long Redirects, long Threats) Counters => runtime.SessionCounters;

    public EngineStats? AdsStats => runtime.AdsEngineStats;
    public EngineStats? TrackerStats => runtime.TrackerEngineStats;

    /// <summary>Honest state of the native brave/adblock-rust engine.</summary>
    public Core.Shield.Native.NativeShieldStatus NativeStatus => runtime.NativeStatus;

    /// <summary>"brave/adblock-rust" when the native engine is running, "aqua-managed" when it is not.</summary>
    public string ActiveNetworkEngine => runtime.ActiveNetworkEngine;

    // ---------- per-site exceptions ----------

    public bool IsSiteExcepted(string host) => exceptions.IsExcepted(host, "all");

    public void AddSiteException(string host)
    {
        exceptions.Add(host, SiteExceptionService.ScopeAll);
        logger.LogInformation("Site exception added: {Host}", host);
    }

    public void RemoveSiteException(string host)
    {
        exceptions.Remove(host);
        logger.LogInformation("Site exception removed: {Host}", host);
    }

    public List<SiteException> ListExceptions() => exceptions.ListAll();

    // ---------- filter list maintenance ----------

    /// <summary>Updates all enabled lists from their official sources, then reloads engines.</summary>
    public async Task<List<ListUpdateResult>> UpdateListsAsync(CancellationToken ct = default)
    {
        var results = new List<ListUpdateResult>();
        var settingsSnapshot = settings.Settings;
        var listsDir = Path.GetDirectoryName(GetType().Assembly.Location)!;

        foreach (var list in KnownLists.All)
        {
            if (list.DefaultUpdateUrl is null)
            {
                continue;
            }

            if (list.Kind == FilterListKind.Ads && !settingsSnapshot.AdBlockEnabled)
            {
                continue;
            }

            if (list.Kind == FilterListKind.Trackers && !settingsSnapshot.TrackerProtectionEnabled)
            {
                continue;
            }

            if (list.Kind == FilterListKind.Threat && !settingsSnapshot.ThreatProtectionEnabled)
            {
                continue;
            }

            var target = Path.Combine(ListDirectory(), list.Id + ".txt");
            var result = await updater.UpdateAsync(list, target, ct);
            results.Add(result);
        }

        runtime.ReloadEngines();
        return results;
    }

    private string _listsDirectory = string.Empty;

    public string ListDirectory() =>
        string.IsNullOrEmpty(_listsDirectory)
            ? _listsDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AquaBrowser", "lists")
            : _listsDirectory;

    public ListMeta? ReadListMeta(string listId) =>
        FilterListUpdater.ReadMeta(Path.Combine(ListDirectory(), listId + ".txt"));
}

namespace Aqua.Browser.Services.Shield;

using System.Text;
using System.Text.Json;
using Aqua.Browser.Core.Shield.Engine;
using Aqua.Browser.Core.Shield.Lists;
using Aqua.Browser.Core.Shield.Native;
using Aqua.Browser.Core.Shield.Policy;
using Microsoft.Extensions.Logging;
using Settings;

/// <summary>
/// Runs the compiled filter engines, applies protection profiles and per-site
/// exceptions, and keeps real counters. All blocking evidence comes from actual
/// engine matches — no fake numbers.
/// </summary>
public sealed class ShieldRuntime : IDisposable
{
    private readonly SettingsStore _settingsStore;
    private readonly SiteExceptionService _exceptions;
    private readonly string _listsDirectory;
    private readonly string _builtinListPath;
    private readonly ILogger<ShieldRuntime> _logger;
    private readonly object _engineLock = new();

    private AdblockEngine? _adsEngine;
    private AdblockEngine? _trackerEngine;
    private AdblockEngine? _threatEngine;
    private BraveAdblockNative? _nativeAds;
    private NativeShieldStatus _nativeStatus = NativeShieldStatus.Unavailable("engine not initialised yet");
    private bool _initialized;

    private long _blockedAds;
    private long _blockedTrackers;
    private long _blockedPopups;
    private long _blockedRedirects;
    private long _threatWarnings;

    /// <summary>Raised after engines were swapped in after a list update.</summary>
    public event Action? EnginesRecompiled;

    public ShieldRuntime(
        SettingsStore settingsStore,
        SiteExceptionService exceptions,
        string listsDirectory,
        string builtinListPath,
        ILogger<ShieldRuntime> logger)
    {
        _settingsStore = settingsStore;
        _exceptions = exceptions;
        _listsDirectory = listsDirectory;
        _builtinListPath = builtinListPath;
        _logger = logger;
    }

    public bool Initialized => _initialized;

    /// <summary>State of the native brave/adblock-rust engine, reported as it really is.</summary>
    public NativeShieldStatus NativeStatus => _nativeStatus;

    /// <summary>Which engine is actually evaluating network requests right now.</summary>
    public string ActiveNetworkEngine => _nativeAds is not null ? "brave/adblock-rust" : "aqua-managed";

    /// <summary>Compiles the bundled list synchronously (fast) and the heavier
    /// downloaded lists on a background thread, then swaps engines in.</summary>
    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        var settings = _settingsStore.Settings;

        // Bundled starter list: always available offline.
        var builtin = File.Exists(_builtinListPath)
            ? File.ReadLines(_builtinListPath)
            : Array.Empty<string>();
        _adsEngine = AdblockEngine.Compile(KnownLists.BuiltinListId, builtin);

        _ = Task.Run(() =>
        {
            try
            {
                ReloadEngines();
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Background engine compile failed: {Message}", ex.Message);
            }
        });

        _initialized = true;
    }

    /// <summary>Recompiles all engines from the lists on disk. Synchronous; used at
    /// startup (background), after updates, and by tests.</summary>
    public void ReloadEngines() => RecompileFromDiskEngines();

    private void RecompileFromDiskEngines()
    {
        var settings = _settingsStore.Settings;

        var adsSources = new List<(string, IEnumerable<string>)>
        {
            (KnownLists.BuiltinListId, File.Exists(_builtinListPath)
                ? File.ReadLines(_builtinListPath) : Array.Empty<string>())
        };

        var easyListPath = ListPath("easylist");
        if (File.Exists(easyListPath))
        {
            adsSources.Add(("easylist", File.ReadLines(easyListPath)));
        }

        var trackerEngine = default(AdblockEngine);
        var easyPrivacyPath = ListPath("easyprivacy");
        if (File.Exists(easyPrivacyPath))
        {
            trackerEngine = AdblockEngine.Compile("easyprivacy", File.ReadLines(easyPrivacyPath));
        }

        var threatEngine = default(AdblockEngine);
        if (settings.ThreatProtectionEnabled && !string.IsNullOrWhiteSpace(settings.ThreatListUrl))
        {
            var threatPath = ListPath("threat-hosts");
            if (File.Exists(threatPath))
            {
                var lines = Core.Shield.Threat.HostsListParser
                    .ToFilterLines(File.ReadLines(threatPath));
                threatEngine = AdblockEngine.Compile("threat-hosts", lines);
            }
        }

        var adsEngine = AdblockEngine.Compile(adsSources);
        var (nativeAds, nativeStatus) = BuildNativeEngine(adsSources);

        BraveAdblockNative? previousNative;
        lock (_engineLock)
        {
            previousNative = _nativeAds;
            _adsEngine = adsEngine;
            _trackerEngine = trackerEngine;
            _threatEngine = threatEngine;
            _nativeAds = nativeAds;
            _nativeStatus = nativeStatus;
        }

        // A concurrent check may still be inside the old engine; it is released here.
        previousNative?.Dispose();

        EnginesRecompiled?.Invoke();
        _logger.LogInformation(
            "Aqua Shield engines ready. Ads: {Ads} rules, Trackers: {Trackers} rules, Threat: {Threat} rules, Engine: {Engine}",
            adsEngine.Stats.NetworkRules,
            trackerEngine?.Stats.NetworkRules ?? 0,
            threatEngine?.Stats.NetworkRules ?? 0,
            nativeStatus.Describe());
    }

    private string ListPath(string id) => Path.Combine(_listsDirectory, id + ".txt");

    /// <summary>
    /// Evaluates one subresource request (from WebView2 WebResourceRequested).
    /// Balanced blocks third-party trackers only; Strict also blocks first-party
    /// tracker scripts, which can break sites (documented, opt-in).
    /// </summary>
    public NetworkMatchResult EvaluateSubresource(NetworkRequestContext ctx)
    {
        var settings = _settingsStore.Settings;
        var result = NetworkMatchResult.NoOp;

        if (settings.AdBlockEnabled && !IsExcepted(ctx, "ads"))
        {
            var adResult = MatchAds(ctx);
            if (adResult.IsBlocked)
            {
                _ = Interlocked.Increment(ref _blockedAds);
                return adResult;
            }
        }

        if (settings.TrackerProtectionEnabled && !IsExcepted(ctx, "trackers"))
        {
            var applies = settings.ShieldLevel == "strict" || ctx.IsThirdParty;
            if (applies)
            {
                var trackerResult = _trackerEngine?.MatchNetworkRequest(ctx) ?? NetworkMatchResult.NoOp;
                if (trackerResult.IsBlocked)
                {
                    _ = Interlocked.Increment(ref _blockedTrackers);
                    return trackerResult;
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Reputation check for a navigation destination (main-frame or new window):
    /// matches $document / $popup rules and plain domain rules of the engines.
    /// </summary>
    public (bool onAdList, bool onTrackerList, bool onThreatList) DestinationReputation(string targetUrl, string sourcePageUrl)
    {
        var popupCtx = new NetworkRequestContext(targetUrl, sourcePageUrl, ResourceType.Document, IsPopup: true);
        var plainCtx = new NetworkRequestContext(targetUrl, sourcePageUrl, ResourceType.Other);

        var settings = _settingsStore.Settings;
        var ads = false;
        var trackers = false;
        var threat = false;

        if (settings.AdBlockEnabled && !IsExceptedHost(targetUrl, "ads"))
        {
            ads = MatchesAds(popupCtx, plainCtx);
        }

        if (settings.TrackerProtectionEnabled && !IsExceptedHost(targetUrl, "trackers"))
        {
            trackers = MatchesAny(_trackerEngine, popupCtx, plainCtx);
        }

        if (settings.ThreatProtectionEnabled && !IsExceptedHost(targetUrl, "threat"))
        {
            threat = MatchesAny(_threatEngine, popupCtx, plainCtx);
        }

        return (ads, trackers, threat);
    }

    /// <summary>
    /// Ads matching runs through brave/adblock-rust when its native library loaded,
    /// and through the managed engine only when it did not.
    /// </summary>
    private NetworkMatchResult MatchAds(NetworkRequestContext ctx)
    {
        var native = _nativeAds;
        if (native is not null)
        {
            try
            {
                var decision = native.CheckNetwork(ctx.Url, ctx.DocumentUrl, MapRequestType(ctx.Type));
                if (decision.Matched && !decision.Important)
                {
                    return new NetworkMatchResult(FilterDecision.Block, null, KnownLists.BuiltinListId, false);
                }

                return decision.Important
                    ? new NetworkMatchResult(FilterDecision.Allow, null, KnownLists.BuiltinListId, true)
                    : NetworkMatchResult.NoOp;
            }
            catch (ObjectDisposedException)
            {
                // A list update swapped the engine out between the read and the call.
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Native adblock check failed, using the managed engine: {Message}", ex.Message);
            }
        }

        return _adsEngine?.MatchNetworkRequest(ctx) ?? NetworkMatchResult.NoOp;
    }

    private bool MatchesAds(NetworkRequestContext a, NetworkRequestContext b) =>
        _nativeAds is not null
            ? MatchAds(a).IsBlocked || MatchAds(b).IsBlocked
            : MatchesAny(_adsEngine, a, b);

    private static bool MatchesAny(AdblockEngine? engine, NetworkRequestContext a, NetworkRequestContext b)
    {
        if (engine is null)
        {
            return false;
        }

        return engine.MatchNetworkRequest(a).IsBlocked || engine.MatchNetworkRequest(b).IsBlocked;
    }

    private bool IsExcepted(NetworkRequestContext ctx, string category) =>
        IsExceptedHost(ctx.Url, category);

    private bool IsExceptedHost(string url, string category)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
        {
            return false;
        }

        return _exceptions.IsExcepted(uri.Host, category);
    }

    /// <summary>Cosmetic selectors for a page host (ads only; trackers do not hide elements).</summary>
    public IReadOnlyList<string> GetCosmeticSelectors(string host)
    {
        var settings = _settingsStore.Settings;
        if (!settings.AdBlockEnabled || IsExceptedHost("https://" + host, "ads"))
        {
            return [];
        }

        // brave/adblock-rust returns the site-specific selectors for a URL; generic
        // class/id rules need the live DOM class list, which Aqua does not have at
        // injection time, so the managed rule set still contributes those.
        var managed = _adsEngine?.GetCosmeticSelectors(host) ?? [];
        if (_nativeAds is null)
        {
            return managed;
        }

        var nativeSelectors = ReadNativeCosmeticSelectors(host);
        if (nativeSelectors is null || nativeSelectors.Count == 0)
        {
            return managed;
        }

        var merged = new List<string>(managed);
        var seen = new HashSet<string>(managed, StringComparer.Ordinal);
        foreach (var selector in nativeSelectors)
        {
            if (seen.Add(selector))
            {
                merged.Add(selector);
            }
        }

        return merged;
    }

    private IReadOnlyList<string>? ReadNativeCosmeticSelectors(string host)
    {
        try
        {
            var json = _nativeAds!.GetCosmeticResourcesJson("https://" + host + "/");
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("hide_selectors", out var selectors) ||
                selectors.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var list = new List<string>();
            foreach (var item in selectors.EnumerateArray())
            {
                var selector = item.GetString();
                if (!string.IsNullOrWhiteSpace(selector))
                {
                    list.Add(selector);
                }
            }

            return list;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Native cosmetic lookup failed: {Message}", ex.Message);
            return null;
        }
    }

    private (BraveAdblockNative? Engine, NativeShieldStatus Status) BuildNativeEngine(
        IReadOnlyList<(string ListId, IEnumerable<string> Lines)> sources)
    {
        try
        {
            var builder = new StringBuilder();
            var lineCount = 0;
            foreach (var (_, lines) in sources)
            {
                foreach (var line in lines)
                {
                    builder.Append(line).Append('\n');
                    lineCount++;
                }
            }

            if (!BraveAdblockNative.TryCreate(builder.ToString(), out var engine, out var error) || engine is null)
            {
                _logger.LogWarning("Native adblock engine unavailable, staying on the managed engine: {Error}", error);
                return (null, NativeShieldStatus.Unavailable(error ?? "unknown error"));
            }

            return (engine, new NativeShieldStatus(true, null, lineCount));
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Native adblock engine could not be created: {Message}", ex.Message);
            return (null, NativeShieldStatus.Unavailable(ex.GetType().Name + ": " + ex.Message));
        }
    }

    /// <summary>Maps Aqua resource types to the request types brave/adblock-rust expects.</summary>
    private static string MapRequestType(ResourceType type) => type switch
    {
        ResourceType.Document => "document",
        ResourceType.SubDocument => "subdocument",
        ResourceType.Script => "script",
        ResourceType.Stylesheet => "stylesheet",
        ResourceType.Image => "image",
        ResourceType.Object => "object",
        ResourceType.XmlHttpRequest => "xmlhttprequest",
        ResourceType.Media => "media",
        ResourceType.Font => "font",
        ResourceType.WebSocket => "websocket",
        ResourceType.Ping => "ping",
        _ => "other"
    };

    public void CountBlockedPopup() => _ = Interlocked.Increment(ref _blockedPopups);
    public void CountBlockedRedirect() => _ = Interlocked.Increment(ref _blockedRedirects);
    public void CountThreatWarning() => _ = Interlocked.Increment(ref _threatWarnings);

    public (long Ads, long Trackers, long Popups, long Redirects, long Threats) SessionCounters => (
        Interlocked.Read(ref _blockedAds),
        Interlocked.Read(ref _blockedTrackers),
        Interlocked.Read(ref _blockedPopups),
        Interlocked.Read(ref _blockedRedirects),
        Interlocked.Read(ref _threatWarnings));

    public EngineStats? AdsEngineStats => _adsEngine?.Stats;
    public EngineStats? TrackerEngineStats => _trackerEngine?.Stats;

    public void Dispose()
    {
        // Managed engines are immutable; only the native handle needs releasing.
        lock (_engineLock)
        {
            _nativeAds?.Dispose();
            _nativeAds = null;
            _nativeStatus = NativeShieldStatus.Unavailable("runtime disposed");
        }
    }
}

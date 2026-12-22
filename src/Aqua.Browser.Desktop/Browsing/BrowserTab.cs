namespace Aqua.Browser.Desktop.Browsing;

using System.Collections.Concurrent;
using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Wpf;
using Aqua.Browser.Desktop.Services;
using Aqua.Browser.Services.Data;
using Aqua.Browser.Desktop.Shield;

/// <summary>
/// One browser tab: owns a WebView2 control and wires it to Aqua's services.
/// The tab is the single integration point between WebView2 events and the
/// Aqua Shield engine, download manager, permissions and history.
/// </summary>
public sealed partial class BrowserTab : ObservableObject, IDisposable
{
    private readonly ShieldIntegration _shield;
    private readonly HistoryService _history;
    private readonly DownloadManager _downloads;
    private readonly PermissionService _permissions;
    private readonly FaviconService _favicons;
    private readonly TabsSession _session;
    private readonly ILogger _logger;

    [ObservableProperty] private string _title = "New Tab";
    [ObservableProperty] private string _address = string.Empty;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _canGoBack;
    [ObservableProperty] private bool _canGoForward;
    [ObservableProperty] private bool _isPrivate;
    [ObservableProperty] private ImageSource? _favicon;

    /// <summary>Timestamps of recent blocked requests, used for redirect-chain heuristics.</summary>
    private readonly ConcurrentQueue<DateTimeOffset> _recentBlocks = new();

    public const string NewTabAddress = "aqua://newtab";
    public const string InternalHost = "aqua.internal";
    public const string InternalNewTabUrl = "https://" + InternalHost + "/newtab.html";

    public WebView2 Web { get; }

    public bool CoreReady { get; private set; }

    public BrowserTab(
        ShieldIntegration shield,
        HistoryService history,
        DownloadManager downloads,
        PermissionService permissions,
        FaviconService favicons,
        TabsSession session,
        ILogger logger,
        bool isPrivate)
    {
        _shield = shield;
        _history = history;
        _downloads = downloads;
        _permissions = permissions;
        _favicons = favicons;
        _session = session;
        _logger = logger;
        _isPrivate = isPrivate;

        Web = new WebView2
        {
            CreationProperties = new Microsoft.Web.WebView2.Wpf.CoreWebView2CreationProperties
            {
                UserDataFolder = session.WebViewDataFolder,
                ProfileName = isPrivate ? "aqua-private" : "aqua",
                IsInPrivateModeEnabled = isPrivate
            },
            DefaultBackgroundColor = System.Drawing.Color.White
        };
    }

    public async Task InitializeAsync()
    {
        if (CoreReady)
        {
            return;
        }

        await Web.EnsureCoreWebView2Async();
        var core = Web.CoreWebView2;

        core.Settings.AreDefaultContextMenusEnabled = true;
        core.Settings.IsZoomControlEnabled = false;
        core.Settings.IsStatusBarEnabled = true;
        core.Settings.AreBrowserAcceleratorKeysEnabled = true;

        // The default download dialog never appears: DownloadManager handles
        // DownloadStarting for every tab and sets Handled = true.

        // Local internal pages: aqua.internal -> app output folder.
        var newTabFolder = Path.Combine(AppContext.BaseDirectory, "NewTab");
        if (Directory.Exists(newTabFolder))
        {
            core.SetVirtualHostNameToFolderMapping(
                InternalHost, newTabFolder,
                Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
        }

        Subscribe(core);
        SubscribeToResourceFilters(core);
        CoreReady = true;
    }

    private void SubscribeToResourceFilters(Microsoft.Web.WebView2.Core.CoreWebView2 core)
    {
        // Subresources only: the top document is governed by NavigationStarting.
        var contexts = new[]
        {
            Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Script,
            Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Stylesheet,
            Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Image,
            Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Media,
            Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Font,
            Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.XmlHttpRequest,
            Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Fetch,
            Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Ping,
            Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Other
        };
        foreach (var ctx in contexts)
        {
            core.AddWebResourceRequestedFilter("*", ctx);
        }
    }

    private void Subscribe(Microsoft.Web.WebView2.Core.CoreWebView2 core)
    {
        core.NavigationStarting += OnNavigationStarting;
        core.NavigationCompleted += OnNavigationCompleted;
        core.SourceChanged += (_, _) => Address = core.Source?.ToString() ?? string.Empty;
        core.DocumentTitleChanged += (_, _) => Title = core.DocumentTitle;
        core.HistoryChanged += (_, _) =>
        {
            CanGoBack = core.CanGoBack;
            CanGoForward = core.CanGoForward;
        };
        core.WebResourceRequested += OnWebResourceRequested;
        core.NewWindowRequested += OnNewWindowRequested;
        core.DownloadStarting += OnDownloadStarting;
        core.PermissionRequested += OnPermissionRequested;
        core.WebMessageReceived += OnWebMessageReceived;
    }

    /// <summary>Navigation entry point used by the address bar, tiles and session restore.</summary>
    public void Navigate(string url)
    {
        if (!CoreReady)
        {
            return;
        }

        if (url.Equals(NewTabAddress, StringComparison.OrdinalIgnoreCase))
        {
            Web.CoreWebView2.Navigate(InternalNewTabUrl);
            return;
        }

        Web.CoreWebView2.Navigate(url);
    }

    public void GoHome() => Navigate(NewTabAddress);

    // ---------- Stage 03/09: navigation policy ----------

    private void OnNavigationStarting(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationStartingEventArgs e)
    {
        var url = e.Uri ?? string.Empty;

        // 1. Scheme safety: dangerous schemes are never followed silently.
        if (Uri.TryCreate(url, UriKind.Absolute, out var parsed))
        {
            var kind = Core.Browsing.UrlSafety.Classify(parsed);
            if (kind == Core.Browsing.SchemeKind.Dangerous)
            {
                e.Cancel = true;
                _logger.LogInformation("Blocked dangerous scheme navigation: {Scheme}", parsed.Scheme);
                return;
            }

            if (kind == Core.Browsing.SchemeKind.ExternalProtocol)
            {
                e.Cancel = true;
                _ = _session.ExternalProtocolRequestAsync(parsed, IsUserInitiated(e));
                return;
            }
        }

        // 2. Main-frame ad/redirect/threat guard (Stage 09).
        var signals = BuildSignals(url, e);
        var verdict = Core.Shield.Policy.RedirectClassifier.Classify(signals);

        switch (verdict)
        {
            case Core.Shield.Policy.NavigationVerdict.BlockNewWindow:
            case Core.Shield.Policy.NavigationVerdict.BlockAndStay:
                e.Cancel = true;
                _shield.CountBlockedRedirect();
                _logger.LogInformation("Redirect guard blocked navigation to {Url}", Core.Browsing.UrlNormalizer.ToDisplayString(parsed));
                return;

            case Core.Shield.Policy.NavigationVerdict.WarnUser:
                e.Cancel = true;
                ShowThreatInterstitial(url);
                return;
        }

        // 3. Loading UI state + history preview (final URL recorded on completion).
        IsLoading = true;
    }

    private Core.Shield.Policy.NavigationSignals BuildSignals(
        string url, Microsoft.Web.WebView2.Core.CoreWebView2NavigationStartingEventArgs e)
    {
        var doc = Web.CoreWebView2?.Source?.ToString() ?? string.Empty;
        (var ads, var trackers, var threat) = _shield.DestinationReputation(url, doc);

        var recentBlocks = RecentBlockCount(TimeSpan.FromSeconds(4));
        var suspiciousChain = Core.Shield.Policy.RedirectClassifier.IsSuspiciousRedirectChain(
            recentBlocks, TimeSpan.FromSeconds(4), true, !IsUserInitiated(e));

        return new Core.Shield.Policy.NavigationSignals(
            TargetUrl: url,
            SourcePageUrl: doc,
            NewWindowRequested: false,
            UserGesture: e.IsUserInitiated,
            TargetOnAdList: ads,
            TargetOnTrackerList: trackers,
            TargetOnThreatList: threat,
            SuspiciousRedirectChain: suspiciousChain);
    }

    private static bool IsUserInitiated(Microsoft.Web.WebView2.Core.CoreWebView2NavigationStartingEventArgs e) =>
        e.IsUserInitiated;

    private int RecentBlockCount(TimeSpan window)
    {
        var cutoff = DateTimeOffset.UtcNow - window;
        while (_recentBlocks.TryPeek(out var ts) && ts < cutoff)
        {
            _recentBlocks.TryDequeue(out _);
        }

        return _recentBlocks.Count;
    }

    private void ShowThreatInterstitial(string url)
    {
        _shield.CountThreatWarning();
        var html = ThreatPageHtml(url);
        Web.CoreWebView2.NavigateToString(html);
    }

    // ---------- Stage 07/08: subresource blocking ----------

    private void OnWebResourceRequested(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2WebResourceRequestedEventArgs e)
    {
        var url = e.Request.Uri;
        var docUrl = Web.CoreWebView2?.Source?.ToString() ?? string.Empty;

        var ctx = new Core.Shield.Engine.NetworkRequestContext(
            url, docUrl, MapResourceType(e.ResourceContext));

        var decision = _shield.EvaluateSubresource(ctx);
        if (!decision.IsBlocked)
        {
            return;
        }

        _recentBlocks.Enqueue(DateTimeOffset.UtcNow);
        var environment = Web.CoreWebView2?.Environment;
        if (environment is null)
        {
            return;
        }

        try
        {
            // Empty 204 response: the request never reaches the network.
            e.Response = environment.CreateWebResourceResponse(
                null, 204, "Blocked (Aqua Shield)", "Content-Type: text/plain\r\nX-Aqua-Shield: 1");
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to craft block response: {Message}", ex.Message);
        }
    }

    private static Core.Shield.Engine.ResourceType MapResourceType(
        Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext ctx) => ctx switch
    {
        Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Script => Core.Shield.Engine.ResourceType.Script,
        Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Stylesheet => Core.Shield.Engine.ResourceType.Stylesheet,
        Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Image => Core.Shield.Engine.ResourceType.Image,
        Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Media => Core.Shield.Engine.ResourceType.Media,
        Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Font => Core.Shield.Engine.ResourceType.Font,
        Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.XmlHttpRequest
            or Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Fetch => Core.Shield.Engine.ResourceType.XmlHttpRequest,
        Microsoft.Web.WebView2.Core.CoreWebView2WebResourceContext.Ping => Core.Shield.Engine.ResourceType.Ping,
        _ => Core.Shield.Engine.ResourceType.Other
    };

    // ---------- Stage 09: new windows / pop-ups ----------

    private void OnNewWindowRequested(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2NewWindowRequestedEventArgs e)
    {
        // Aqua has a single-window design: new windows always become tabs.
        e.Handled = true;

        var url = e.Uri ?? string.Empty;
        var doc = Web.CoreWebView2?.Source?.ToString() ?? string.Empty;
        (var ads, var trackers, var threat) = _shield.DestinationReputation(url, doc);

        var verdict = Core.Shield.Policy.RedirectClassifier.Classify(new(
            url, doc,
            NewWindowRequested: true,
            UserGesture: e.IsUserInitiated,
            TargetOnAdList: ads,
            TargetOnTrackerList: trackers,
            TargetOnThreatList: threat,
            SuspiciousRedirectChain: RecentBlockCount(TimeSpan.FromSeconds(4)) >= 3));

        switch (verdict)
        {
            case Core.Shield.Policy.NavigationVerdict.BlockNewWindow:
                _shield.CountBlockedPopup();
                _logger.LogInformation("Pop-up guard blocked: {Url}", Infrastructure.Logging.UrlRedactor.Safe(url));
                return;

            case Core.Shield.Policy.NavigationVerdict.WarnUser:
                _shield.CountThreatWarning();
                _session.OpenTab(url, isPrivate: IsPrivate);
                return;

            default:
                _session.OpenTab(url, isPrivate: IsPrivate);
                return;
        }
    }

    // ---------- Stage 05: downloads ----------

    private void OnDownloadStarting(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2DownloadStartingEventArgs e)
    {
        // Keep Handled=false so the WebView2 engine performs the real download
        // (real pause/resume/cancel); we only choose the path and track state.
        _downloads.HandleDownloadStarting(this, e);
    }

    // ---------- Stage 11: permission prompts ----------

    private void OnPermissionRequested(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2PermissionRequestedEventArgs e)
    {
        e.Handled = true;
        var deferral = e.GetDeferral();

        _ = Task.Run(async () =>
        {
            try
            {
                var allowed = await _permissions.PromptAsync(e.Uri, e.PermissionKind);
                e.State = allowed
                    ? Microsoft.Web.WebView2.Core.CoreWebView2PermissionState.Allow
                    : Microsoft.Web.WebView2.Core.CoreWebView2PermissionState.Deny;
            }
            finally
            {
                deferral.Complete();
            }
        });
    }

    // ---------- New Tab messaging ----------

    private void OnWebMessageReceived(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var message = e.TryGetWebMessageAsString();
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            // Messages: "navigate|<url>" and "search|<text>".
            var sep = message.IndexOf('|');
            if (sep < 0)
            {
                return;
            }

            var verb = message[..sep];
            var payload = message[(sep + 1)..];

            switch (verb)
            {
                case "navigate":
                    Navigate(payload);
                    break;
                case "search":
                {
                    var resolution = Core.Browsing.UrlNormalizer.Resolve(payload, _session.SearchProvider);
                    Navigate(resolution.IsSearch
                        ? _session.SearchProvider.BuildSearchUri(resolution.SearchQuery!).ToString()
                        : resolution.Url!.ToString());
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Web message handling failed: {Message}", ex.Message);
        }
    }

    // ---------- Stage 10: cosmetic filtering ----------

    private async void OnNavigationCompleted(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs e)
    {
        IsLoading = false;

        var core = Web.CoreWebView2;
        if (core is null)
        {
            return;
        }

        // History + favicon (not for internal pages / private tabs).
        var source = core.Source?.ToString() ?? string.Empty;
        if (e.IsSuccess
            && !IsPrivate
            && !source.Contains(InternalHost, StringComparison.OrdinalIgnoreCase)
            && source.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            _history.AddVisit(source, core.DocumentTitle);
            _ = _favicons.UpdateFaviconAsync(this, source);
        }

        // Cosmetic filtering on internal-host pages is unnecessary.
        if (source.Contains(InternalHost, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            var host = new Uri(source).Host;
            var selectors = _shield.GetCosmeticSelectors(host);
            if (selectors.Count == 0)
            {
                return;
            }

            var css = BuildCosmeticCss(selectors);
            var js =
                """
                (function(){
                  var id='aqua-cosmetic';
                  var old=document.getElementById(id);
                  if(old){old.remove();}
                  var s=document.createElement('style');
                  s.id=id; s.textContent=__CSS__;
                  (document.head||document.documentElement).appendChild(s);
                })();
                """.Replace("__CSS__", System.Text.Json.JsonSerializer.Serialize(css));
            _ = await core.ExecuteScriptAsync(js);
        }
        catch (Exception ex)
        {
            _logger.LogDebug("Cosmetic injection skipped: {Message}", ex.Message);
        }
    }

    private static string BuildCosmeticCss(IReadOnlyList<string> selectors)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var selector in selectors)
        {
            // Only simple, sanitized selectors are ever passed (see parser).
            _ = sb.Append(selector).Append("{display:none !important;visibility:hidden !important;}\n");
        }

        return sb.ToString();
    }

    // ---------- Convenience actions for the UI ----------

    public void GoBack() { if (CanGoBack) { Web.CoreWebView2.GoBack(); } }
    public void GoForward() { if (CanGoForward) { Web.CoreWebView2.GoForward(); } }
    public void Reload() => Web.CoreWebView2.Reload();
    public void Stop() => Web.CoreWebView2.Stop();

    public double ZoomFactor
    {
        get => Web.ZoomFactor;
        set => Web.ZoomFactor = Math.Clamp(value, 0.25, 5.0);
    }

    public Task<string> ExecuteScriptAsync(string script) =>
        Web.CoreWebView2.ExecuteScriptAsync(script);

    /// <summary>Current text selection (used by the translate flow).</summary>
    public async Task<string?> GetSelectionAsync()
    {
        var json = await ExecuteScriptAsync(
            "(function(){var s=window.getSelection?window.getSelection().toString():'';return s;})();");
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<string?>(json);
        }
        catch
        {
            return null;
        }
    }

    public void PostTheme(string themeJson)
    {
        try
        {
            Web.CoreWebView2?.PostWebMessageAsJson(themeJson);
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private static string ThreatPageHtml(string url)
    {
        var safe = System.Net.WebUtility.HtmlEncode(url);
        return $$"""
            <!doctype html><html><head><meta charset="utf-8">
            <style>
              body{font-family:'Segoe UI',sans-serif;background:#0d1f2b;color:#e8f4f8;
                   display:flex;align-items:center;justify-content:center;height:100vh;margin:0}
              .card{max-width:520px;background:#12293a;border:1px solid #2f6f86;border-radius:12px;padding:32px;text-align:center}
              h1{font-size:20px;color:#ffb08a;margin:0 0 12px}
              p{font-size:14px;line-height:1.6}
              code{font-size:12px;color:#9cc4d6;word-break:break-all}
              button{margin-top:20px;padding:10px 22px;border:0;border-radius:8px;
                     background:#3BADE9;color:#06202B;font-weight:600;cursor:pointer}
            </style></head><body><div class="card">
              <h1>Dangerous site ahead</h1>
              <p>Aqua Shield found this address on a threat list:</p>
              <p><code>{{safe}}</code></p>
              <p>Phishing and malware pages steal passwords and install harmful software.</p>
              <button onclick="window.chrome.webview.postMessage('navigate|about:blank')">Take me to safety</button>
            </div></body></html>
            """;
    }

    public void Dispose()
    {
        UnsubscribeEvents();
        // Dispose closes the underlying controller; the shared environment survives.
        Web.Dispose();
    }

    private void UnsubscribeEvents()
    {
        try
        {
            var core = Web.CoreWebView2;
            if (core is null)
            {
                return;
            }

            core.NavigationStarting -= OnNavigationStarting;
            core.NavigationCompleted -= OnNavigationCompleted;
            core.WebResourceRequested -= OnWebResourceRequested;
            core.NewWindowRequested -= OnNewWindowRequested;
            core.DownloadStarting -= OnDownloadStarting;
            core.PermissionRequested -= OnPermissionRequested;
            core.WebMessageReceived -= OnWebMessageReceived;
        }
        catch
        {
            // During shutdown the CoreWebView2 may already be detached.
        }
    }
}

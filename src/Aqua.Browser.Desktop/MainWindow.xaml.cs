namespace Aqua.Browser.Desktop;

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Aqua.Browser.Desktop.Browsing;
using Aqua.Browser.Core.Browsing;
using Aqua.Browser.Core.Reader;
using Aqua.Browser.Infrastructure.Logging;
using Aqua.Browser.Desktop.Services;
using Aqua.Browser.Services.Data;
using Aqua.Browser.Services.Settings;
using Aqua.Browser.Desktop.Shield;
using Aqua.Browser.Desktop.Views;
using Microsoft.Extensions.Logging;

/// <summary>
/// The Aqua shell: binds the sidebar chrome (address bar, vertical tabs,
/// nav rail) to the TabsSession, hosts every tab's WebView inside a single
/// airspace-safe host, and shows overlay panels over the content area.
/// </summary>
public partial class MainWindow : Window
{
    private readonly TabsSession _session;
    private readonly ThemeService _theme;
    private readonly ShieldIntegration _shield;
    private readonly DownloadManager _downloads;
    private readonly HistoryService _history;
    private readonly BookmarkService _bookmarks;
    private readonly TranslationService _translation;
    private readonly PrivacyService _privacy;
    private readonly SettingsStore _settings;
    private readonly AppBootstrapper _boot;
    private readonly ILogger<MainWindow> _logger;

    private FrameworkElement? _currentOverlay;
    private bool _sidebarCollapsed;
    private System.Windows.Threading.DispatcherTimer? _badgeTimer;

    /// <summary>Friendly address shown in the omnibox while on the home page (design reference).</summary>
    private const string HomeDisplayAddress = "aqua://home";

    public static readonly DependencyProperty ActiveTitleProperty =
        DependencyProperty.Register(
            nameof(ActiveTitle), typeof(string), typeof(MainWindow),
            new PropertyMetadata(string.Empty));

    public string ActiveTitle
    {
        get => (string)GetValue(ActiveTitleProperty);
        set => SetValue(ActiveTitleProperty, value);
    }

    public MainWindow(
        TabsSession session,
        ThemeService theme,
        ShieldIntegration shield,
        DownloadManager downloads,
        HistoryService history,
        BookmarkService bookmarks,
        TranslationService translation,
        PrivacyService privacy,
        SettingsStore settings,
        AppBootstrapper boot,
        ILogger<MainWindow> logger)
    {
        _session = session;
        _theme = theme;
        _shield = shield;
        _downloads = downloads;
        _history = history;
        _bookmarks = bookmarks;
        _translation = translation;
        _privacy = privacy;
        _settings = settings;
        _boot = boot;
        _logger = logger;

        InitializeComponent();

        ApplyWindowIcon();

        DataContext = _session;
        _session.PropertyChanged += OnSessionPropertyChanged;
        _session.TabSelected += _ => RefreshTabVisibility();

        // The shell must be ready before the bootstrapper opens/restores tabs.
        _session.AttachTabAsync = AttachTabAsync;
    }

    /// <summary>
    /// The icon ships as a copied content file, not as an embedded pack resource, so a
    /// relative Icon URI in XAML cannot resolve and fails the whole window at parse
    /// time. Load it from the app directory instead, and never throw from here.
    /// </summary>
    private void ApplyWindowIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "app-icon.ico");
            if (File.Exists(iconPath))
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(iconPath);
                image.EndInit();
                image.Freeze();
                Icon = image;
            }
            else
            {
                _logger.LogWarning("Window icon not found at {IconPath}", iconPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load the window icon");
        }
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        _theme.ApplyInitial();
        ApplyShieldButtonState();

        if (_settings.Settings.SidebarCollapsed)
        {
            SetSidebarCollapsed(collapsed: true, animate: false);
        }

        _boot.StartSession();

        _badgeTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _badgeTimer.Tick += (_, _) => UpdateShieldBadge();
        _badgeTimer.Start();

        UpdateShieldBadge();
        RefreshTabVisibility();
    }

    protected override void OnClosed(EventArgs e)
    {
        _badgeTimer?.Stop();
        _session.PropertyChanged -= OnSessionPropertyChanged;
        _session.AttachTabAsync = null;
        base.OnClosed(e);
    }

    // ---------- Tab hosting (airspace-safe: one host, visibility switch) ----------

    private async Task AttachTabAsync(BrowserTab tab)
    {
        if (!PART_TabHost.Children.Contains(tab.Web))
        {
            PART_TabHost.Children.Add(tab.Web);
        }

        tab.PropertyChanged += OnTabPropertyChanged;
        RefreshTabVisibility();

        try
        {
            await tab.InitializeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError("WebView2 initialization failed for a tab: {Message}", ex.Message);
            StatusText.Text = "WebView2 could not start for this tab. See the log for details.";
        }

        // New Tab page follows the active UI theme.
        tab.PostTheme("{\"theme\":\"" + (_theme.Current == "dark" ? "dark" : "light") + "\",\"lang\":\"" + _settings.Settings.UiLanguage + "\"}");
    }

    private void OnTabPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is not BrowserTab tab)
        {
            return;
        }

        if (tab != _session.ActiveTab)
        {
            return;
        }

        switch (e.PropertyName)
        {
            case nameof(BrowserTab.Title):
                ActiveTitle = tab.Title;
                break;
            case nameof(BrowserTab.Address):
                SyncAddressBox();
                UpdateStatusLine();
                break;
            case nameof(BrowserTab.IsLoading):
                LoadingBar.Visibility = tab.IsLoading ? Visibility.Visible : Visibility.Collapsed;
                UpdateStatusLine();
                break;
            case nameof(BrowserTab.CanGoBack):
                break;
        }
    }

    private void OnSessionPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TabsSession.ActiveTab))
        {
            return;
        }

        RefreshTabVisibility();
        var tab = _session.ActiveTab;
        if (tab is null)
        {
            ActiveTitle = string.Empty;
            AddressBox.Text = string.Empty;
            UpdateStatusLine();
            return;
        }

        ActiveTitle = tab.Title;
        SyncAddressBox();
        LoadingBar.Visibility = tab.IsLoading ? Visibility.Visible : Visibility.Collapsed;
        UpdateStatusLine();
    }

    private void RefreshTabVisibility()
    {
        var active = _session.ActiveTab;
        foreach (var tab in _session.Tabs)
        {
            tab.Web.Visibility = tab == active ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void SyncAddressBox()
    {
        if (AddressBox.IsKeyboardFocused)
        {
            return;
        }

        var address = _session.ActiveTab?.Address ?? string.Empty;
        AddressBox.Text = IsInternalNewTab(address) ? HomeDisplayAddress : address;
        UpdateSecureIcon(address);
    }

    private static bool IsInternalNewTab(string address) =>
        address.IndexOf(BrowserTab.InternalHost, StringComparison.OrdinalIgnoreCase) >= 0
        || address.Equals(BrowserTab.NewTabAddress, StringComparison.OrdinalIgnoreCase)
        || string.IsNullOrEmpty(address);

    private void UpdateSecureIcon(string address)
    {
        var secure = address.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        SecureIcon.Opacity = secure ? 0.95 : 0.35;
        SecureIcon.ToolTip = _theme.GetString(secure ? "Connection.Secure" : "Connection.Insecure");
    }

    private void UpdateStatusLine()
    {
        var tab = _session.ActiveTab;
        if (tab is null)
        {
            StatusText.Text = string.Empty;
            return;
        }

        if (tab.IsLoading)
        {
            StatusText.Text = _theme.GetString("Status.Loading");
            StatusStrip.Visibility = Visibility.Visible;
            return;
        }

        if (IsInternalNewTab(tab.Address))
        {
            StatusText.Text = string.Empty;
            StatusStrip.Visibility = Visibility.Collapsed;
        }
        else if (Uri.TryCreate(tab.Address, UriKind.Absolute, out var uri))
        {
            StatusText.Text = uri.Host;
            StatusStrip.Visibility = Visibility.Collapsed;
        }
        else
        {
            StatusText.Text = string.Empty;
            StatusStrip.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateShieldBadge()
    {
        var (ads, trackers, popups, redirects, threats) = _shield.Counters;
        var total = ads + trackers + popups + redirects + threats;
        ShieldBadgeCount.Text = total.ToString(System.Globalization.CultureInfo.CurrentCulture);
        ShieldBadge.ToolTip = $"Aqua Shield this session: {ads} ads, {trackers} trackers, " +
                              $"{popups} pop-ups, {redirects} redirects, {threats} threat warnings";
    }

    // ---------- Window chrome ----------

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnCloseApp(object sender, RoutedEventArgs e) => Close();

    // ---------- Navigation ----------

    private void OnBack(object sender, RoutedEventArgs e) => _session.ActiveTab?.GoBack();

    private void OnForward(object sender, RoutedEventArgs e) => _session.ActiveTab?.GoForward();

    private void OnReload(object sender, RoutedEventArgs e) => _session.ActiveTab?.Reload();

    private void OnHome(object sender, RoutedEventArgs e)
    {
        SetActiveNav(NavHomeBtn);
        _session.ActiveTab?.GoHome();
    }

    // ---------- Sidebar navigation (design reference spaces) ----------

    private void OnNavResearch(object sender, RoutedEventArgs e)
    {
        SetActiveNav(NavResearchBtn);
        NavigateFromNav("https://en.wikipedia.org/wiki/Marine_conservation");
    }

    private void OnNavDesign(object sender, RoutedEventArgs e)
    {
        SetActiveNav(NavDesignBtn);
        NavigateFromNav("https://dribbble.com");
    }

    private void OnNavTech(object sender, RoutedEventArgs e)
    {
        SetActiveNav(NavTechBtn);
        NavigateFromNav("https://news.ycombinator.com");
    }

    private void OnNavWorkspace(object sender, RoutedEventArgs e)
    {
        SetActiveNav(NavWorkspaceBtn);
        NavigateFromNav("https://www.notion.so");
    }

    private void SetActiveNav(Button active)
    {
        var normalStyle = (Style)FindResource("NavItemButton");
        var activeStyle = (Style)FindResource("NavItemButtonActive");
        var normalIcon = (Brush)FindResource("NavItemIconBrush");
        var activeIcon = (Brush)FindResource("NavItemIconActiveBrush");

        foreach (var child in NavRow.Children)
        {
            if (child is not Button btn)
            {
                continue;
            }

            var isActive = btn == active;
            btn.Style = isActive ? activeStyle : normalStyle;

            if (btn.Content is StackPanel panel)
            {
                foreach (var item in panel.Children)
                {
                    if (item is System.Windows.Shapes.Path path)
                    {
                        path.Stroke = isActive ? activeIcon : normalIcon;
                    }
                    else if (item is TextBlock text)
                    {
                        text.FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal;
                    }
                }
            }
        }
    }

    private void NavigateFromNav(string url)
    {
        var tab = _session.ActiveTab;
        if (tab is null)
        {
            _session.OpenTab(url);
        }
        else
        {
            tab.Navigate(url);
        }
    }

    private void OnBookmarkStar(object sender, RoutedEventArgs e)
    {
        var tab = _session.ActiveTab;
        if (tab is null || IsInternalNewTab(tab.Address))
        {
            StatusText.Text = "Open a page first, then bookmark it.";
            return;
        }

        _ = _bookmarks.AddBookmark(tab.Address, tab.Title);
        StatusText.Text = "Added to bookmarks: " + tab.Title;
        _logger.LogInformation("Bookmark added: {Url}", UrlRedactor.Safe(tab.Address));
    }

    // ---------- Tabs ----------

    private void OnNewTab(object sender, RoutedEventArgs e) =>
        _session.OpenTab(BrowserTab.NewTabAddress);

    private void OnTabClicked(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is BrowserTab tab)
        {
            _session.Select(tab);
        }
    }

    private void OnTabClose(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is BrowserTab tab)
        {
            e.Handled = true; // don't let the row click follow
            _session.Close(tab);
        }
    }

    // ---------- Address bar ----------

    private void OnAddressGotFocus(object sender, RoutedEventArgs e)
    {
        AddressShell.Background = TryFindResource("AddressBarFocusedSurfaceBrush") as Brush
            ?? AddressShell.Background;
        AddressBox.SelectAll();
    }

    private void OnAddressLostFocus(object sender, RoutedEventArgs e)
    {
        AddressShell.Background = TryFindResource("AddressBarSurfaceBrush") as Brush
            ?? AddressShell.Background;
    }

    private void OnAddressKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            SubmitAddress();
            Keyboard.ClearFocus();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            SyncAddressBox();
            Keyboard.ClearFocus();
        }
    }

    private void SubmitAddress()
    {
        var tab = _session.ActiveTab;
        if (tab is null)
        {
            return;
        }

        var input = AddressBox.Text;
        if (string.IsNullOrWhiteSpace(input))
        {
            tab.GoHome();
            return;
        }

        if (input.Trim().Equals("aqua://home", StringComparison.OrdinalIgnoreCase)
            || input.Trim().Equals("aqua://newtab", StringComparison.OrdinalIgnoreCase))
        {
            tab.GoHome();
            return;
        }

        var resolution = UrlNormalizer.Resolve(input, _session.SearchProvider);
        if (resolution.IsSearch && resolution.SearchQuery is not null)
        {
            tab.Navigate(_session.SearchProvider.BuildSearchUri(resolution.SearchQuery).ToString());
        }
        else if (resolution.Url is not null)
        {
            tab.Navigate(resolution.Url.ToString());
        }

        AddressBox.CaretIndex = AddressBox.Text.Length;
    }

    // ---------- Shield / theme / translate ----------

    private void OnShieldToggle(object sender, RoutedEventArgs e)
    {
        var s = _settings.Settings;
        var on = s.AdBlockEnabled || s.TrackerProtectionEnabled || s.ThreatProtectionEnabled;
        _ = _settings.Mutate(x =>
        {
            x.AdBlockEnabled = !on;
            x.TrackerProtectionEnabled = !on;
            // Threat protection is opt-in; the master toggle never forces it on.
            if (on)
            {
                x.ThreatProtectionEnabled = false;
            }
        });

        ApplyShieldButtonState();
        StatusText.Text = on
            ? "Aqua Shield paused for new requests (settings keep your lists)."
            : "Aqua Shield active — Balanced profile.";
        _logger.LogInformation("Shield master toggle set to {State}", on ? "off" : "on");
    }

    private void ApplyShieldButtonState()
    {
        var s = _settings.Settings;
        var on = s.AdBlockEnabled || s.TrackerProtectionEnabled || s.ThreatProtectionEnabled;
        ShieldButton.Tag = on ? "on" : "off";
        ShieldButton.Opacity = on ? 1.0 : 0.45;
        ShieldButton.ToolTip = on
            ? "Aqua Shield — on. Click to pause."
            : "Aqua Shield — paused. Click to enable.";
    }

    private void OnToggleTheme(object sender, RoutedEventArgs e)
    {
        _theme.Toggle();
        var json = "{\"theme\":\"" + (_theme.Current == "dark" ? "dark" : "light") + "\",\"lang\":\"" + _settings.Settings.UiLanguage + "\"}";
        foreach (var tab in _session.Tabs)
        {
            tab.PostTheme(json);
        }

        ThemeIcon.Data = (StreamGeometry)FindResource(_theme.Current == "dark" ? "IconSun" : "IconMoon");
        StatusText.Text = _theme.GetString(_theme.Current == "dark" ? "Status.DarkTheme" : "Status.LightTheme");
    }

    private async void OnReaderMode(object sender, RoutedEventArgs e)
    {
        var tab = _session.ActiveTab;
        if (tab is null || IsInternalNewTab(tab.Address))
        {
            SetStatus("Open an article page first, then click Reader Mode.");
            return;
        }

        try
        {
            SetStatus("Extracting article locally…");
            var rawJson = await tab.ExecuteScriptAsync("document.documentElement.outerHTML");
            var html = System.Text.Json.JsonSerializer.Deserialize<string>(rawJson) ?? string.Empty;
            var article = ArticleExtractor.Extract(html, tab.Address);
            SetStatus(article.Success ? $"Reader Mode — {article.WordCount} words" : string.Empty);
            ShowOverlay(new ReaderPanel(article));
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Reader Mode failed: {Message}", ex.Message);
            SetStatus("Reader Mode unavailable on this page.");
        }
    }

    private async void OnTranslate(object sender, RoutedEventArgs e)
    {
        var tab = _session.ActiveTab;
        if (tab is null)
        {
            return;
        }

        StatusText.Text = "Translating selection via " + _translation.EndpointHost + "…";
        try
        {
            var result = await _translation.TranslateSelectionAsync(tab);
            if (result is null)
            {
                StatusText.Text = "Select some text on the page, then click translate.";
                return;
            }

            ShowOverlay(new TranslateResultPanel(result, _translation.EndpointHost));
        }
        catch (Core.Translation.TranslationException ex)
        {
            StatusText.Text = "Translation failed: " + ex.Message;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Translation unavailable: " + ex.Message;
        }
    }

    // ---------- Sidebar collapse ----------

    private void OnToggleSidebar(object sender, RoutedEventArgs e)
    {
        SetSidebarCollapsed(!_sidebarCollapsed, animate: true);
        _ = _settings.Mutate(s => s.SidebarCollapsed = _sidebarCollapsed);
    }

    private void SetSidebarCollapsed(bool collapsed, bool animate)
    {
        _sidebarCollapsed = collapsed;

        var width = collapsed
            ? (double)FindResource("SidebarCollapsedWidth")
            : (double)FindResource("SidebarWidth");

        if (animate)
        {
            var animation = new DoubleAnimation(width, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new QuadraticEase()
            };
            // GridLength columns are not DoubleAnimation-animatable; snap instead.
            SidebarColumn.Width = new GridLength(width);
        }
        else
        {
            SidebarColumn.Width = new GridLength(width);
        }

        // Rail mode: icons only, tighter gutters.
        SetNavLabelsVisible(!collapsed);
        SidebarGrid.Margin = collapsed ? new Thickness(6, 8, 6, 10) : new Thickness(10, 8, 10, 10);
        CollapseIcon.Data = (StreamGeometry)FindResource(collapsed ? "IconExpand" : "IconCollapse");
    }

    /// <summary>Toggles the nav item labels so the sidebar can collapse to an icon rail.</summary>
    private void SetNavLabelsVisible(bool visible)
    {
        foreach (var child in NavRow.Children)
        {
            if (child is not Button button)
            {
                continue;
            }

            button.Padding = visible ? new Thickness(9, 0, 9, 0) : new Thickness(5, 0, 5, 0);

            if (button.Content is StackPanel panel)
            {
                foreach (var element in panel.Children)
                {
                    if (element is TextBlock label)
                    {
                        label.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                    }
                }
            }
        }
    }

    // ---------- Overlay panels (airspace workaround: hide the WebView host) ----------

    private void OnShowHistory(object sender, RoutedEventArgs e) =>
        ShowOverlay(new HistoryPanel(_history, OpenUrlFromPanel));

    private void OnShowDownloads(object sender, RoutedEventArgs e) =>
        ShowOverlay(new DownloadsPanel(_downloads));

    private void OnShowShieldPanel(object sender, RoutedEventArgs e)
    {
        if (sender == NavDashboardBtn)
        {
            SetActiveNav(NavDashboardBtn);
        }

        ShowOverlay(new SettingsPanel(
            _shield, _settings, _privacy, _bookmarks, _session, _translation, _theme, SetStatus));
    }

    private void ShowOverlay(FrameworkElement panel)
    {
        CloseOverlay();

        _currentOverlay = panel;
        if (panel is OverlayPanelBase basePanel)
        {
            basePanel.CloseRequested += (_, _) => CloseOverlay();
        }

        PART_TabHost.Visibility = Visibility.Collapsed;
        PART_OverlayHost.Children.Add(panel);
        PART_OverlayHost.Visibility = Visibility.Visible;
    }

    private void CloseOverlay()
    {
        PART_OverlayHost.Children.Clear();
        PART_OverlayHost.Visibility = Visibility.Collapsed;
        PART_TabHost.Visibility = Visibility.Visible;
        _currentOverlay = null;
        RefreshTabVisibility();
    }

    private void OpenUrlFromPanel(string url)
    {
        var active = _session.ActiveTab;
        if (active is null)
        {
            _session.OpenTab(url);
        }
        else
        {
            active.Navigate(url);
        }
    }

    private void SetStatus(string message) => StatusText.Text = message;

    // ---------- Keyboard shortcuts ----------

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        var alt = Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);

        if (e.Key == Key.Escape && PART_OverlayHost.Visibility == Visibility.Visible)
        {
            CloseOverlay();
            e.Handled = true;
            return;
        }

        if (ctrl && e.Key == Key.T)
        {
            e.Handled = true;
            _session.OpenTab(BrowserTab.NewTabAddress, isPrivate: shift);
            StatusText.Text = shift ? "New private tab — history is not recorded." : string.Empty;
        }
        else if (ctrl && e.Key == Key.W)
        {
            if (_session.ActiveTab is { } tab)
            {
                e.Handled = true;
                _session.Close(tab);
            }
        }
        else if (ctrl && e.Key is Key.L or Key.K)
        {
            e.Handled = true;
            AddressBox.Focus();
            AddressBox.SelectAll();
        }
        else if (e.Key == Key.F6)
        {
            e.Handled = true;
            AddressBox.Focus();
            AddressBox.SelectAll();
        }
        else if (alt && e.Key == Key.Left)
        {
            e.Handled = true;
            _session.ActiveTab?.GoBack();
        }
        else if (alt && e.Key == Key.Right)
        {
            e.Handled = true;
            _session.ActiveTab?.GoForward();
        }
        else if (ctrl && e.Key == Key.H)
        {
            e.Handled = true;
            ShowOverlay(new HistoryPanel(_history, OpenUrlFromPanel));
        }
        else if (ctrl && e.Key == Key.J)
        {
            e.Handled = true;
            ShowOverlay(new DownloadsPanel(_downloads));
        }
        else if (ctrl && e.Key == Key.D)
        {
            e.Handled = true;
            OnBookmarkStar(this, e);
        }
        else if (ctrl && alt && e.Key == Key.R)
        {
            e.Handled = true;
            OnReaderMode(this, e);
        }

        base.OnPreviewKeyDown(e);
    }
}

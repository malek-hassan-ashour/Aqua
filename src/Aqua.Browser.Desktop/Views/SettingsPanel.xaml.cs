namespace Aqua.Browser.Desktop.Views;

using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Aqua.Browser.Desktop.Browsing;
using Aqua.Browser.Core.Browsing;
using Aqua.Browser.Desktop.Services;
using Aqua.Browser.Services.Data;
using Aqua.Browser.Services.Settings;
using Aqua.Browser.Desktop.Shield;

/// <summary>Protection and settings: shield profile, exceptions, provider, privacy.</summary>
public sealed partial class SettingsPanel : OverlayPanelBase
{
    private readonly ShieldIntegration _shield;
    private readonly SettingsStore _settings;
    private readonly PrivacyService _privacy;
    private readonly BookmarkService _bookmarks;
    private readonly TabsSession _session;
    private readonly TranslationService _translation;
    private readonly ThemeService _theme;
    private readonly Action<string> _status;
    private bool _loading = true;

    public SettingsPanel(
        ShieldIntegration shield,
        SettingsStore settings,
        PrivacyService privacy,
        BookmarkService bookmarks,
        TabsSession session,
        TranslationService translation,
        ThemeService theme,
        Action<string> status)
    {
        _shield = shield;
        _settings = settings;
        _privacy = privacy;
        _bookmarks = bookmarks;
        _session = session;
        _translation = translation;
        _theme = theme;
        _status = status;
        InitializeComponent();

        LoadSearchProviders();
        LoadValues();
        RefreshEngineStatus();
    }

    /// <summary>Shows which ad-blocking engine is really running, including the failure reason.</summary>
    private void RefreshEngineStatus()
    {
        var status = _shield.NativeStatus;
        var label = Localized(
            status.Loaded ? "Settings.EngineNative" : "Settings.EngineManaged",
            status.Loaded ? "Engine: brave/adblock-rust (native)" : "Engine: built-in managed engine - native library not loaded");

        EngineStatus.Text = status.Loaded
            ? label
            : label + " (" + (status.Error ?? "unknown error") + ")";
    }

    private string Localized(string key, string fallback) =>
        TryFindResource(key) as string ?? fallback;

    private void LoadSearchProviders()
    {
        SearchBox.Items.Clear();
        foreach (var provider in SearchProviders.All)
        {
            SearchBox.Items.Add(new ComboBoxItem { Content = provider.Name, Tag = provider.Id });
        }
    }

    private void LoadValues()
    {
        _loading = true;
        var s = _settings.Settings;

        ShieldLevelBox.SelectedIndex = s.ShieldLevel == "strict" ? 1 : 0;
        AdBlockBox.IsChecked = s.AdBlockEnabled;
        TrackerBox.IsChecked = s.TrackerProtectionEnabled;
        ThreatBox.IsChecked = s.ThreatProtectionEnabled;
        RestoreBox.IsChecked = s.RestoreSessionOnStartup;
        AskSaveBox.IsChecked = s.AskWhereToSaveDownloads;
        EndpointBox.Text = s.TranslationEndpoint;
        ApiKeyBox.Text = s.TranslationApiKey;
        TargetLangBox.Text = s.TranslationTargetLanguage;
        LanguageBox.SelectedIndex = s.UiLanguage == "ar" ? 1 : 0;

        foreach (ComboBoxItem item in SearchBox.Items)
        {
            if ((string)item.Tag == s.SearchProviderId)
            {
                SearchBox.SelectedItem = item;
                break;
            }
        }

        _loading = false;
        RefreshExceptions();
        RefreshShieldStatus();
    }

    private void OnLanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        var language = (LanguageBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "en";
        _theme.SetUiLanguage(language);
        _status(language == "ar" ? "تم تغيير لغة واجهة Aqua إلى العربية." : "Aqua UI language changed to English.");
    }

    // ---------- shield ----------

    private void OnShieldLevelChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        var level = (ShieldLevelBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "balanced";
        _ = _settings.Mutate(s => s.ShieldLevel = level);
        _status($"Protection level: {(level == "strict" ? "Strict (some sites may break)" : "Balanced")}");
    }

    private void OnSettingToggled(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _ = _settings.Mutate(s =>
        {
            s.AdBlockEnabled = AdBlockBox.IsChecked == true;
            s.TrackerProtectionEnabled = TrackerBox.IsChecked == true;
            s.ThreatProtectionEnabled = ThreatBox.IsChecked == true;
            s.RestoreSessionOnStartup = RestoreBox.IsChecked == true;
            s.AskWhereToSaveDownloads = AskSaveBox.IsChecked == true;
        });

        RefreshShieldStatus();
    }

    private void RefreshShieldStatus()
    {
        var (ads, trackers) = (_shield.AdsStats, _shield.TrackerStats);
        ShieldStatus.Text = $"Loaded rules — ads: {ads?.NetworkRules ?? 0}, trackers: {trackers?.NetworkRules ?? 0}. " +
                            "Changes apply to the next request immediately.";
    }

    private async void OnUpdateLists(object sender, RoutedEventArgs e)
    {
        ShieldStatus.Text = "Updating filter lists…";
        _status("Updating filter lists from official sources…");
        try
        {
            var results = await _shield.UpdateListsAsync();
            var ok = results.Count(r => r.Success);
            var rules = results.Sum(r => r.RuleCount);
            ShieldStatus.Text = $"Updated {ok}/{results.Count} lists ({rules} rules total). " +
                                "Failures keep the last known good list.";
            _status($"Filter lists updated ({ok}/{results.Count}).");
        }
        catch (Exception ex)
        {
            ShieldStatus.Text = "Update failed — keeping the last known good lists. " + ex.Message;
            _status("Filter list update failed (offline?).");
        }

        RefreshShieldStatus();
    }

    // ---------- site exceptions ----------

    private void RefreshExceptions()
    {
        ExceptionsHost.Children.Clear();
        var exceptions = _shield.ListExceptions();
        if (exceptions.Count == 0)
        {
            ExceptionsHost.Children.Add(new TextBlock
            {
                Text = "No exceptions. Add a site to disable Aqua Shield there.",
                Style = (Style)FindResource("PanelSubText"),
                Margin = new Thickness(0, 2, 0, 2)
            });
            return;
        }

        foreach (var exception in exceptions)
        {
            var host = new TextBlock
            {
                Text = exception.Host,
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = TryFindResource("TextPrimaryBrush") as System.Windows.Media.Brush
            };

            var remove = new Button
            {
                Content = "Remove",
                Style = (Style)FindResource("PanelActionButton"),
                FontSize = 11,
                Tag = exception.Host
            };
            remove.Click += OnRemoveException;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(host, 0);
            Grid.SetColumn(remove, 1);
            grid.Children.Add(host);
            grid.Children.Add(remove);

            ExceptionsHost.Children.Add(new Border
            {
                Style = (Style)FindResource("PanelRow"),
                Margin = new Thickness(0, 0, 0, 4),
                Padding = new Thickness(10, 5, 10, 5),
                Child = grid
            });
        }
    }

    private void OnAddException(object sender, RoutedEventArgs e)
    {
        var host = (ExceptionBox.Text ?? string.Empty).Trim().TrimStart('.', ' ');
        if (Uri.TryCreate("https://" + host, UriKind.Absolute, out var uri) && !string.IsNullOrEmpty(uri.Host))
        {
            host = uri.Host;
        }

        if (string.IsNullOrEmpty(host) || !host.Contains('.'))
        {
            MessageBox.Show(
                "Enter a site domain such as example.com",
                "Add site exception — Aqua",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        _shield.AddSiteException(host);
        ExceptionBox.Clear();
        RefreshExceptions();
        _status("Aqua Shield paused on " + host);
    }

    private void OnRemoveException(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is string site)
        {
            _shield.RemoveSiteException(site);
            RefreshExceptions();
            _status("Aqua Shield active again on " + site);
        }
    }

    // ---------- browsing ----------

    private void OnSearchProviderChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        var id = (SearchBox.SelectedItem as ComboBoxItem)?.Tag as string;
        if (id is null)
        {
            return;
        }

        _ = _settings.Mutate(s => s.SearchProviderId = id);
        var provider = SearchProviders.GetById(id);
        _status("Search engine: " + provider.Name);
    }

    // ---------- translation ----------

    private void OnTranslationSettingChanged(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _ = _settings.Mutate(s =>
        {
            s.TranslationEndpoint = EndpointBox.Text?.Trim() ?? s.TranslationEndpoint;
            s.TranslationApiKey = ApiKeyBox.Text ?? string.Empty;
            s.TranslationTargetLanguage = TargetLangBox.Text?.Trim() ?? "en";
        });
    }

    private async void OnTestTranslation(object sender, RoutedEventArgs e)
    {
        OnTranslationSettingChanged(sender, e);
        TranslationStatus.Text = "Testing…";
        try
        {
            TranslationStatus.Text = await _translation.TestConnectionAsync();
        }
        catch (Exception ex)
        {
            TranslationStatus.Text = "Connection failed: " + ex.Message;
        }
    }

    // ---------- bookmarks ----------

    private void OnExportBookmarks(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = Localized("Settings.ExportBookmarks", "Export bookmarks"),
            FileName = "aqua-bookmarks.html",
            DefaultExt = ".html",
            Filter = "Bookmarks HTML (*.html)|*.html|All files (*.*)|*.*",
            AddExtension = true,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var html = _bookmarks.ExportToNetscapeHtml();
            File.WriteAllText(dialog.FileName, html, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            var count = _bookmarks.ListAll().Count(b => !b.IsFolder);
            BookmarkStatus.Text = string.Format(
                Localized("Settings.BookmarksExported", "Exported {0} bookmarks to {1}"),
                count,
                Path.GetFileName(dialog.FileName));
            _status(BookmarkStatus.Text);
        }
        catch (Exception ex)
        {
            BookmarkStatus.Text = string.Format(
                Localized("Settings.BookmarksFailed", "Bookmarks file could not be used: {0}"), ex.Message);
        }
    }

    private void OnImportBookmarks(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = Localized("Settings.ImportBookmarks", "Import bookmarks"),
            Filter = "Bookmarks HTML (*.html;*.htm)|*.html;*.htm|All files (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var (added, skipped) = _bookmarks.ImportFromNetscapeHtml(File.ReadAllText(dialog.FileName));
            BookmarkStatus.Text = string.Format(
                Localized("Settings.BookmarksImported", "Imported {0} bookmarks, skipped {1}"),
                added,
                skipped);
            _status(BookmarkStatus.Text);
        }
        catch (Exception ex)
        {
            BookmarkStatus.Text = string.Format(
                Localized("Settings.BookmarksFailed", "Bookmarks file could not be used: {0}"), ex.Message);
        }
    }

    // ---------- privacy ----------

    private void OnClearHistory(object sender, RoutedEventArgs e)
    {
        if (Confirm("Delete all browsing history stored on this computer?"))
        {
            _privacy.ClearHistory();
            _status("Browsing history cleared.");
        }
    }

    private void OnClearDownloads(object sender, RoutedEventArgs e)
    {
        if (Confirm("Remove all download records? Files stay on disk."))
        {
            _privacy.ClearDownloadRecords();
            _status("Download records cleared.");
        }
    }

    private async void OnClearProfile(object sender, RoutedEventArgs e)
    {
        if (!Confirm("Delete cookies and cache for the current profile? You will be signed out of websites."))
        {
            return;
        }

        var tab = _session.ActiveTab;
        if (tab is null)
        {
            _status("Open a page first, then clear its profile data.");
            return;
        }

        await _privacy.ClearProfileDataAsync(
            tab, PrivacyService.ProfileDataKinds.Cookies | PrivacyService.ProfileDataKinds.Cache);
        _status("Cookies and cache cleared for this profile.");
    }

    private static bool Confirm(string message) =>
        MessageBox.Show(message, "Aqua Browser", MessageBoxButton.YesNo, MessageBoxImage.Question)
        == MessageBoxResult.Yes;
}

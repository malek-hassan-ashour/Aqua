namespace Aqua.Browser.Desktop.Views;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Aqua.Browser.Services.Data;

/// <summary>Browsing history: search, open, delete single entries, clear all.</summary>
public sealed partial class HistoryPanel : OverlayPanelBase
{
    private readonly HistoryService _history;
    private readonly Action<string> _openUrl;

    public HistoryPanel(HistoryService history, Action<string> openUrl)
    {
        _history = history;
        _openUrl = openUrl;
        InitializeComponent();

        SearchBox.ToolTip = "Search history (URL or title)";
        Refresh(string.Empty);
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) =>
        Refresh(SearchBox.Text);

    private void Refresh(string query)
    {
        var entries = string.IsNullOrWhiteSpace(query)
            ? _history.Recent(200)
            : _history.Search(query, 200);

        ListHost.Children.Clear();

        if (entries.Count == 0)
        {
            ListHost.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(query)
                    ? "No history yet — visited pages appear here."
                    : "Nothing matches this search.",
                Style = (Style)FindResource("PanelSubText"),
                Margin = new Thickness(0, 10, 0, 0)
            });
            return;
        }

        foreach (var entry in entries)
        {
            ListHost.Children.Add(BuildRow(entry));
        }
    }

    private Border BuildRow(HistoryEntry entry)
    {
        var title = string.IsNullOrWhiteSpace(entry.Title) ? entry.Url : entry.Title;

        var titleBlock = new TextBlock
        {
            Text = title,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FontSize = 13,
            Foreground = TryFindResource("TextPrimaryBrush") as System.Windows.Media.Brush
        };

        var urlBlock = new TextBlock
        {
            Text = HostOf(entry.Url) + " · " + When(entry.VisitedAtUnixMs),
            TextTrimming = TextTrimming.CharacterEllipsis,
            FontSize = 11.5,
            Foreground = TryFindResource("TextSecondaryBrush") as System.Windows.Media.Brush,
            Margin = new Thickness(0, 1, 0, 0)
        };

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(titleBlock);
        texts.Children.Add(urlBlock);

        var delete = new Button
        {
            Style = (Style)FindResource("PanelCloseButton"),
            Width = 24,
            Height = 24,
            ToolTip = "Delete this entry",
            Tag = entry.Id
        };
        delete.Click += OnDeleteEntry;

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(texts, 0);
        Grid.SetColumn(delete, 1);
        grid.Children.Add(texts);
        grid.Children.Add(delete);

        var row = new Border
        {
            Style = (Style)FindResource("PanelRow"),
            Cursor = Cursors.Hand,
            Tag = entry.Url
        };
        row.Child = grid;
        row.MouseLeftButtonUp += OnRowClicked;

        return row;
    }

    private void OnRowClicked(object sender, MouseButtonEventArgs e) =>
        _openUrl(((FrameworkElement)sender).Tag as string ?? string.Empty);

    private void OnDeleteEntry(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is long id)
        {
            _history.DeleteEntry(id);
            Refresh(SearchBox.Text);
        }
    }

    private void OnClearAll(object sender, RoutedEventArgs e)
    {
        var choice = MessageBox.Show(
            "Delete the entire browsing history stored on this computer?",
            "Clear history — Aqua",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (choice == MessageBoxResult.Yes)
        {
            _ = _history.ClearAll();
            Refresh(SearchBox.Text);
        }
    }

    private static string HostOf(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : url;

    private static string When(long unixMs)
    {
        var when = DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToLocalTime();
        var now = DateTimeOffset.Now;
        return when.Date == now.Date
            ? when.ToString("HH:mm")
            : when.ToString("dd MMM yyyy");
    }
}

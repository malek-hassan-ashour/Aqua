namespace Aqua.Browser.Desktop.Views;

using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Controls;
using Aqua.Browser.Desktop.Services;
using Aqua.Browser.Services.Data;

/// <summary>Download manager UI over the real WebView2 download engine.</summary>
public sealed partial class DownloadsPanel : OverlayPanelBase
{
    private readonly DownloadManager _downloads;
    private readonly ConcurrentDictionary<long, Border> _rowById = new();

    public DownloadsPanel(DownloadManager downloads)
    {
        _downloads = downloads;
        InitializeComponent();

        Unloaded += (_, _) =>
        {
            _downloads.RecordsChanged -= OnRecordsChanged;
            _downloads.DownloadChanged -= OnDownloadChanged;
        };

        _downloads.RecordsChanged += OnRecordsChanged;
        _downloads.DownloadChanged += OnDownloadChanged;
        Refresh();
    }

    private void OnRecordsChanged() =>
        Dispatcher.Invoke(Refresh);

    private void OnDownloadChanged(DownloadRecord record) =>
        Dispatcher.Invoke(() => RefreshRow(record));

    private void Refresh()
    {
        ListHost.Children.Clear();
        _rowById.Clear();

        var records = _downloads.Records;
        if (records.Count == 0)
        {
            ListHost.Children.Add(new TextBlock
            {
                Text = "No downloads yet. Files you download appear here with real progress.",
                Style = (Style)FindResource("PanelSubText"),
                Margin = new Thickness(0, 10, 0, 0)
            });
            return;
        }

        foreach (var record in records)
        {
            var row = BuildRow(record);
            _rowById[record.Id] = row;
            ListHost.Children.Add(row);
        }
    }

    private void RefreshRow(DownloadRecord record)
    {
        if (_rowById.TryGetValue(record.Id, out var row))
        {
            var index = ListHost.Children.IndexOf(row);
            if (index >= 0)
            {
                ListHost.Children[index] = BuildRow(record);
                _rowById[record.Id] = (Border)ListHost.Children[index];
            }
        }
    }

    private Border BuildRow(DownloadRecord record)
    {
        var fileName = new TextBlock
        {
            Text = record.FileName,
            FontSize = 13,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = TryFindResource("TextPrimaryBrush") as System.Windows.Media.Brush
        };

        var progress = BuildProgress(record);

        var texts = new StackPanel();
        texts.Children.Add(fileName);
        texts.Children.Add(progress);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        if (_downloads.IsLive(record))
        {
            if (_downloads.IsPausedByUser(record))
            {
                AddAction(actions, "Resume", () => _downloads.Resume(record));
            }
            else
            {
                AddAction(actions, "Pause", () => _downloads.Pause(record));
            }

            AddAction(actions, "Cancel", () => _downloads.Cancel(record));
        }
        else
        {
            AddAction(actions, "Open", () => _downloads.OpenFile(record));
            AddAction(actions, "Folder", () => _downloads.OpenFolder(record));
        }

        AddAction(actions, "Remove", () =>
        {
            _downloads.Remove(record);
            Refresh();
        });

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(texts, 0);
        Grid.SetColumn(actions, 1);
        grid.Children.Add(texts);
        grid.Children.Add(actions);

        return new Border
        {
            Style = (Style)FindResource("PanelRow"),
            Child = grid,
            Tag = record
        };
    }

    private TextBlock BuildProgress(DownloadRecord record)
    {
        var size = FormatSize(record.ReceivedBytes);
        var state = record.State switch
        {
            "completed" => "Completed",
            "in_progress" => "Downloading…",
            "interrupted" => "Interrupted — retry from the site",
            "cancelled" => "Cancelled",
            _ => record.State
        };

        var line = $"{state} · {size}";
        if (record.TotalBytes > 0)
        {
            var percent = (int)Math.Clamp(record.ReceivedBytes * 100.0 / record.TotalBytes, 0, 100);
            line = $"Downloading… {percent}% · {size} of {FormatSize(record.TotalBytes)}";
        }

        return new TextBlock
        {
            Text = line,
            FontSize = 11.5,
            Margin = new Thickness(0, 1, 0, 0),
            Foreground = TryFindResource("TextSecondaryBrush") as System.Windows.Media.Brush
        };
    }

    private void AddAction(StackPanel host, string caption, Action action)
    {
        var button = new Button
        {
            Content = caption,
            Style = (Style)FindResource("PanelActionButton"),
            Margin = new Thickness(0, 0, 6, 0),
            FontSize = 11.5
        };
        button.Click += (_, _) => action();
        host.Children.Add(button);
    }

    private void OnClearList(object sender, RoutedEventArgs e)
    {
        var choice = MessageBox.Show(
            "Remove all download records? The downloaded files themselves are kept on disk.",
            "Clear download list — Aqua",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (choice == MessageBoxResult.Yes)
        {
            _downloads.ClearHistory();
            Refresh();
        }
    }

    private static string FormatSize(long bytes) => bytes < 1024
        ? bytes + " B"
        : bytes < 1024 * 1024
            ? (bytes / 1024.0).ToString("0.#") + " KB"
            : (bytes / 1024.0 / 1024.0).ToString("0.#") + " MB";
}

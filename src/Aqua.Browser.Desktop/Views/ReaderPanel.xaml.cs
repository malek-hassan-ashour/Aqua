namespace Aqua.Browser.Desktop.Views;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Aqua.Browser.Core.Reader;

/// <summary>Clean, distraction-free offline Reader Mode view using the existing Aqua design system.</summary>
public sealed partial class ReaderPanel : OverlayPanelBase
{
    private readonly ExtractedArticle _article;
    private double _bodyFontSize = 15.5;

    public ReaderPanel(ExtractedArticle article)
    {
        _article = article;
        InitializeComponent();
        RenderArticle();
    }

    private void RenderArticle()
    {
        ArticleHost.FlowDirection = _article.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        if (!_article.Success)
        {
            ArticleTitle.Text = "Reader Mode unavailable";
            ArticleMeta.Visibility = Visibility.Collapsed;
            FallbackText.Text = _article.FailureReason
                ?? "Could not extract article content from this page.";
            FallbackText.Visibility = Visibility.Visible;
            CopyButton.IsEnabled = false;
            return;
        }

        ArticleTitle.Text = string.IsNullOrWhiteSpace(_article.Title) ? "Untitled article" : _article.Title;

        var metaParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(_article.Author))
        {
            metaParts.Add(_article.Author);
        }
        if (!string.IsNullOrWhiteSpace(_article.PublishedDate))
        {
            metaParts.Add(_article.PublishedDate);
        }
        if (Uri.TryCreate(_article.SourceUrl, UriKind.Absolute, out var uri))
        {
            metaParts.Add(uri.Host);
        }
        metaParts.Add($"{_article.WordCount} words • Extracted locally");

        ArticleMeta.Text = string.Join("  •  ", metaParts);
        ArticleMeta.Visibility = Visibility.Visible;
        FallbackText.Visibility = Visibility.Collapsed;

        RebuildBlocks();
    }

    private void RebuildBlocks()
    {
        BlocksHost.Children.Clear();

        var primaryBrush = TryFindResource("TextPrimaryBrush") as Brush ?? Brushes.Black;
        var secondaryBrush = TryFindResource("TextSecondaryBrush") as Brush ?? Brushes.Gray;
        var accentBrush = TryFindResource("AccentBrush") as Brush ?? Brushes.Teal;

        foreach (var block in _article.Blocks)
        {
            switch (block.Kind)
            {
                case ReaderBlockKind.Heading:
                    BlocksHost.Children.Add(new TextBlock
                    {
                        Text = block.Text,
                        FontSize = block.Level <= 2 ? _bodyFontSize + 5 : _bodyFontSize + 2.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = primaryBrush,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 14, 0, 6)
                    });
                    break;

                case ReaderBlockKind.Paragraph:
                    BlocksHost.Children.Add(new TextBlock
                    {
                        Text = block.Text,
                        FontSize = _bodyFontSize,
                        LineHeight = _bodyFontSize * 1.62,
                        Foreground = primaryBrush,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 0, 0, 10)
                    });
                    break;

                case ReaderBlockKind.Quote:
                    BlocksHost.Children.Add(new Border
                    {
                        BorderBrush = accentBrush,
                        BorderThickness = _article.IsRtl
                            ? new Thickness(0, 0, 3, 0)
                            : new Thickness(3, 0, 0, 0),
                        Padding = new Thickness(12, 4, 12, 4),
                        Margin = new Thickness(0, 6, 0, 12),
                        Child = new TextBlock
                        {
                            Text = block.Text,
                            FontSize = _bodyFontSize - 0.5,
                            FontStyle = FontStyles.Italic,
                            Foreground = secondaryBrush,
                            TextWrapping = TextWrapping.Wrap
                        }
                    });
                    break;

                case ReaderBlockKind.ListItem:
                    BlocksHost.Children.Add(new TextBlock
                    {
                        Text = "•  " + block.Text,
                        FontSize = _bodyFontSize,
                        LineHeight = _bodyFontSize * 1.5,
                        Foreground = primaryBrush,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(12, 0, 12, 5)
                    });
                    break;

                case ReaderBlockKind.Image when !string.IsNullOrWhiteSpace(block.Text):
                    BlocksHost.Children.Add(new TextBlock
                    {
                        Text = $"[{block.Text}]",
                        FontSize = 12,
                        Foreground = secondaryBrush,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 4, 0, 10)
                    });
                    break;
            }
        }
    }

    private void OnFontSmaller(object sender, RoutedEventArgs e)
    {
        _bodyFontSize = Math.Max(12, _bodyFontSize - 1.5);
        if (_article.Success)
        {
            RebuildBlocks();
        }
    }

    private void OnFontLarger(object sender, RoutedEventArgs e)
    {
        _bodyFontSize = Math.Min(24, _bodyFontSize + 1.5);
        if (_article.Success)
        {
            RebuildBlocks();
        }
    }

    private void OnCopyArticle(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_article.ToPlainText());
            CopyButton.Content = "Copied";
        }
        catch
        {
            CopyButton.Content = "Copy failed";
        }
    }
}

namespace Aqua.Browser.Desktop.Views;

using System.Windows;
using System.Windows.Controls;
using Aqua.Browser.Desktop.Services;

/// <summary>Shows one translation result with the provider disclosure and a copy action.</summary>
public sealed partial class TranslateResultPanel : OverlayPanelBase
{
    private string _translated = string.Empty;

    public TranslateResultPanel(SelectionTranslation result, string providerHost)
    {
        InitializeComponent();

        SourceText.Text = result.Source;
        ResultText.Text = result.Translated;
        _translated = result.Translated;
        TargetHeader.Text = "TRANSLATED" + (result.DetectedLanguage is { } lang ? $" (from {lang})" : string.Empty);
        ProviderNote.Text = "Sent only this selection to " + providerHost + " — an online translation provider you configured.";
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_translated);
            CopyButton.Content = "Copied";
        }
        catch
        {
            CopyButton.Content = "Copy failed";
        }
    }
}

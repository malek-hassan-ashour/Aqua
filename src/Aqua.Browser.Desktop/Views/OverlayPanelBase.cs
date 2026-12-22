namespace Aqua.Browser.Desktop.Views;

using System.Windows;
using System.Windows.Controls;

/// <summary>Base for overlay panels shown over the content host (Esc / ✕ closes).</summary>
public class OverlayPanelBase : UserControl
{
    public event EventHandler? CloseRequested;

    protected OverlayPanelBase()
    {
        Focusable = true;
    }

    protected void RaiseCloseRequested() => CloseRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Wired from the ✕ button in each panel's XAML.</summary>
    protected void OnCloseClick(object sender, RoutedEventArgs e) => RaiseCloseRequested();
}

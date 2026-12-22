namespace Aqua.Browser.Desktop.Services;

using System.Windows;

public partial class PermissionPromptWindow : Window
{
    private readonly TaskCompletionSource<(bool Allow, bool Remember)> _completion = new();

    public PermissionPromptWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => AllowButton.Focus();
    }

    public void Configure(string host, string capability)
    {
        SiteName.Text = host;
        Capability.Text = "This site wants to " + capability.ToLowerInvariant() + ".";
    }

    public Task<(bool Allow, bool Remember)> ShowAsync()
    {
        _ = ShowDialog();
        return _completion.Task;
    }

    private void OnAllow(object sender, RoutedEventArgs e)
    {
        _completion.TrySetResult((true, RememberBox.IsChecked == true));
        Close();
    }

    private void OnDeny(object sender, RoutedEventArgs e)
    {
        _completion.TrySetResult((false, RememberBox.IsChecked == true));
        Close();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        _completion.TrySetResult((false, false));
    }
}

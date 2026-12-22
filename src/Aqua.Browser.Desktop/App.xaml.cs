namespace Aqua.Browser.Desktop;

using System.Windows;
using Aqua.Browser.Desktop.Browsing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            ReportFatal(args.Exception, "UI thread");
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                ReportFatal(ex, "background domain");
            }
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            ReportFatal(args.Exception, "task");
            args.SetObserved();
        };

        try
        {
            _host = AquaHostBuilder.Build();
            await _host.StartAsync();

            var bootstrapper = _host.Services.GetRequiredService<AppBootstrapper>();
            var result = bootstrapper.VerifyWebView2Runtime();
            if (!result.Ok)
            {
                MessageBox.Show(
                    $"Aqua needs the Microsoft Edge WebView2 Runtime to display web pages.\n\n{result.Message}\n\n" +
                    "The browser will exit now. Please install the runtime from:\nhttps://developer.microsoft.com/microsoft-edge/webview2/",
                    "Aqua Browser — WebView2 Runtime missing",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                Shutdown(-1);
                return;
            }

            var window = _host.Services.GetRequiredService<MainWindow>();
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            ReportFatal(ex, "startup");
            Shutdown(-1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            try
            {
                var session = _host.Services.GetService<TabsSession>();
                session?.PersistOpenTabs();
                var bootstrapper = _host.Services.GetService<AppBootstrapper>();
                bootstrapper?.Shutdown();
                await _host.StopAsync(TimeSpan.FromSeconds(5));
                _host.Dispose();
            }
            catch
            {
                // Best-effort clean shutdown.
            }
        }

        base.OnExit(e);
    }

    private static void ReportFatal(Exception ex, string origin)
    {
        try
        {
            MessageBox.Show(
                $"Aqua hit an unexpected error ({origin}) and will try to continue.\n\n{ex.GetType().Name}: {ex.Message}",
                "Aqua Browser",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch
        {
            // Show must never throw during shutdown.
        }
    }
}

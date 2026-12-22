namespace Aqua.Browser.Desktop;

using System.IO;
using System.Net.Http;
using Aqua.Browser.Desktop.Browsing;
using Aqua.Browser.Services.Shield;
using Aqua.Browser.Infrastructure.IO;
using Aqua.Browser.Infrastructure.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Aqua.Browser.Desktop.Services;
using Aqua.Browser.Services.Data;
using Aqua.Browser.Services.Settings;
using Aqua.Browser.Desktop.Shield;
using Aqua.Browser.Core.Shield.Lists;

/// <summary>DI composition root for Aqua Browser (WPF + Generic Host).</summary>
public static class AquaHostBuilder
{
    public static IHost Build()
    {
        var baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AquaBrowser");
        var paths = new AppPaths(baseDir);
        paths.EnsureCreated();

        var host = new HostBuilder()
            .ConfigureServices(services =>
            {
                _ = services.AddSingleton(paths);
                _ = services.AddSingleton(sp => new AppDatabase(paths.DatabasePath));
                _ = services.AddSingleton<SettingsStore>();
                _ = services.AddSingleton<SiteExceptionService>();
                _ = services.AddSingleton<HistoryService>();
                _ = services.AddSingleton<BookmarkService>();
                _ = services.AddSingleton<DownloadStore>();

                // HTTP clients: one for filter downloads, one for translation, one for favicons.
                _ = services.AddHttpClient("filters")
                    .ConfigureHttpClient(c =>
                    {
                        c.Timeout = TimeSpan.FromMinutes(2);
                        c.DefaultRequestHeaders.UserAgent.ParseAdd("AquaBrowser/0.1 (filter list updater)");
                    });
                _ = services.AddHttpClient("translation")
                    .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(20));
                _ = services.AddHttpClient("favicons")
                    .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(10));

                _ = services.AddSingleton(sp =>
                {
                    var settings = sp.GetRequiredService<SettingsStore>();
                    return new ShieldRuntime(
                        settings,
                        sp.GetRequiredService<SiteExceptionService>(),
                        paths.ListsDirectory,
                        BuiltInListPath(),
                        sp.GetRequiredService<ILogger<ShieldRuntime>>());
                });
                _ = services.AddSingleton(sp => new FilterListUpdater(
                    sp.GetRequiredService<IHttpClientFactory>().CreateClient("filters"),
                    sp.GetRequiredService<ILogger<FilterListUpdater>>()));
                _ = services.AddSingleton<ShieldIntegration>();
                _ = services.AddSingleton<DownloadManager>();
                _ = services.AddSingleton<PermissionService>();
                _ = services.AddSingleton(sp => new FaviconService(
                    sp.GetRequiredService<IHttpClientFactory>().CreateClient("favicons"),
                    paths.FaviconsDirectory,
                    sp.GetRequiredService<ILogger<FaviconService>>()));
                _ = services.AddSingleton<ExternalProtocolService>();
                _ = services.AddSingleton<ThemeService>();
                _ = services.AddSingleton<PrivacyService>();
                _ = services.AddSingleton<TranslationService>();
                _ = services.AddSingleton<TabsSession>();
                _ = services.AddSingleton<AppBootstrapper>();
                _ = services.AddSingleton<MainWindow>();
            })
            .ConfigureLogging((context, logging) =>
            {
                _ = logging.SetMinimumLevel(LogLevel.Information);
                _ = logging.AddFilter("Microsoft.Web.WebView2", LogLevel.Warning);
                _ = logging.AddFilter("Microsoft.Extensions.Hosting", LogLevel.Warning);
                _ = logging.AddLocalRollingFile(paths.CurrentLogFilePath);
            })
            .Build();

        return host;
    }

    /// <summary>The bundled starter list travels with the app output.</summary>
    public static string BuiltInListPath() =>
        Path.Combine(AppContext.BaseDirectory, "Resources", "filters", "builtin.txt");
}

namespace Aqua.Browser.Desktop.Services;

using System.IO;
using System.Net.Http;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Aqua.Browser.Desktop.Browsing;
using Microsoft.Extensions.Logging;

/// <summary>
/// Fetches site favicons straight from the site's origin (no third-party icon
/// service), caches them on disk and hands them to tabs.
/// </summary>
public sealed class FaviconService(HttpClient httpClient, string cacheDirectory, ILogger<FaviconService> logger)
{
    public event Action<BrowserTab, ImageSource?>? FaviconReady;

    public async Task UpdateFaviconAsync(BrowserTab tab, string pageUrl)
    {
        try
        {
            if (!Uri.TryCreate(pageUrl, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
            {
                return;
            }

            var cached = ReadCachedFavicon(uri.Host);
            if (cached is not null)
            {
                tab.Favicon = cached;
                return;
            }

            var target = new UriBuilder(uri) { Path = "favicon.ico", Query = string.Empty, Fragment = string.Empty }.Uri;
            using var response = await httpClient.GetAsync(target, HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode)
            {
                return;
            }

            using var stream = await response.Content.ReadAsStreamAsync();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            var bytes = memory.ToArray();
            if (bytes.Length is 0 or > 512 * 1024)
            {
                return;
            }

            var image = Decode(bytes);
            if (image is null)
            {
                return;
            }

            _ = StoreFavicon(uri.Host, bytes);
            tab.Favicon = image;
            FaviconReady?.Invoke(tab, image);
        }
        catch (Exception ex)
        {
            logger.LogDebug("Favicon fetch failed for {Host}: {Message}", uri2Host(pageUrl), ex.Message);
        }
    }

    private static string uri2Host(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.Host : url;

    private BitmapImage? ReadCachedFavicon(string host)
    {
        var path = Path.Combine(cacheDirectory, host.Replace('/', '_') + ".ico");
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return Decode(File.ReadAllBytes(path));
        }
        catch
        {
            return null;
        }
    }

    private bool StoreFavicon(string host, byte[] bytes)
    {
        try
        {
            Directory.CreateDirectory(cacheDirectory);
            var path = Path.Combine(cacheDirectory, host.Replace('/', '_') + ".ico");
            File.WriteAllBytes(path, bytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static BitmapImage? Decode(byte[] bytes)
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(bytes);
            image.EndInit();
            image.Freeze();
            if (image.PixelWidth is 0 or > 512)
            {
                return null;
            }

            return image;
        }
        catch
        {
            return null;
        }
    }
}

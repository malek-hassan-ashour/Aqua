namespace Aqua.Browser.Desktop.Services;

using Aqua.Browser.Services.Data;
using Microsoft.Extensions.Logging;

/// <summary>Clearing of browsing data: local records + WebView2 profile storage.</summary>
public sealed class PrivacyService(
    HistoryService history,
    DownloadStore downloads,
    BookmarkService bookmarks,
    PermissionService permissions,
    ILogger<PrivacyService> logger)
{
    public event Action<string>? Completed;
    public event Action<string>? Failed;

    /// <summary>Clears the local history records (not the WebView2 HTTP cache).</summary>
    public void ClearHistory()
    {
        _ = history.ClearAll();
        Completed?.Invoke("Browsing history cleared");
    }

    /// <summary>Clears download records (files on disk are kept).</summary>
    public void ClearDownloadRecords()
    {
        foreach (var record in downloads.ListAll())
        {
            downloads.Remove(record.Id);
        }

        Completed?.Invoke("Download records cleared");
    }

    public void ClearPermissionGrants()
    {
        permissions.ClearGrants();
        Completed?.Invoke("Remembered permission decisions cleared");
    }

    /// <summary>Deletes all bookmarks (confirmation is asked by the UI).</summary>
    public void ClearBookmarks()
    {
        foreach (var node in bookmarks.ListAll())
        {
            bookmarks.Remove(node.Id);
        }

        Completed?.Invoke("Bookmarks cleared");
    }

    /// <summary>
    /// Clears WebView2 profile data for the active tab's profile using the
    /// supported CoreWebView2Profile APIs. Private profile data is destroyed
    /// automatically by WebView2 when the last private tab closes.
    /// </summary>
    public async Task ClearProfileDataAsync(Browsing.BrowserTab tab, ProfileDataKinds kinds)
    {
        try
        {
            var core = tab.Web.CoreWebView2;
            if (core?.Profile is null)
            {
                Failed?.Invoke("No active profile found");
                return;
            }

            var browsingKinds = Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.DiskCache;
            if (kinds.HasFlag(ProfileDataKinds.Cookies))
            {
                browsingKinds |= Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.Cookies;
            }

            if (kinds.HasFlag(ProfileDataKinds.Cache))
            {
                browsingKinds |= Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.DiskCache;
            }

            if (kinds.HasFlag(ProfileDataKinds.DownloadedFiles))
            {
                browsingKinds |= Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.DownloadHistory;
            }

            await core.Profile.ClearBrowsingDataAsync(browsingKinds);
            Completed?.Invoke("Website data cleared on this profile");
        }
        catch (Exception ex)
        {
            logger.LogWarning("Clear profile data failed: {Message}", ex.Message);
            Failed?.Invoke("Clearing website data failed on this profile");
        }
    }

    [Flags]
    public enum ProfileDataKinds
    {
        None = 0,
        Cookies = 1,
        Cache = 2,
        DownloadedFiles = 4
    }
}

namespace Aqua.Browser.Desktop.Services;

using System.IO;
using System.Text.Json;
using Aqua.Browser.Services.Data;
using Microsoft.Extensions.Logging;

/// <summary>
/// Explicit, origin-aware permission prompts (camera, microphone, location, ...).
/// Remembered decisions are stored locally per origin+kind in the meta table.
/// </summary>
public sealed class PermissionService(AppDatabase db, ILogger<PermissionService> logger)
{
    private const string MetaKey = "permission-grants";

    public async Task<bool> PromptAsync(string? originUri, Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind kind)
    {
        var label = Describe(kind);
        var host = "this site";
        if (Uri.TryCreate(originUri, UriKind.Absolute, out var parsed) && !string.IsNullOrEmpty(parsed.Host))
        {
            host = parsed.Host;
        }

        // Remembered decision?
        var grants = ReadGrants();
        if (grants.TryGetValue(host + "|" + kind, out var remembered))
        {
            return remembered;
        }

        var window = new PermissionPromptWindow
        {
            Owner = System.Windows.Application.Current?.Windows
                .OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive)
        };
        window.Configure(host, label);
        var outcome = await window.ShowAsync();

        if (outcome.Remember)
        {
            grants[host + "|" + kind] = outcome.Allow;
            WriteGrants(grants);
        }

        logger.LogInformation("Permission {Kind} for {Host}: {Decision}", kind, host, outcome.Allow ? "allow" : "deny");
        return outcome.Allow;
    }

    /// <summary>Clears remembered permission grants (privacy control).</summary>
    public void ClearGrants()
    {
        db.Execute("DELETE FROM meta WHERE key = $k", new Microsoft.Data.Sqlite.SqliteParameter("$k", MetaKey));
    }

    private Dictionary<string, bool> ReadGrants()
    {
        try
        {
            var raw = db.Scalar("SELECT value FROM meta WHERE key = $k",
                new Microsoft.Data.Sqlite.SqliteParameter("$k", MetaKey)) as string;
            if (!string.IsNullOrEmpty(raw))
            {
                return JsonSerializer.Deserialize<Dictionary<string, bool>>(raw) ?? [];
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning("Failed to read permission grants: {Message}", ex.Message);
        }

        return [];
    }

    private void WriteGrants(Dictionary<string, bool> grants)
    {
        try
        {
            db.Execute(
                """
                INSERT INTO meta (key, value) VALUES ($k, $v)
                ON CONFLICT(key) DO UPDATE SET value = excluded.value
                """,
                new Microsoft.Data.Sqlite.SqliteParameter("$k", MetaKey),
                new Microsoft.Data.Sqlite.SqliteParameter("$v", JsonSerializer.Serialize(grants)));
        }
        catch (Exception ex)
        {
            logger.LogWarning("Failed to persist permission grants: {Message}", ex.Message);
        }
    }

    public static string Describe(Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind kind) => kind switch
    {
        Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind.Geolocation => "Know your location",
        Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind.Camera => "Use your camera",
        Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind.Microphone => "Use your microphone",
        Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind.Notifications => "Send you notifications",
        Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind.ClipboardRead => "Read your clipboard",
        Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind.Autoplay => "Autoplay media",
        _ => "Use a device capability"
    };
}

public sealed record PermissionDecision(string Host, string Capability, bool Allowed);

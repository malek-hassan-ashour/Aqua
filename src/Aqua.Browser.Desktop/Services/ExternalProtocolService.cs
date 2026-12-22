namespace Aqua.Browser.Desktop.Services;

using System.Diagnostics;
using System.Windows;
using Microsoft.Extensions.Logging;

/// <summary>Confirms then launches external application protocols (mailto:, tel:, ...).</summary>
public sealed class ExternalProtocolService(ILogger<ExternalProtocolService> logger)
{
    /// <summary>Returns true when the user allowed the launch.</summary>
    public Task<bool> RequestAsync(Uri uri, bool userInitiated)
    {
        var scheme = uri.Scheme.ToLowerInvariant();
        var display = uri.ToString();
        if (display.Length > 120)
        {
            display = display[..120] + "…";
        }

        var message = userInitiated
            ? $"This page wants to open:\n{display}"
            : $"A page is trying to open a link with the {scheme} protocol without a click:\n{display}";

        var choice = MessageBox.Show(
            message,
            $"Open {scheme} link? — Aqua",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);

        if (choice != MessageBoxResult.Yes)
        {
            logger.LogInformation("External protocol {Scheme} denied by user", scheme);
            return Task.FromResult(false);
        }

        try
        {
            using var _ = Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });
            logger.LogInformation("External protocol {Scheme} allowed", scheme);
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            logger.LogWarning("External protocol launch failed: {Message}", ex.Message);
            MessageBox.Show(
                $"Windows could not open the {scheme} link because no application is registered for it.",
                "Aqua Browser", MessageBoxButton.OK, MessageBoxImage.Information);
            return Task.FromResult(false);
        }
    }
}

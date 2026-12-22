namespace Aqua.Browser.Desktop.Services;

using System.Diagnostics;
using System.IO;
using Aqua.Browser.Desktop.Browsing;
using Aqua.Browser.Services.Data;
using Aqua.Browser.Services.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Core;

/// <summary>
/// Real downloads driven by the WebView2 download engine: the default dialog is
/// suppressed (Handled), Aqua picks the destination, and pause/resume/cancel are
/// wired to the underlying DownloadOperation (never simulated).
/// </summary>
public sealed class DownloadManager(
    Aqua.Browser.Services.Settings.SettingsStore settings,
    DownloadStore store,
    ILogger<DownloadManager> logger)
{
    private readonly Dictionary<CoreWebView2DownloadOperation, long> _recordByOperation = new();
    private readonly HashSet<long> _pausedByUser = [];

    /// <summary>Raised whenever a download record changes (progress, state).</summary>
    public event Action<DownloadRecord>? DownloadChanged;

    public IReadOnlyList<DownloadRecord> Records { get; private set; } = [];

    public event Action? RecordsChanged;

    public void Reload() => Records = store.ListAll();

    /// <summary>Called from BrowserTab on DownloadStarting (UI thread).</summary>
    public void HandleDownloadStarting(BrowserTab tab, CoreWebView2DownloadStartingEventArgs e)
    {
        try
        {
            // Never show WebView2's own download dialog: Aqua owns the UI.
            e.Handled = true;

            var s = settings.Settings;
            var operation = e.DownloadOperation;
            var suggested = e.ResultFilePath ?? string.Empty;
            var fileName = Path.GetFileName(suggested);
            if (string.IsNullOrEmpty(fileName))
            {
                fileName = "download";
            }

            var directory = s.DownloadFolder;
            if (string.IsNullOrWhiteSpace(directory))
            {
                directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            }

            if (s.AskWhereToSaveDownloads)
            {
                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Save download — Aqua",
                    InitialDirectory = Directory.Exists(directory) ? directory : string.Empty,
                    FileName = Deduplicate(Path.Combine(directory, fileName), fileName),
                    Filter = "All files (*.*)|*.*"
                };
                if (dialog.ShowDialog() != true)
                {
                    e.Cancel = true; // user aborted the whole download
                    return;
                }

                e.ResultFilePath = dialog.FileName;
            }
            else
            {
                var target = Path.Combine(directory, fileName);
                e.ResultFilePath = Deduplicate(target, fileName);
            }

            var record = store.Add(
                operation.Uri ?? string.Empty, fileName, e.ResultFilePath ?? string.Empty, 0);
            _recordByOperation[operation] = record;
            Reload();
            RecordsChanged?.Invoke();

            operation.StateChanged += (_, _) =>
            {
                var id = RecordOf(operation);
                if (id is null)
                {
                    return;
                }

                if (operation.State == CoreWebView2DownloadState.Interrupted && _pausedByUser.Contains(id.Value))
                {
                    // A user-paused download reports "interrupted" with CanResume=true.
                    store.UpdateState(id.Value, "paused");
                }
                else
                {
                    store.UpdateState(id.Value, MapState(operation.State));
                }

                Reload();
                DownloadChanged?.Invoke(GetRecord(id.Value) ?? Fallback(operation, id.Value));
                RecordsChanged?.Invoke();
            };

            operation.BytesReceivedChanged += (_, _) =>
            {
                var id = RecordOf(operation);
                if (id is null)
                {
                    return;
                }

                store.UpdateBytes(id.Value, operation.BytesReceived, (long)(operation.TotalBytesToReceive ?? 0));
                Reload();
                DownloadChanged?.Invoke(GetRecord(id.Value) ?? Fallback(operation, id.Value));
            };
        }
        catch (Exception ex)
        {
            logger.LogWarning("Download start handling failed: {Message}", ex.Message);
        }
    }

    private long? RecordOf(CoreWebView2DownloadOperation operation) =>
        _recordByOperation.TryGetValue(operation, out var id) ? id : null;

    private DownloadRecord? GetRecord(long id) => Records.FirstOrDefault(r => r.Id == id);

    private DownloadRecord Fallback(CoreWebView2DownloadOperation op, long id) => new(
        id, op.Uri ?? string.Empty, Path.GetFileName(op.ResultFilePath ?? string.Empty),
        op.ResultFilePath ?? string.Empty, (long)(op.TotalBytesToReceive ?? 0), op.BytesReceived,
        MapState(op.State), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), null);

    private static string MapState(CoreWebView2DownloadState state) => state switch
    {
        CoreWebView2DownloadState.InProgress => "in_progress",
        CoreWebView2DownloadState.Interrupted => "interrupted",
        CoreWebView2DownloadState.Completed => "completed",
        _ => "unknown"
    };

    /// <summary>Unique file name: name (n).ext — never overwrites an existing file.</summary>
    public static string Deduplicate(string target, string fileName)
    {
        var directory = Path.GetDirectoryName(target) ?? ".";
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        var candidate = target;
        var n = 1;
        while (File.Exists(candidate))
        {
            candidate = Path.Combine(directory, $"{stem} ({n}){ext}");
            n++;
        }

        return candidate;
    }

    // ---------- pause / resume / cancel over the live operations ----------

    private CoreWebView2DownloadOperation? OperationFor(DownloadRecord record)
    {
        foreach (var (operation, id) in _recordByOperation)
        {
            if (id == record.Id)
            {
                return operation;
            }
        }

        return null;
    }

    public bool IsLive(DownloadRecord record) =>
        OperationFor(record) is { State: CoreWebView2DownloadState.InProgress or CoreWebView2DownloadState.Interrupted };

    public bool IsPausedByUser(DownloadRecord record) => _pausedByUser.Contains(record.Id);

    public void Pause(DownloadRecord record)
    {
        if (OperationFor(record) is not { } op)
        {
            return;
        }

        try
        {
            op.Pause();
            _pausedByUser.Add(record.Id);
            store.UpdateState(record.Id, "paused");
            Reload();
            DownloadChanged?.Invoke(GetRecord(record.Id) ?? record);
            RecordsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            logger.LogWarning("Pause failed: {Message}", ex.Message);
        }
    }

    public void Resume(DownloadRecord record)
    {
        if (OperationFor(record) is not { } op)
        {
            return;
        }

        try
        {
            op.Resume();
            _pausedByUser.Remove(record.Id);
            store.UpdateState(record.Id, "in_progress");
            Reload();
            DownloadChanged?.Invoke(GetRecord(record.Id) ?? record);
            RecordsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            logger.LogWarning("Resume failed: {Message}", ex.Message);
        }
    }

    public void Cancel(DownloadRecord record)
    {
        if (OperationFor(record) is not { } op)
        {
            return;
        }

        try
        {
            op.Cancel();
            store.UpdateState(record.Id, "cancelled");
            Reload();
            RecordsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            logger.LogWarning("Cancel failed: {Message}", ex.Message);
        }
    }

    // ---------- record maintenance ----------

    public void OpenFile(DownloadRecord record)
    {
        if (!File.Exists(record.FilePath))
        {
            return;
        }

        _ = SafeLaunch(new ProcessStartInfo(record.FilePath) { UseShellExecute = true });
    }

    public void OpenFolder(DownloadRecord record)
    {
        if (!File.Exists(record.FilePath))
        {
            return;
        }

        var psi = new ProcessStartInfo("explorer.exe", "/select,\"" + record.FilePath + "\"");
        _ = SafeLaunch(psi);
    }

    public void Remove(DownloadRecord record)
    {
        store.Remove(record.Id);
        _pausedByUser.Remove(record.Id);
        Reload();
        RecordsChanged?.Invoke();
    }

    public void ClearHistory()
    {
        foreach (var record in store.ListAll())
        {
            store.Remove(record.Id);
        }

        Reload();
        RecordsChanged?.Invoke();
    }

    private static bool SafeLaunch(ProcessStartInfo psi)
    {
        try
        {
            using var _ = Process.Start(psi);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

namespace Aqua.Browser.Infrastructure.Logging;

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

/// <summary>
/// Local rolling file log provider. No remote sinks, no telemetry: files stay on
/// disk under the Aqua data directory and are pruned by age and size.
/// </summary>
public sealed class RollingFileLoggerProvider : ILoggerProvider
{
    private readonly string _directory;
    private readonly string _prefix;
    private readonly int _maxBytesPerFile;
    private readonly int _retentionDays;
    private readonly ConcurrentDictionary<string, ILogger> _loggers = new();

    public RollingFileLoggerProvider(string filePath, int maxBytesPerFile, int retentionDays)
    {
        _directory = Path.GetDirectoryName(Path.GetFullPath(filePath)) ?? ".";
        _prefix = Path.GetFileNameWithoutExtension(filePath);
        _maxBytesPerFile = maxBytesPerFile;
        _retentionDays = retentionDays;
        Directory.CreateDirectory(_directory);
    }

    public ILogger CreateLogger(string categoryName) =>
        _loggers.GetOrAdd(categoryName, _ => new RollingFileLogger(this, categoryName));

    internal string DirectoryPath => _directory;

    public void Dispose()
    {
        // Files are closed after each append; nothing held open.
    }

    internal void Write(string line)
    {
        lock (this)
        {
            try
            {
                var current = CurrentFilePath();
                File.AppendAllText(current, line + Environment.NewLine);

                if (new FileInfo(current).Length > _maxBytesPerFile)
                {
                    Rotate(current);
                }

                PruneOldFiles();
            }
            catch (IOException)
            {
                // Logging must never crash the browser.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    private string CurrentFilePath() =>
        Path.Combine(_directory, $"{_prefix}-{DateTime.UtcNow:yyyyMMdd}.log");

    private void Rotate(string current)
    {
        var stem = current[..^".log".Length];
        for (var i = 1; i < 100; i++)
        {
            var candidate = $"{stem}.{i}.log";
            if (!File.Exists(candidate))
            {
                try
                {
                    File.Move(current, candidate);
                }
                catch (IOException)
                {
                    // Another process still has the file open; skip this rotation.
                }
                return;
            }
        }
    }

    private void PruneOldFiles()
    {
        try
        {
            var cutoff = DateTime.UtcNow.AddDays(-_retentionDays);
            foreach (var file in Directory.EnumerateFiles(_directory, $"{_prefix}-*.log"))
            {
                if (File.GetLastWriteTimeUtc(file) < cutoff)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (IOException)
                    {
                    }
                }
            }
        }
        catch (IOException)
        {
        }
    }
}

internal sealed class RollingFileLogger(RollingFileLoggerProvider provider, string categoryName) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var message = formatter(state, exception);
        if (string.IsNullOrEmpty(message))
        {
            return;
        }

        var line = $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff}\t{logLevel}\t{categoryName}\t{message}";
        if (exception is not null)
        {
            line += $"\n{exception.GetType().Name}: {exception.Message}";
        }

        provider.Write(line);
    }
}

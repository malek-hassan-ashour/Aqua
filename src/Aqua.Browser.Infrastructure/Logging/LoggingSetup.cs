namespace Aqua.Browser.Infrastructure.Logging;

using Microsoft.Extensions.Logging;

/// <summary>Configures local logging for the application host.</summary>
public static class LoggingSetup
{
    public const int DefaultMaxBytesPerFile = 2_000_000;
    public const int DefaultRetentionDays = 7;

    /// <summary>Adds the local rolling file provider. Nothing leaves the machine.</summary>
    public static ILoggingBuilder AddLocalRollingFile(this ILoggingBuilder builder, string logFilePath,
        int maxBytesPerFile = DefaultMaxBytesPerFile, int retentionDays = DefaultRetentionDays)
    {
        builder.AddProvider(new RollingFileLoggerProvider(logFilePath, maxBytesPerFile, retentionDays));
        return builder;
    }
}

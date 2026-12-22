namespace Aqua.Browser.Services.Shield;

using System.Security.Cryptography;
using System.Text.Json;
using Aqua.Browser.Core.IO;
using Aqua.Browser.Core.Shield.Engine;
using Aqua.Browser.Core.Shield.Lists;
using Microsoft.Extensions.Logging;

public sealed record ListUpdateResult(
    bool Success,
    string ListId,
    int RuleCount,
    string Sha256,
    string? Error,
    DateTimeOffset UpdatedUtc);

public sealed record ListMeta(string ListId, string SourceUrl, int RuleCount, string Sha256, DateTime UpdatedUtc);

/// <summary>
/// Downloads filter lists with validation and atomic replacement, so a failed or
/// corrupt update can never damage the last known good list.
/// </summary>
public sealed class FilterListUpdater(HttpClient httpClient, ILogger<FilterListUpdater> logger)
{
    private const int MaxListBytes = 32 * 1024 * 1024;

    private static readonly JsonSerializerOptions MetaJson = new()
    {
        WriteIndented = false
    };

    public async Task<ListUpdateResult> UpdateAsync(
        FilterListDescriptor descriptor,
        string targetFilePath,
        CancellationToken cancellationToken = default)
    {
        if (descriptor.DefaultUpdateUrl is null)
        {
            return new ListUpdateResult(false, descriptor.Id, 0, string.Empty,
                "list has no update url", DateTimeOffset.UtcNow);
        }

        var started = DateTimeOffset.UtcNow;
        try
        {
            using var response = await httpClient.GetAsync(descriptor.DefaultUpdateUrl, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return Fail(descriptor, $"HTTP {(int)response.StatusCode}");
            }

            if (response.Content.Headers.ContentLength is long declared && declared > MaxListBytes)
            {
                return Fail(descriptor, "list too large");
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            if (bytes.Length == 0 || bytes.Length > MaxListBytes)
            {
                return Fail(descriptor, "empty or oversized body");
            }

            var text = System.Text.Encoding.UTF8.GetString(bytes);
            if (!text.Contains('\n'))
            {
                return Fail(descriptor, "not a filter list");
            }

            // Validation: the content must parse as filter rules with a sane rule count.
            var engine = AdblockEngine.Compile(descriptor.Id, text.Split('\n'));
            var totalRules = engine.Stats.NetworkRules + engine.Stats.ExceptionRules
                + engine.Stats.CosmeticRules;
            if (totalRules < 50)
            {
                return Fail(descriptor, $"too few rules parsed ({totalRules})");
            }

            if (engine.Stats.ParseErrors > totalRules / 2)
            {
                return Fail(descriptor, "parse error rate too high");
            }

            var sha = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

            Directory.CreateDirectory(Path.GetDirectoryName(targetFilePath)!);
            var temp = Path.Combine(Path.GetDirectoryName(targetFilePath)!, descriptor.Id + ".tmp");
            await File.WriteAllTextAsync(temp, text, cancellationToken);
            AtomicFile.MoveAtomic(temp, targetFilePath);

            var meta = new ListMeta(descriptor.Id, descriptor.DefaultUpdateUrl, totalRules, sha, DateTime.UtcNow);
            await File.WriteAllTextAsync(targetFilePath + ".meta.json",
                JsonSerializer.Serialize(meta, MetaJson), cancellationToken);

            logger.LogInformation("Updated {List} to {Count} rules ({Sha})",
                descriptor.Id, totalRules, sha[..12]);

            return new ListUpdateResult(true, descriptor.Id, totalRules, sha, null, started);
        }
        catch (OperationCanceledException)
        {
            return new ListUpdateResult(false, descriptor.Id, 0, string.Empty, "cancelled", DateTimeOffset.UtcNow);
        }
        catch (HttpRequestException ex)
        {
            return Fail(descriptor, "network unreachable: " + ex.Message);
        }
        catch (Exception ex)
        {
            return Fail(descriptor, ex.GetType().Name + ": " + ex.Message);
        }

        ListUpdateResult Fail(FilterListDescriptor d, string error)
        {
            logger.LogWarning("Filter list {Id} update failed: {Error}", d.Id, error);
            return new ListUpdateResult(false, d.Id, 0, string.Empty, error, DateTimeOffset.UtcNow);
        }
    }

    public static ListMeta? ReadMeta(string targetFilePath)
    {
        try
        {
            var path = targetFilePath + ".meta.json";
            if (!File.Exists(path))
            {
                return null;
            }

            return JsonSerializer.Deserialize<ListMeta>(File.ReadAllText(path));
        }
        catch
        {
            return null;
        }
    }
}

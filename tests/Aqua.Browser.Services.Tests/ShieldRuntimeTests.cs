namespace Aqua.Browser.Services.Tests;

using System.Net;
using Aqua.Browser.Services.Data;
using Core.Shield.Engine;
using global::Xunit;
using Microsoft.Extensions.Logging.Abstractions;
using Settings;
using Shield;

public class ShieldRuntimeTests : SqliteTestBase
{
    private static string WriteBuiltinList()
    {
        var path = Path.GetTempFileName();
        File.WriteAllLines(path,
        [
            "||ads.example.com^",
            "||tracker.example.net^",
            "##.ad-slot"
        ]);
        return path;
    }

    private ShieldRuntime NewRuntime(Action<AppSettings>? configure = null, Action<string>? moreLists = null)
    {
        // The runtime keeps its own database alive for the whole test.
        var path = NewPath();
        var db = new AppDatabase(path);
        var settingsStore = new SettingsStore(db);
        if (configure is not null)
        {
            settingsStore.Mutate(configure);
        }

        var listsDir = Path.Combine(Path.GetTempPath(), "aqua-lists-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(listsDir);
        moreLists?.Invoke(listsDir);

        var runtime = new ShieldRuntime(
            settingsStore,
            new SiteExceptionService(db),
            listsDir,
            WriteBuiltinList(),
            NullLogger<ShieldRuntime>.Instance);
        runtime.Initialize();
        // Deterministic: compile downloaded lists synchronously too.
        runtime.ReloadEngines();
        return runtime;
    }

    [Fact]
    public void BuiltinEngineBlocksAdSubresourcesAndCounts()
    {
        var runtime = NewRuntime();
        var result = runtime.EvaluateSubresource(new NetworkRequestContext(
            "https://ads.example.com/banner.js",
            "https://news.example.com/page", ResourceType.Script));

        Assert.True(result.IsBlocked);
        Assert.Equal("aqua-builtin", result.ListId);
        Assert.Equal((1L, 0L, 0L, 0L, 0L), runtime.SessionCounters);
    }

    [Fact]
    public void NonMatchingRequestIsUntouched()
    {
        var runtime = NewRuntime();
        var result = runtime.EvaluateSubresource(new NetworkRequestContext(
            "https://static.example.com/app.js",
            "https://news.example.com/page", ResourceType.Script));
        Assert.False(result.IsBlocked);
    }

    [Fact]
    public void AdBlockOffDisablesBlocking()
    {
        var runtime = NewRuntime(s => s.AdBlockEnabled = false);
        var result = runtime.EvaluateSubresource(new NetworkRequestContext(
            "https://ads.example.com/banner.js",
            "https://news.example.com/page", ResourceType.Script));
        Assert.False(result.IsBlocked);
    }

    [Fact]
    public void TrackerEngineBlockedOnlyInStrictForFirstParty()
    {
        // A downloaded EasyPrivacy-like list with a tracker rule.
        var trackerRule = "||pixel.example.org^";
        var runtime = NewRuntime(
            s => s.ShieldLevel = "balanced",
            listsDir => File.WriteAllLines(Path.Combine(listsDir, "easyprivacy.txt"), [trackerRule]));

        // Balanced: first-party tracker script is allowed...
        var firstParty = runtime.EvaluateSubresource(new NetworkRequestContext(
            "https://pixel.example.org/collect.js",
            "https://pixel.example.org/page", ResourceType.Script));
        Assert.False(firstParty.IsBlocked);

        // ...but third-party trackers are blocked in Balanced too.
        var thirdParty = runtime.EvaluateSubresource(new NetworkRequestContext(
            "https://pixel.example.org/collect.js",
            "https://other-site.com/page", ResourceType.Script));
        Assert.True(thirdParty.IsBlocked);
    }

    [Fact]
    public void CosmeticSelectorsComeFromTheEngine()
    {
        var runtime = NewRuntime();
        Assert.Contains(".ad-slot", runtime.GetCosmeticSelectors("whatever.example.com"));
    }

    [Fact]
    public void DestinationReputationUsesDocumentAndPopupRules()
    {
        var runtime = NewRuntime();
        var (ads, _, _) = runtime.DestinationReputation(
            "https://ads.example.com/landing", "https://video.example.com/watch");
        Assert.True(ads);
    }

    [Fact]
    public void NativeEngineStatusIsReportedTruthfully()
    {
        var runtime = NewRuntime();
        var status = runtime.NativeStatus;

        if (status.Loaded)
        {
            Assert.Null(status.Error);
            Assert.Equal("brave/adblock-rust", runtime.ActiveNetworkEngine);
            Assert.True(status.FilterLines > 0);
        }
        else
        {
            // The native DLL is absent on this host: Aqua must say so, not claim native protection.
            Assert.False(string.IsNullOrWhiteSpace(status.Error));
            Assert.Equal("aqua-managed", runtime.ActiveNetworkEngine);
        }

        // Whichever engine is running, the bundled rules still have to block.
        var blocked = runtime.EvaluateSubresource(new NetworkRequestContext(
            "https://ads.example.com/banner.js",
            "https://news.example.com/page", ResourceType.Script));
        Assert.True(blocked.IsBlocked);
    }

    [Fact]
    public void CorruptDownloadedListDoesNotBreakStartupAndBuiltinStillBlocks()
    {
        var runtime = NewRuntime(moreLists: listsDir =>
        {
            // Binary garbage where the downloaded lists should be.
            File.WriteAllBytes(Path.Combine(listsDir, "easylist.txt"),
                [0xFF, 0xFE, 0x00, 0x01, 0x02, 0x7F, 0x0A, 0xC3, 0x28, 0x0A, 0xFF]);
            File.WriteAllBytes(Path.Combine(listsDir, "easyprivacy.txt"),
                [0x00, 0x00, 0x0A, 0xFF, 0xFE, 0x0A]);
        });

        Assert.True(runtime.Initialized);
        var blocked = runtime.EvaluateSubresource(new NetworkRequestContext(
            "https://ads.example.com/banner.js",
            "https://news.example.com/page", ResourceType.Script));
        Assert.True(blocked.IsBlocked);
    }

    [Fact]
    public void PerSiteExceptionStopsBlocking()
    {
        using var db = NewDb(out _);
        var settingsStore = new SettingsStore(db);
        var exceptions = new SiteExceptionService(db);
        exceptions.Add("ads.example.com", "all");

        var listsDir = Path.Combine(Path.GetTempPath(), "aqua-lists-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(listsDir);
        var runtime = new ShieldRuntime(settingsStore, exceptions, listsDir, WriteBuiltinList(),
            NullLogger<ShieldRuntime>.Instance);
        runtime.Initialize();

        var result = runtime.EvaluateSubresource(new NetworkRequestContext(
            "https://ads.example.com/banner.js",
            "https://news.example.com/page", ResourceType.Script));
        Assert.False(result.IsBlocked);
    }
}

public class FilterListUpdaterTests
{
    private const string BaseUrl = "https://filters.example.com/";

    private static string FakeList(int rules) =>
        "! easylist snapshot\n" +
        string.Join("\n", Enumerable.Range(0, rules).Select(i => $"||rule{i}.example.com^"));

    private static HttpClient ClientFor(HttpStatusCode status, string content)
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(status) { Content = new StringContent(content) });
        return new HttpClient(handler);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromResult(respond(request));
    }

    [Fact]
    public async Task ValidListUpdatesAndWritesMeta()
    {
        using var client = ClientFor(HttpStatusCode.OK, FakeList(200));
        var updater = new FilterListUpdater(client, NullLogger<FilterListUpdater>.Instance);
        var target = Path.GetTempFileName();
        File.Delete(target);

        var result = await updater.UpdateAsync(
            Core.Shield.Lists.KnownLists.All[1] /* easylist */, target);

        Assert.True(result.Success);
        Assert.True(result.RuleCount >= 200);
        Assert.True(File.Exists(target));
        Assert.True(File.Exists(target + ".meta.json"));
        var meta = FilterListUpdater.ReadMeta(target);
        Assert.NotNull(meta);
        Assert.Equal("easylist", meta!.ListId);
        Assert.Equal(64, meta.Sha256.Length);
    }

    [Fact]
    public async Task HttpFailureKeepsLastGoodList()
    {
        var target = Path.GetTempFileName();
        File.WriteAllText(target, "||good.example.com^\n");
        using var client = ClientFor(HttpStatusCode.ServiceUnavailable, "down");
        var updater = new FilterListUpdater(client, NullLogger<FilterListUpdater>.Instance);

        var result = await updater.UpdateAsync(
            Core.Shield.Lists.KnownLists.All[1], target);

        Assert.False(result.Success);
        Assert.Contains("503", result.Error);
        Assert.Equal("||good.example.com^\n", File.ReadAllText(target));
    }

    [Fact]
    public async Task GarbageContentIsRejected()
    {
        using var client = ClientFor(HttpStatusCode.OK, "this is not a filter list");
        var updater = new FilterListUpdater(client, NullLogger<FilterListUpdater>.Instance);
        var target = Path.Combine(Path.GetTempPath(), "aqua-list-" + Guid.NewGuid().ToString("N") + ".txt");

        var result = await updater.UpdateAsync(
            Core.Shield.Lists.KnownLists.All[1], target);

        Assert.False(result.Success);
        Assert.False(File.Exists(target));
    }

    [Fact]
    public async Task CorruptBodyIsRejectedAndLastValidCopyIsKept()
    {
        var target = Path.Combine(Path.GetTempPath(), "aqua-list-" + Guid.NewGuid().ToString("N") + ".txt");
        const string lastGood = "||good.example.com^\n";
        File.WriteAllText(target, lastGood);
        var before = File.ReadAllBytes(target);

        // Binary garbage with newlines: it parses to zero usable rules.
        var corrupt = new byte[] { 0xFF, 0xFE, 0x00, 0x01, 0x0A, 0xC3, 0x28, 0x0A, 0x7F, 0x0A };
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(corrupt)
        });

        using var client = new HttpClient(handler);
        var updater = new FilterListUpdater(client, NullLogger<FilterListUpdater>.Instance);

        var result = await updater.UpdateAsync(Core.Shield.Lists.KnownLists.All[1], target);

        Assert.False(result.Success);
        Assert.Equal(before, File.ReadAllBytes(target));
        Assert.False(File.Exists(target + ".meta.json"));
    }

    [Fact]
    public async Task TinyListIsRejected()
    {
        using var client = ClientFor(HttpStatusCode.OK, FakeList(10));
        var updater = new FilterListUpdater(client, NullLogger<FilterListUpdater>.Instance);
        var target = Path.Combine(Path.GetTempPath(), "aqua-list-" + Guid.NewGuid().ToString("N") + ".txt");

        var result = await updater.UpdateAsync(
            Core.Shield.Lists.KnownLists.All[1], target);

        Assert.False(result.Success);
        Assert.Contains("too few rules", result.Error);
    }
}

namespace Aqua.Browser.Services.Tests;

using System.Text.Json;
using Aqua.Browser.Core.Shield.Native;
using Xunit;

/// <summary>
/// Integration tests for the native brave/adblock-rust bridge
/// (<c>native/aqua-adblock-ffi</c>). They drive the real library when it sits next to
/// the test binaries, and assert the honest failure contract when it does not: no test
/// here can pass by pretending the native engine loaded.
/// </summary>
public sealed class NativeShieldInteropTests
{
    private const string Rules = """
        ||ads.example.com^
        @@||ads.example.com/allowed.js$script
        news.example.com##.promo-banner
        """;

    [Fact]
    public void NativeEngine_BlocksMatchingAdRequest_AndAllowsNormalRequest()
    {
        if (!BraveAdblockNative.TryCreate(Rules, out var engine, out var error))
        {
            // No native library for this platform/architecture: the adapter must say so.
            Assert.False(string.IsNullOrWhiteSpace(error));
            Assert.Null(engine);
            return;
        }

        using var native = engine!;

        var blocked = native.CheckNetwork(
            "https://ads.example.com/banner.js", "https://news.example.com/page", "script");
        Assert.True(blocked.Matched);

        var normal = native.CheckNetwork(
            "https://static.example.com/app.js", "https://news.example.com/page", "script");
        Assert.False(normal.Matched);

        var excepted = native.CheckNetwork(
            "https://ads.example.com/allowed.js", "https://news.example.com/page", "script");
        Assert.False(excepted.Matched);
    }

    [Fact]
    public void NativeEngine_ReturnsCosmeticSelectorsForAPage()
    {
        if (!BraveAdblockNative.TryCreate(Rules, out var engine, out var error))
        {
            Assert.False(string.IsNullOrWhiteSpace(error));
            return;
        }

        using var native = engine!;
        var json = native.GetCosmeticResourcesJson("https://news.example.com/");
        Assert.False(string.IsNullOrWhiteSpace(json));

        using var document = JsonDocument.Parse(json!);
        var selectors = document.RootElement.GetProperty("hide_selectors")
            .EnumerateArray()
            .Select(e => e.GetString())
            .ToList();

        Assert.Contains(".promo-banner", selectors);
    }

    [Fact]
    public void NativeEngine_RejectsGarbageRulesWithoutCrashing()
    {
        // Even a nonsense filter list must not take the process down: the C ABI
        // is panic-safe, so either the engine loads with zero rules or it reports an error.
        var created = BraveAdblockNative.TryCreate("\u0000\u0001 not a filter list", out var engine, out var error);
        if (created)
        {
            using var native = engine!;
            var decision = native.CheckNetwork(
                "https://example.com/app.js", "https://example.com/", "script");
            Assert.False(decision.Matched);
        }
        else
        {
            Assert.False(string.IsNullOrWhiteSpace(error));
        }
    }
}

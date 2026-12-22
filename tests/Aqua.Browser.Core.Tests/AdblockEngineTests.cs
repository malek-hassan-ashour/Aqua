namespace Aqua.Browser.Core.Tests;

using global::Xunit;
using Shield.Engine;

public class AdblockEngineTests
{
    private static NetworkRequestContext Ctx(string url, string doc = "https://news.example.com/page1",
        ResourceType type = ResourceType.Script) =>
        new(url, doc, type);

    [Fact]
    public void PlainDomainAnchorBlocksSubdomainsButNotLookalikes()
    {
        var engine = AdblockEngine.Compile("test", ["||ads.example.com^"]);

        Assert.True(engine.MatchNetworkRequest(Ctx("https://ads.example.com/banner.js")).IsBlocked);
        Assert.True(engine.MatchNetworkRequest(Ctx("https://cdn.ads.example.com/x.js")).IsBlocked);
        Assert.False(engine.MatchNetworkRequest(Ctx("https://notads.example.com/x.js")).IsBlocked);
        Assert.False(engine.MatchNetworkRequest(Ctx("https://example.com/x.js")).IsBlocked);
    }

    [Fact]
    public void SeparatorAndWildcardsWork()
    {
        var engine = AdblockEngine.Compile("test", ["||example.com/path^", "/banner/*/img^"]);

        Assert.True(engine.MatchNetworkRequest(Ctx("https://example.com/path?a=1")).IsBlocked);
        Assert.False(engine.MatchNetworkRequest(Ctx("https://example.com/pathology")).IsBlocked);

        Assert.True(engine.MatchNetworkRequest(Ctx("https://site.org/banner/x/img")).IsBlocked);
        Assert.True(engine.MatchNetworkRequest(Ctx("https://site.org/banner/123/img")).IsBlocked);
        Assert.False(engine.MatchNetworkRequest(Ctx("https://site.org/banner/img")).IsBlocked);
    }

    [Fact]
    public void ExceptionRulesAllow()
    {
        var engine = AdblockEngine.Compile("test",
        [
            "||ads.example.com^",
            "@@||ads.example.com^$script"
        ]);

        var result = engine.MatchNetworkRequest(Ctx("https://ads.example.com/banner.js", type: ResourceType.Script));
        Assert.True(result.IsAllowed);
        var img = engine.MatchNetworkRequest(Ctx("https://ads.example.com/banner.png", type: ResourceType.Image));
        Assert.True(img.IsBlocked);
    }

    [Fact]
    public void ImportantBeatsException()
    {
        var engine = AdblockEngine.Compile("test",
        [
            "@@||ads.example.com^$script",
            "||ads.example.com^$script,important"
        ]);

        Assert.True(engine.MatchNetworkRequest(Ctx("https://ads.example.com/x.js", type: ResourceType.Script)).IsBlocked);
    }

    [Fact]
    public void ImportantExceptionBeatsEverything()
    {
        var engine = AdblockEngine.Compile("test",
        [
            "||ads.example.com^$script,important",
            "@@||ads.example.com^$script,important"
        ]);

        Assert.True(engine.MatchNetworkRequest(Ctx("https://ads.example.com/x.js", type: ResourceType.Script)).IsAllowed);
    }

    [Fact]
    public void BadFilterDisablesRule()
    {
        var engine = AdblockEngine.Compile("test",
        [
            "||ads.example.com^",
            "||ads.example.com^$badfilter"
        ]);

        Assert.False(engine.MatchNetworkRequest(Ctx("https://ads.example.com/x.js")).IsBlocked);
    }

    [Fact]
    public void ContentTypeOptionsRestrict()
    {
        var engine = AdblockEngine.Compile("test", ["||media.example.com^$image"]);

        Assert.True(engine.MatchNetworkRequest(Ctx("https://media.example.com/x.png", type: ResourceType.Image)).IsBlocked);
        Assert.False(engine.MatchNetworkRequest(Ctx("https://media.example.com/x.js", type: ResourceType.Script)).IsBlocked);
    }

    [Fact]
    public void ThirdPartyOption()
    {
        var engine = AdblockEngine.Compile("test", ["/tracker.js$third-party"]);

        // Third-party: different site than document
        Assert.True(engine.MatchNetworkRequest(Ctx("https://tracker.net/tracker.js", doc: "https://news.example.com")).IsBlocked);
        // First-party: same registrable domain
        Assert.False(engine.MatchNetworkRequest(Ctx("https://example.com/tracker.js", doc: "https://news.example.com")).IsBlocked);
    }

    [Fact]
    public void DomainOptionMatchAndNegation()
    {
        var engine = AdblockEngine.Compile("test", ["||ads.net^$domain=example.com|~sub.example.com"]);

        Assert.True(engine.MatchNetworkRequest(Ctx("https://ads.net/x.js", doc: "https://example.com/x")).IsBlocked);
        Assert.True(engine.MatchNetworkRequest(Ctx("https://ads.net/x.js", doc: "https://page.example.com/x")).IsBlocked);
        Assert.False(engine.MatchNetworkRequest(Ctx("https://ads.net/x.js", doc: "https://sub.example.com/x")).IsBlocked);
        Assert.False(engine.MatchNetworkRequest(Ctx("https://ads.net/x.js", doc: "https://other.org/x")).IsBlocked);
    }

    [Fact]
    public void PopupOptionAppliesOnlyToPopupContext()
    {
        var engine = AdblockEngine.Compile("test", ["||popupads.com^$popup"]);

        Assert.True(engine.MatchNetworkRequest(new NetworkRequestContext(
            "https://popupads.com/landing", "https://video.example.com/watch",
            ResourceType.Document, IsPopup: true)).IsBlocked);
        Assert.False(engine.MatchNetworkRequest(new NetworkRequestContext(
            "https://popupads.com/landing", "https://video.example.com/watch",
            ResourceType.Document)).IsBlocked);
    }

    [Fact]
    public void DefaultRulesDoNotBlockTopLevelDocuments()
    {
        var engine = AdblockEngine.Compile("test", ["||ads.example.com^"]);

        var nav = engine.MatchNetworkRequest(new NetworkRequestContext(
            "https://ads.example.com/", "https://news.example.com/", ResourceType.Document));
        Assert.False(nav.IsBlocked);
    }

    [Fact]
    public void DocumentOptionBlocksTopLevelNavigation()
    {
        var engine = AdblockEngine.Compile("test", ["||redirectads.example^$document"]);

        var nav = engine.MatchNetworkRequest(new NetworkRequestContext(
            "https://redirectads.example/landing", "https://video.example.com/watch", ResourceType.Document));
        Assert.True(nav.IsBlocked);
    }

    [Fact]
    public void CosmeticSelectorsMergeGenericSpecificAndExceptions()
    {
        var engine = AdblockEngine.Compile("test",
        [
            "##.ad-banner",
            "example.com##.site-specific-ad",
            "~forums.example.com,example.com##.another-ad",
            "forums.example.com#@#.ad-banner"
        ]);

        var page = engine.GetCosmeticSelectors("example.com");
        Assert.Contains(".ad-banner", page);
        Assert.Contains(".site-specific-ad", page);
        Assert.Contains(".another-ad", page);

        var forums = engine.GetCosmeticSelectors("forums.example.com");
        Assert.DoesNotContain(".ad-banner", forums);       // host exception
        Assert.Contains(".site-specific-ad", forums);       // host-specific still applies to subdomain
        Assert.DoesNotContain(".another-ad", forums);       // negated host
    }

    [Fact]
    public void ScriptletRulesAreRejected()
    {
        var engine = AdblockEngine.Compile("test",
        [
            "example.com##+js(set-constant, ads, 0)",
            "example.com##.hide-me"
        ]);

        Assert.Single(engine.GetCosmeticSelectors("example.com"));
        Assert.Equal(1, engine.Stats.UnsupportedRules);
    }

    [Fact]
    public void CspAndRedirectOptionsAreCountedUnsupported()
    {
        var engine = AdblockEngine.Compile("test",
        [
            "||example.com^$csp=script-src 'none'",
            "||example.com^$removeparam=utm_source"
        ]);

        Assert.Equal(2, engine.Stats.UnsupportedRules);
        Assert.Equal(0, engine.Stats.NetworkRules);
    }

    [Fact]
    public void EngineStatsArePopulated()
    {
        var engine = AdblockEngine.Compile("test",
        [
            "||ads.com^",
            "@@||ads.com^$image",
            "##.ad",
            "! comment line",
            "example.com##.x"
        ]);

        Assert.Equal(1, engine.Stats.NetworkRules);
        Assert.Equal(1, engine.Stats.ExceptionRules);
        Assert.Equal(2, engine.Stats.CosmeticRules);
    }

    [Fact]
    public void StartAndEndAnchors()
    {
        var engine = AdblockEngine.Compile("test", ["|https://tracker.example|", "|http://bad.example^"]);

        Assert.True(engine.MatchNetworkRequest(Ctx("https://tracker.example")).IsBlocked);
        Assert.False(engine.MatchNetworkRequest(Ctx("https://tracker.example/path")).IsBlocked);
        Assert.True(engine.MatchNetworkRequest(Ctx("http://bad.example/x")).IsBlocked);
    }
}

namespace Aqua.Browser.Core.Tests;

using global::Xunit;
using Shield.Policy;
using Shield.Threat;

public class RedirectClassifierTests
{
    private static NavigationSignals Signals(
        string target = "https://ads.landing.example/offer",
        string source = "https://video.example.com/watch?v=1",
        bool newWindow = false,
        bool? gesture = null,
        bool adList = true,
        bool tracker = false,
        bool threat = false,
        bool chain = false) =>
        new(target, source, newWindow, gesture, adList, tracker, threat, chain);

    [Fact]
    public void ThreatMatchesAlwaysWarn()
    {
        var verdict = RedirectClassifier.Classify(Signals(threat: true));
        Assert.Equal(NavigationVerdict.WarnUser, verdict);
    }

    [Fact]
    public void AdDestinationInNewWindowIsBlocked()
    {
        var verdict = RedirectClassifier.Classify(Signals(newWindow: true));
        Assert.Equal(NavigationVerdict.BlockNewWindow, verdict);
    }

    [Fact]
    public void UnsolicitedNewWindowWithoutGestureIsBlocked()
    {
        // Clean destination but no user gesture: classic pop-under.
        var verdict = RedirectClassifier.Classify(Signals(
            newWindow: true, gesture: false, adList: false));
        Assert.Equal(NavigationVerdict.BlockNewWindow, verdict);
    }

    [Fact]
    public void UserRequestedNewTabWithCleanDestinationIsAllowed()
    {
        var verdict = RedirectClassifier.Classify(Signals(
            target: "https://github.com/aqua", newWindow: true, gesture: true, adList: false));
        Assert.Equal(NavigationVerdict.Allow, verdict);
    }

    [Fact]
    public void SameTabAdRedirectWithoutGestureIsBlocked()
    {
        var verdict = RedirectClassifier.Classify(Signals(newWindow: false, gesture: false));
        Assert.Equal(NavigationVerdict.BlockAndStay, verdict);
    }

    [Fact]
    public void SameTabSuspiciousChainIsBlockedEvenWithUnknownGesture()
    {
        var verdict = RedirectClassifier.Classify(Signals(newWindow: false, gesture: null, chain: true));
        Assert.Equal(NavigationVerdict.BlockAndStay, verdict);
    }

    [Fact]
    public void LegitimateUserClickSameTabIsAllowed()
    {
        var verdict = RedirectClassifier.Classify(Signals(
            target: "https://wikipedia.org/article", newWindow: false, gesture: true, adList: false));
        Assert.Equal(NavigationVerdict.Allow, verdict);
    }

    [Fact]
    public void AdListTargetWithUserGestureSameTabIsAllowedButCounted()
    {
        // Deliberately permissive: never break a real user click-through.
        var verdict = RedirectClassifier.Classify(Signals(newWindow: false, gesture: true));
        Assert.Equal(NavigationVerdict.Allow, verdict);
    }

    [Fact]
    public void SuspiciousRedirectChainHeuristic()
    {
        Assert.True(RedirectClassifier.IsSuspiciousRedirectChain(
            blockedRequestCountInLastSeconds: 5,
            window: TimeSpan.FromSeconds(3),
            targetDifferentSite: true,
            navigationHasNoUserGesture: true));

        Assert.False(RedirectClassifier.IsSuspiciousRedirectChain(
            blockedRequestCountInLastSeconds: 5,
            window: TimeSpan.FromSeconds(3),
            targetDifferentSite: true,
            navigationHasNoUserGesture: false));

        Assert.False(RedirectClassifier.IsSuspiciousRedirectChain(
            blockedRequestCountInLastSeconds: 1,
            window: TimeSpan.FromSeconds(3),
            targetDifferentSite: true,
            navigationHasNoUserGesture: true));
    }
}

public class HostsListParserTests
{
    [Fact]
    public void HostsLinesBecomeDomainAnchorRules()
    {
        var lines = new[]
        {
            "# comment",
            "127.0.0.0 localhost",
            "0.0.0.0 ads.tracker.example",
            "0.0.0.0 analytics.evil.example",
            "",
            "banner.example.net"
        };

        var rules = HostsListParser.ToFilterLines(lines).ToList();
        Assert.Contains("||ads.tracker.example^", rules);
        Assert.Contains("||analytics.evil.example^", rules);
        Assert.Contains("||banner.example.net^", rules);
        Assert.Equal(3, rules.Count);
    }
}

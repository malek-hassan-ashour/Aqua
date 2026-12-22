namespace Aqua.Browser.Core.Shield.Policy;

/// <summary>What the browser should do with an observed navigation attempt.</summary>
public enum NavigationVerdict
{
    /// <summary>Navigation is legitimate, let it proceed.</summary>
    Allow = 0,

    /// <summary>Cancel the navigation and keep the user on the current page.</summary>
    BlockAndStay = 1,

    /// <summary>Do not open the requested new window; the original page stays untouched.</summary>
    BlockNewWindow = 2,

    /// <summary>Destination is flagged as malicious/phishing: show a warning interstitial.</summary>
    WarnUser = 3
}

/// <summary>Signals available to the classifier for one navigation attempt.</summary>
public sealed record NavigationSignals(
    string TargetUrl,
    string SourcePageUrl,
    bool NewWindowRequested,
    bool? UserGesture,          // null when the platform does not expose the signal
    bool TargetOnAdList,        // target host/URL matched the advertising lists
    bool TargetOnTrackerList,   // target matched the privacy/tracker lists
    bool TargetOnThreatList,    // target matched the malicious-domain lists
    bool SuspiciousRedirectChain); // target appeared right after ad/redirect patterns on the source page

/// <summary>
/// Multi-signal policy engine deciding whether a navigation (especially new windows
/// and same-tab redirects triggered around video play buttons) should proceed.
/// Pure logic: no WebView2 dependency, fully unit-testable.
/// </summary>
public static class RedirectClassifier
{
    /// <summary>
    /// Classification rules, in priority order:
    /// 1. Threat-list matches always warn the user (never silent).
    /// 2. New windows to ad/tracker/redirect destinations are blocked while the page stays usable.
    /// 3. New windows without any user gesture are unsolicited pop-ups: blocked (pop-under guard).
    /// 4. Same-tab ad redirects with no gesture or a suspicious chain are blocked, staying on the page.
    /// 5. Anything driven by a user gesture that is not on a block list is allowed.
    /// </summary>
    public static NavigationVerdict Classify(NavigationSignals s)
    {
        if (s.TargetOnThreatList)
        {
            return NavigationVerdict.WarnUser;
        }

        if (s.NewWindowRequested)
        {
            if (s.TargetOnAdList || s.TargetOnTrackerList || s.SuspiciousRedirectChain)
            {
                return NavigationVerdict.BlockNewWindow;
            }

            if (s.UserGesture == false)
            {
                // Unsolicited pop-up / pop-under.
                return NavigationVerdict.BlockNewWindow;
            }

            // Gesture present, clean destination: allow (legitimate "open in new tab").
            return NavigationVerdict.Allow;
        }

        // Same-tab navigation.
        if (s.TargetOnAdList && (s.UserGesture is null or false || s.SuspiciousRedirectChain))
        {
            return NavigationVerdict.BlockAndStay;
        }

        if (s.TargetOnAdList && s.SuspiciousRedirectChain)
        {
            return NavigationVerdict.BlockAndStay;
        }

        return NavigationVerdict.Allow;
    }

    /// <summary>
    /// Detects a suspicious redirect chain: navigation happens shortly after other
    /// blocked ad events on the same page. The caller supplies observed evidence.
    /// </summary>
    public static bool IsSuspiciousRedirectChain(
        int blockedRequestCountInLastSeconds,
        TimeSpan window,
        bool targetDifferentSite,
        bool navigationHasNoUserGesture)
    {
        if (window <= TimeSpan.Zero)
        {
            return false;
        }

        return blockedRequestCountInLastSeconds >= 3
            && targetDifferentSite
            && navigationHasNoUserGesture;
    }
}

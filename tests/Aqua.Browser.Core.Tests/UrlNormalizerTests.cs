namespace Aqua.Browser.Core.Tests;

using Browsing;
using global::Xunit;

public class UrlNormalizerTests
{
    private static readonly SearchProvider Search = SearchProviders.Default;

    [Theory]
    [InlineData("https://example.com/path", "https://example.com/path")]
    [InlineData("http://example.com", "http://example.com/")]
    [InlineData("aqua://newtab", "aqua://newtab/")]
    public void AbsoluteUrlsNavigate(string input, string expected)
    {
        var r = UrlNormalizer.Resolve(input, Search);
        Assert.True(!r.IsSearch);
        Assert.Equal(expected, r.Url!.ToString());
    }

    [Theory]
    [InlineData("example.com", "https://example.com/")]
    [InlineData("example.com/page?id=1", "https://example.com/page?id=1")]
    [InlineData("sub.example.co.uk", "https://sub.example.co.uk/")]
    public void BareDomainsGetHttps(string input, string expected)
    {
        var r = UrlNormalizer.Resolve(input, Search);
        Assert.False(r.IsSearch);
        Assert.Equal(expected, r.Url!.ToString());
    }

    [Fact]
    public void LocalhostNavigates()
    {
        var r = UrlNormalizer.Resolve("localhost:8080", Search);
        Assert.False(r.IsSearch);
        Assert.Equal("https://localhost:8080/", r.Url!.ToString());
    }

    [Theory]
    [InlineData("how to boil eggs")]
    [InlineData("a b c")]
    [InlineData("weather in cairo today")]
    public void SentencesBecomeSearch(string input)
    {
        var r = UrlNormalizer.Resolve(input, Search);
        Assert.True(r.IsSearch);
        Assert.Equal(input, r.SearchQuery);
        Assert.Null(r.Url);
    }

    [Fact]
    public void SearchProviderTemplateIsUsed()
    {
        var provider = SearchProviders.GetById("duckduckgo");
        var uri = provider.BuildSearchUri("aqua browser");
        Assert.StartsWith("https://duckduckgo.com/?q=", uri.ToString());
        Assert.Contains("aqua%20browser", uri.AbsoluteUri);
    }

    [Fact]
    public void DangerousSchemeIsNotNavigated()
    {
        var r = UrlNormalizer.Resolve("javascript:alert(1)", Search);
        Assert.True(r.IsSearch); // falls back to a search query, never executed
    }

    [Theory]
    [InlineData("example.com", "example.com")]
    [InlineData("www.example.com", "example.com")]
    [InlineData("a.b.example.com", "example.com")]
    [InlineData("sub.example.co.uk", "example.co.uk")]
    [InlineData("site.com.br", "site.com.br")]
    public void RegistrableDomainIsApproximated(string host, string expected)
    {
        Assert.Equal(expected, UrlNormalizer.GetRegistrableDomain(host));
    }
}

public class UrlSafetyTests
{
    [Theory]
    [InlineData("https://site.com", SchemeKind.Web)]
    [InlineData("http://site.com", SchemeKind.Web)]
    [InlineData("aqua://newtab", SchemeKind.Internal)]
    [InlineData("mailto:someone@example.com", SchemeKind.ExternalProtocol)]
    [InlineData("tel:+201234567890", SchemeKind.ExternalProtocol)]
    [InlineData("file:///C:/Windows/System32", SchemeKind.Dangerous)]
    [InlineData("javascript:alert(1)", SchemeKind.Dangerous)]
    [InlineData("data:text/html,hi", SchemeKind.Dangerous)]
    [InlineData("unknownproto://x", SchemeKind.ExternalProtocol)]
    public void SchemesAreClassified(string url, SchemeKind expected)
    {
        var uri = new Uri(url);
        Assert.Equal(expected, UrlSafety.Classify(uri));
    }
}

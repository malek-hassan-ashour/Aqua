namespace Aqua.Browser.Services.Tests;

using System.Net;
using System.Net.Http.Json;
using global::Xunit;
using Microsoft.Extensions.Logging.Abstractions;
using Translation;

public class TranslationProviderTests
{
    private static HttpClient ClientFor(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new(new StubHandler(respond));

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromResult(respond(request));
    }

    private static LibreTranslateProvider Provider(HttpClient client) =>
        new(client, () => new Uri("https://translate.example.org"), () => null,
            NullLogger<LibreTranslateProvider>.Instance);

    [Fact]
    public async Task TranslateReturnsTextAndDetectedLanguage()
    {
        using var client = ClientFor(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """
                {"translatedText":"مرحبا","detectedLanguage":[{"language":"en","confidence":1.0}]}
                """)
        });

        var provider = Provider(client);
        var result = await provider.TranslateAsync("hello", "auto", "ar", CancellationToken.None);

        Assert.Equal("مرحبا", result.TranslatedText);
        Assert.Equal("en", result.DetectedSourceLanguage);
        Assert.Equal("libretranslate", result.ProviderId);
    }

    [Fact]
    public async Task LanguagesListIsParsed()
    {
        using var client = ClientFor(req => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new object[]
            {
                new { code = "en", name = "English" },
                new { code = "ar", name = "Arabic" }
            })
        });

        var provider = Provider(client);
        var languages = await provider.GetLanguagesAsync(CancellationToken.None);

        Assert.Equal(2, languages.Count);
        Assert.Contains(languages, l => l.Code == "ar");
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, Core.Translation.TranslationFailure.RateLimited)]
    [InlineData(HttpStatusCode.Forbidden, Core.Translation.TranslationFailure.KeyRequired)]
    [InlineData(HttpStatusCode.BadRequest, Core.Translation.TranslationFailure.UnsupportedLanguage)]
    public async Task StatusCodesMapToFailureKinds(HttpStatusCode status, Core.Translation.TranslationFailure expected)
    {
        using var client = ClientFor(_ => new HttpResponseMessage(status));
        var provider = Provider(client);

        var ex = await Assert.ThrowsAsync<Core.Translation.TranslationException>(() =>
            provider.TranslateAsync("hi", "auto", "ar", CancellationToken.None));
        Assert.Equal(expected, ex.Reason);
    }

    [Fact]
    public async Task NetworkErrorsBecomeUnreachable()
    {
        using var client = ClientFor(_ => throw new HttpRequestException("socket gone"));
        var provider = Provider(client);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            provider.TranslateAsync("hi", "auto", "ar", CancellationToken.None));
    }
}

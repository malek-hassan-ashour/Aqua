namespace Aqua.Browser.Core.Tests;

using Aqua.Browser.Core.Reader;
using Xunit;

public sealed class ArticleExtractorTests
{
    [Fact]
    public void Extract_EnglishArticle_StripsNoiseAndPreservesStructure()
    {
        const string html = """
            <!doctype html>
            <html lang="en">
            <head>
              <title>Ignored Site Title</title>
              <meta property="og:title" content="Deep Sea Conservation" />
              <meta name="author" content="Nadia Hassan" />
              <meta property="article:published_time" content="2026-12-20" />
            </head>
            <body>
              <nav><a href="/">Home</a><a href="/about">About</a></nav>
              <script>window.ad = true;</script>
              <article>
                <h1>Deep Sea Conservation</h1>
                <p>Protecting ocean ecosystems requires long-term international cooperation, careful monitoring of coral reefs, and meaningful limits on destructive fishing practices across vulnerable marine habitats.</p>
                <h2>Why Coral Reefs Matter</h2>
                <p>Coral reefs shelter roughly a quarter of all known marine species while protecting coastal communities from severe storms, erosion, and rising sea levels around the world.</p>
                <blockquote>Healthy oceans regulate our climate and sustain billions of livelihoods.</blockquote>
                <ul>
                  <li>Expand marine protected areas near coastal nurseries</li>
                  <li>Reduce plastic runoff entering river deltas</li>
                </ul>
                <img src="/images/reef.jpg" alt="Healthy coral reef" />
              </article>
              <footer>Copyright 2026</footer>
            </body>
            </html>
            """;

        var result = ArticleExtractor.Extract(html, "https://example.org/news/reef");

        Assert.True(result.Success);
        Assert.False(result.IsRtl);
        Assert.Equal("Deep Sea Conservation", result.Title);
        Assert.Equal("Nadia Hassan", result.Author);
        Assert.Equal("2026-12-20", result.PublishedDate);
        Assert.Contains(result.Blocks, b => b.Kind == ReaderBlockKind.Heading && b.Text == "Why Coral Reefs Matter");
        Assert.Contains(result.Blocks, b => b.Kind == ReaderBlockKind.Quote);
        Assert.Contains(result.Blocks, b => b.Kind == ReaderBlockKind.ListItem);
        Assert.Contains(result.Blocks, b => b.Kind == ReaderBlockKind.Image && b.Url == "https://example.org/images/reef.jpg");
        Assert.DoesNotContain(result.Blocks, b => b.Text.Contains("window.ad"));
        Assert.DoesNotContain(result.Blocks, b => b.Text.Contains("Copyright 2026"));
    }

    [Fact]
    public void Extract_ArabicArticle_DetectsRtlDirection()
    {
        const string html = """
            <!doctype html>
            <html lang="ar" dir="rtl">
            <body>
              <article>
                <h1>حماية البيئة البحرية في البحر المتوسط</h1>
                <p>تعد حماية الشعاب المرجانية والمناطق الساحلية من أهم الأولويات البيئية في العصر الحديث، حيث تعتمد ملايين الأسر على الموارد البحرية المتجددة في الغذاء والعمل والسياحة المستدامة.</p>
                <p>يساعد تقليل التلوث البلاستيكي وإنشاء المحميات الطبيعية على استعادة التنوع البيولوجي البحري وضمان بيئة صحية للأجيال القادمة في جميع الدول المطلة على البحر.</p>
              </article>
            </body>
            </html>
            """;

        var result = ArticleExtractor.Extract(html, "https://example.org/ar/sea");

        Assert.True(result.Success);
        Assert.True(result.IsRtl);
        Assert.Equal("حماية البيئة البحرية في البحر المتوسط", result.Title);
        Assert.True(result.WordCount >= 35);
    }

    [Fact]
    public void Extract_NonArticlePage_ReturnsFailureHonestFallback()
    {
        const string html = "<html><body><nav>Home</nav><p>Short notice.</p></body></html>";

        var result = ArticleExtractor.Extract(html, "https://example.org/");

        Assert.False(result.Success);
        Assert.NotNull(result.FailureReason);
        Assert.Empty(result.Blocks);
    }
}

namespace Aqua.Browser.Core.Reader;

using System.Net;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

public enum ReaderBlockKind
{
    Heading,
    Paragraph,
    Quote,
    ListItem,
    Image
}

public sealed record ReaderBlock(
    ReaderBlockKind Kind,
    string Text,
    string? Url = null,
    int Level = 2);

public sealed record ExtractedArticle(
    bool Success,
    string Title,
    string? Author,
    string? PublishedDate,
    string SourceUrl,
    bool IsRtl,
    IReadOnlyList<ReaderBlock> Blocks,
    string? FailureReason = null)
{
    public int WordCount =>
        Blocks.Where(b => b.Kind != ReaderBlockKind.Image)
              .Sum(b => b.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length);

    public string ToPlainText()
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(Title))
        {
            sb.AppendLine(Title);
            sb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(Author) || !string.IsNullOrWhiteSpace(PublishedDate))
        {
            sb.AppendLine(string.Join(" • ", new[] { Author, PublishedDate }.Where(s => !string.IsNullOrWhiteSpace(s))));
            sb.AppendLine();
        }

        foreach (var block in Blocks)
        {
            switch (block.Kind)
            {
                case ReaderBlockKind.Heading:
                    sb.AppendLine(block.Text);
                    sb.AppendLine();
                    break;
                case ReaderBlockKind.Paragraph:
                    sb.AppendLine(block.Text);
                    sb.AppendLine();
                    break;
                case ReaderBlockKind.Quote:
                    sb.AppendLine("> " + block.Text);
                    sb.AppendLine();
                    break;
                case ReaderBlockKind.ListItem:
                    sb.AppendLine("• " + block.Text);
                    break;
                case ReaderBlockKind.Image when !string.IsNullOrWhiteSpace(block.Text):
                    sb.AppendLine($"[Image: {block.Text}]");
                    sb.AppendLine();
                    break;
            }
        }

        return sb.ToString().Trim();
    }

    public static ExtractedArticle Failed(string sourceUrl, string reason) =>
        new(false, string.Empty, null, null, sourceUrl, false, Array.Empty<ReaderBlock>(), reason);
}

/// <summary>
/// Offline article extractor for Reader Mode, built on AngleSharp (MIT), the
/// HTML5 parser used by the browser. All parsing happens in memory on the
/// user's device: no page content is ever sent to a remote service, and the
/// parser never fetches subresources.
/// </summary>
public static class ArticleExtractor
{
    private const int MinimumWordCount = 35;
    private const int MaximumImages = 6;

    private static readonly string[] NoiseSelectors =
    [
        "script", "style", "noscript", "svg", "iframe", "object", "embed", "canvas",
        "nav", "aside", "footer", "form", "template", "button"
    ];

    private static readonly string[] TitleMetaKeys = ["og:title", "twitter:title"];
    private static readonly string[] AuthorMetaKeys = ["author", "article:author", "parsely-author", "twitter:creator"];
    private static readonly string[] DateMetaKeys = ["article:published_time", "pubdate", "date", "dc.date.issued"];

    private static readonly HtmlParser Parser = new();

    public static ExtractedArticle Extract(string? html, string sourceUrl = "")
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return ExtractedArticle.Failed(sourceUrl, "No page content was available to extract.");
        }

        IDocument document;
        try
        {
            document = Parser.ParseDocument(html);
        }
        catch (Exception ex)
        {
            return ExtractedArticle.Failed(sourceUrl, "This page could not be parsed as HTML: " + ex.Message);
        }

        var hasRtlHint = HasRtlHint(document);
        var title = ExtractMeta(document, TitleMetaKeys);
        var author = ExtractMeta(document, AuthorMetaKeys);
        var publishedDate = ExtractMeta(document, DateMetaKeys);

        // Remove chrome that never belongs in Reader Mode before selecting a region.
        foreach (var selector in NoiseSelectors)
        {
            foreach (var node in document.QuerySelectorAll(selector).ToArray())
            {
                node.Remove();
            }
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            var h1 = document.QuerySelector("h1");
            if (h1 is not null)
            {
                title = CleanText(h1.TextContent);
            }
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            title = CleanText(document.Title);
        }

        var region = SelectBestRegion(document);
        if (region is null)
        {
            return ExtractedArticle.Failed(sourceUrl, "This page has no readable body to extract.");
        }

        var baseUri = Uri.TryCreate(sourceUrl, UriKind.Absolute, out var parsed) ? parsed : null;
        var blocks = ParseBlocks(region, baseUri);

        var totalWords = blocks
            .Where(b => b.Kind != ReaderBlockKind.Image)
            .Sum(b => b.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length);

        if (totalWords < MinimumWordCount)
        {
            return ExtractedArticle.Failed(
                sourceUrl,
                "This page does not look like a readable article (not enough main text found).");
        }

        var sampleText = title + " " + string.Join(" ", blocks.Take(10).Select(b => b.Text));
        var isRtl = hasRtlHint || HasDominantRtlCharacters(sampleText);

        return new ExtractedArticle(
            Success: true,
            Title: title ?? string.Empty,
            Author: string.IsNullOrWhiteSpace(author) ? null : author,
            PublishedDate: string.IsNullOrWhiteSpace(publishedDate) ? null : publishedDate,
            SourceUrl: sourceUrl,
            IsRtl: isRtl,
            Blocks: blocks);
    }

    /// <summary>Prefers the richest &lt;article&gt;, then &lt;main&gt;, then &lt;body&gt;.</summary>
    private static IElement? SelectBestRegion(IDocument document)
    {
        IElement? best = null;
        var bestWords = 0;
        foreach (var article in document.QuerySelectorAll("article"))
        {
            var words = CountWords(article.TextContent);
            if (words > bestWords)
            {
                best = article;
                bestWords = words;
            }
        }

        if (best is not null && bestWords >= MinimumWordCount)
        {
            return best;
        }

        var main = document.QuerySelector("main");
        if (main is not null && CountWords(main.TextContent) >= MinimumWordCount)
        {
            return main;
        }

        return document.Body ?? document.DocumentElement;
    }

    private static List<ReaderBlock> ParseBlocks(IElement region, Uri? baseUri)
    {
        var blocks = new List<ReaderBlock>();
        var seenText = new HashSet<string>(StringComparer.Ordinal);

        foreach (var element in region.QuerySelectorAll("h2, h3, h4, p, blockquote, li, img"))
        {
            if (string.Equals(element.LocalName, "img", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Skip blocks nested inside an element already captured (e.g. li inside li).
            if (element.ParentElement?.Closest("blockquote, li") is { } outer &&
                !string.Equals(outer.LocalName, element.LocalName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = CleanText(element.TextContent);
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            var tag = element.LocalName.ToLowerInvariant();

            // Skip very short boilerplate lines in paragraphs.
            if (tag == "p" && text.Length < 20)
            {
                continue;
            }

            if (!seenText.Add(text))
            {
                continue;
            }

            switch (tag)
            {
                case "h2":
                    blocks.Add(new ReaderBlock(ReaderBlockKind.Heading, text, Level: 2));
                    break;
                case "h3":
                    blocks.Add(new ReaderBlock(ReaderBlockKind.Heading, text, Level: 3));
                    break;
                case "h4":
                    blocks.Add(new ReaderBlock(ReaderBlockKind.Heading, text, Level: 4));
                    break;
                case "blockquote":
                    blocks.Add(new ReaderBlock(ReaderBlockKind.Quote, text));
                    break;
                case "li":
                    if (text.Length >= 8)
                    {
                        blocks.Add(new ReaderBlock(ReaderBlockKind.ListItem, text));
                    }
                    break;
                default:
                    blocks.Add(new ReaderBlock(ReaderBlockKind.Paragraph, text));
                    break;
            }
        }

        // Capture up to six meaningful images with absolute http(s) URLs.
        var imgCount = 0;
        foreach (var img in region.QuerySelectorAll("img"))
        {
            if (imgCount >= MaximumImages)
            {
                break;
            }

            var rawSrc = (img.GetAttribute("src") ?? img.GetAttribute("data-src") ?? string.Empty).Trim();
            if (rawSrc.Length == 0 || rawSrc.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var resolved = ResolveHttpUrl(rawSrc, baseUri);
            if (resolved is null)
            {
                continue;
            }

            var alt = CleanText(img.GetAttribute("alt") ?? string.Empty);
            blocks.Add(new ReaderBlock(ReaderBlockKind.Image, alt, Url: resolved));
            imgCount++;
        }

        return blocks;
    }

    private static string? ResolveHttpUrl(string rawSrc, Uri? baseUri)
    {
        var decoded = WebUtility.HtmlDecode(rawSrc);

        if (Uri.TryCreate(decoded, UriKind.Absolute, out var absolute) && IsHttp(absolute))
        {
            return absolute.ToString();
        }

        if (baseUri is not null && Uri.TryCreate(baseUri, decoded, out var relative) && IsHttp(relative))
        {
            return relative.ToString();
        }

        return null;
    }

    private static bool IsHttp(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;

    private static string? ExtractMeta(IDocument document, string[] keys)
    {
        var keySet = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
        foreach (var meta in document.QuerySelectorAll("meta"))
        {
            var key = meta.GetAttribute("name") ?? meta.GetAttribute("property") ?? meta.GetAttribute("itemprop");
            if (key is null || !keySet.Contains(key.Trim()))
            {
                continue;
            }

            var value = CleanText(meta.GetAttribute("content") ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    private static bool HasRtlHint(IDocument document)
    {
        var html = document.DocumentElement;
        if (html is not null)
        {
            var dir = html.GetAttribute("dir");
            if (string.Equals(dir, "rtl", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var lang = html.GetAttribute("lang");
            if (IsRtlLanguage(lang))
            {
                return true;
            }
        }

        if (document.Body?.GetAttribute("dir") is { } bodyDir &&
            string.Equals(bodyDir, "rtl", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var element in document.QuerySelectorAll("[dir='rtl'], [dir='RTL']"))
        {
            _ = element;
            return true;
        }

        return false;
    }

    private static bool IsRtlLanguage(string? lang)
    {
        if (string.IsNullOrWhiteSpace(lang))
        {
            return false;
        }

        var primary = lang.Split('-', StringSplitOptions.RemoveEmptyEntries)[0];
        return primary.Equals("ar", StringComparison.OrdinalIgnoreCase)
            || primary.Equals("he", StringComparison.OrdinalIgnoreCase)
            || primary.Equals("fa", StringComparison.OrdinalIgnoreCase)
            || primary.Equals("ur", StringComparison.OrdinalIgnoreCase);
    }

    private static string CleanText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var decoded = WebUtility.HtmlDecode(raw);
        var sb = new StringBuilder(decoded.Length);
        var lastWasSpace = false;
        foreach (var ch in decoded)
        {
            if (char.IsWhiteSpace(ch))
            {
                if (!lastWasSpace)
                {
                    sb.Append(' ');
                    lastWasSpace = true;
                }

                continue;
            }

            sb.Append(ch);
            lastWasSpace = false;
        }

        return sb.ToString().Trim();
    }

    private static int CountWords(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? 0
            : CleanText(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    private static bool HasDominantRtlCharacters(string text)
    {
        var rtl = 0;
        var ltr = 0;
        foreach (var ch in text)
        {
            if (ch is >= '\u0600' and <= '\u06FF' or >= '\u0750' and <= '\u077F' or >= '\u0590' and <= '\u05FF')
            {
                rtl++;
            }
            else if (char.IsLetter(ch))
            {
                ltr++;
            }
        }

        return rtl > 10 && rtl >= ltr / 2;
    }
}

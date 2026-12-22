namespace Aqua.Browser.Services.Tests;

using Aqua.Browser.Services.Data;
using Xunit;

public sealed class BookmarkExportImportTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly AppDatabase _db;
    private readonly BookmarkService _bookmarks;

    public BookmarkExportImportTests()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"aqua-bm-test-{Guid.NewGuid():N}.db");
        _db = new AppDatabase(_tempDbPath);
        _bookmarks = new BookmarkService(_db);
    }

    [Fact]
    public void ExportAndImport_RoundTripsFoldersAndRejectsUnsafeSchemes()
    {
        var folder = _bookmarks.AddFolder("Research");
        _bookmarks.AddBookmark("https://example.com/article", "Ocean Study", folder);
        _bookmarks.AddBookmark("https://github.com/brave/adblock-rust", "Adblock Rust");

        var html = _bookmarks.ExportToNetscapeHtml();
        Assert.Contains("NETSCAPE-Bookmark-file-1", html);
        Assert.Contains("Ocean Study", html);
        Assert.Contains("Research", html);

        var injected = html + "\n<DT><A HREF=\"javascript:alert(1)\">Bad</A>\n";

        var targetDbPath = Path.Combine(Path.GetTempPath(), $"aqua-bm-target-{Guid.NewGuid():N}.db");
        try
        {
            using var targetDb = new AppDatabase(targetDbPath);
            var targetService = new BookmarkService(targetDb);

            var (added, skipped) = targetService.ImportFromNetscapeHtml(injected);

            Assert.Equal(2, added);
            Assert.Equal(1, skipped);
            var all = targetService.ListAll();
            Assert.Contains(all, b => b.IsFolder && b.Title == "Research");
            Assert.Contains(all, b => !b.IsFolder && b.Url == "https://example.com/article");
            Assert.DoesNotContain(all, b => b.Url.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            TryDelete(targetDbPath);
        }
    }

    public void Dispose()
    {
        _db.Dispose();
        TryDelete(_tempDbPath);
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore temp cleanup errors.
        }
    }
}

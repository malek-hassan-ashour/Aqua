namespace Aqua.Browser.Services.Tests;

using Data;
using global::Xunit;

/// <summary>Base providing temp SQLite databases and cleanup.</summary>
public class SqliteTestBase : IDisposable
{
    private readonly List<string> _paths = [];

    protected string NewPath() =>
        Path.Combine(Path.GetTempPath(), "aqua-test-" + Guid.NewGuid().ToString("N") + ".db");

    protected AppDatabase NewDb(out string path)
    {
        path = NewPath();
        _paths.Add(path);
        return new AppDatabase(path);
    }

    public void Dispose()
    {
        foreach (var p in _paths)
        {
            try
            {
                foreach (var ext in new[] { "", "-wal", "-shm" })
                {
                    var f = p + ext;
                    if (File.Exists(f))
                    {
                        File.Delete(f);
                    }
                }
            }
            catch
            {
                // temp cleanup best effort
            }
        }
    }
}

public class DatabaseTests : SqliteTestBase
{
    [Fact]
    public void MigrationsCreateSchemaWithVersion1()
    {
        using var db = NewDb(out _);
        Assert.Equal(1, db.UserVersion);
        Assert.Equal(0L, new HistoryService(db).Count());
        Assert.Empty(new BookmarkService(db).ListAll());
        Assert.Empty(new DownloadStore(db).ListAll());
    }

    [Fact]
    public void MigrationIsIdempotentOnReopen()
    {
        var path = NewPath();
        using (var db = new AppDatabase(path))
        {
            Assert.Equal(1, db.UserVersion);
        }
        using (var db2 = new AppDatabase(path))
        {
            Assert.Equal(1, db2.UserVersion);
        }
    }
}

public class HistoryTests : SqliteTestBase
{
    [Fact]
    public void AddSearchDeleteClear()
    {
        using var db = NewDb(out _);
        var history = new HistoryService(db);
        history.AddVisit("https://example.com/page1", "Example One");
        history.AddVisit("https://github.com/dotnet", "GitHub");
        history.AddVisit("https://wikipedia.org/x", "Wiki");
        Assert.Equal(3, history.Count());

        var found = history.Search("github");
        Assert.Single(found);
        Assert.Equal("GitHub", found[0].Title);

        history.DeleteEntry(found[0].Id);
        Assert.Equal(2, history.Count());

        history.ClearAll();
        Assert.Equal(0, history.Count());
    }

    [Fact]
    public void InternalPagesAndBlankUrlsAreNeverRecorded()
    {
        using var db = NewDb(out _);
        var history = new HistoryService(db);
        history.AddVisit("aqua://newtab", "New Tab");
        history.AddVisit("", "");
        Assert.Equal(0, history.Count());
    }

    [Fact]
    public void RecentIsOrderedByVisitTime()
    {
        using var db = NewDb(out _);
        var history = new HistoryService(db);
        history.AddVisit("https://first.com", "first");
        Thread.Sleep(5);
        history.AddVisit("https://second.com", "second");
        var recent = history.Recent(2);
        Assert.Equal("https://second.com", recent[0].Url);
    }
}

public class BookmarkTests : SqliteTestBase
{
    [Fact]
    public void AddPreventsDuplicateUrlsPerFolder()
    {
        using var db = NewDb(out _);
        var bookmarks = new BookmarkService(db);
        var first = bookmarks.AddBookmark("https://example.com", "Example");
        var second = bookmarks.AddBookmark("https://example.com", "Example");
        Assert.Equal(first, second);
        Assert.Single(bookmarks.ListAll());
    }

    [Fact]
    public void FoldersOrganizeAndSearchWorks()
    {
        using var db = NewDb(out _);
        var bookmarks = new BookmarkService(db);
        var folder = bookmarks.AddFolder("Work");
        _ = bookmarks.AddBookmark("https://github.com", "GitHub", folder);
        _ = bookmarks.AddBookmark("https://example.com", "Example");
        _ = bookmarks.AddBookmark("https://news.ycombinator.com", "HN", folder);

        var children = bookmarks.ChildrenOf(folder);
        Assert.Equal(2, children.Count);
        Assert.All(children, c => Assert.Equal(folder, c.ParentId));

        var search = bookmarks.Search("git");
        Assert.Single(search);
    }

    [Fact]
    public void UpdateAndRemoveWork()
    {
        using var db = NewDb(out _);
        var bookmarks = new BookmarkService(db);
        var id = bookmarks.AddBookmark("https://example.com", "Old");
        bookmarks.Update(id, "New", "https://new.example.com");
        var all = bookmarks.ListAll();
        Assert.Equal("New", all[0].Title);
        Assert.Equal("https://new.example.com", all[0].Url);

        bookmarks.Remove(id);
        Assert.Empty(bookmarks.ListAll());
    }
}

public class DownloadStoreTests : SqliteTestBase
{
    [Fact]
    public void RecordLifecycleIsPersisted()
    {
        using var db = NewDb(out _);
        var store = new DownloadStore(db);
        var id = store.Add("https://example.com/file.zip", "file.zip", @"C:\Users\a\Downloads\file.zip", 1024);
        store.UpdateProgress(id, 512);
        store.UpdateState(id, "completed", 1024);

        var list = store.ListAll();
        var record = Assert.Single(list);
        Assert.Equal("completed", record.State);
        Assert.Equal(1024, record.ReceivedBytes);
        Assert.NotNull(record.CompletedAtUnixMs);

        store.Remove(id);
        Assert.Empty(store.ListAll());
    }
}

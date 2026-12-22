namespace Aqua.Browser.Services.Data;

using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

public sealed record BookmarkNode(
    long Id,
    long? ParentId,
    string Title,
    string Url,
    bool IsFolder,
    int Position,
    long CreatedAtUnixMs);

/// <summary>Bookmarks with optional folder grouping. Duplicated URLs per folder are prevented.</summary>
public sealed class BookmarkService(AppDatabase db)
{
    public long AddBookmark(string url, string title, long? parentId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        var existing = db.Scalar(
            "SELECT id FROM bookmarks WHERE url = $url AND parent_id IS $parent LIMIT 1",
            new SqliteParameter("$url", url),
            new SqliteParameter("$parent", parentId is null ? DBNull.Value : parentId));
        if (existing is not null)
        {
            return Convert.ToInt64(existing);
        }

        var position = Convert.ToInt64(db.Scalar(
            "SELECT COALESCE(MAX(position) + 1, 0) FROM bookmarks WHERE parent_id IS $parent",
            new SqliteParameter("$parent", parentId is null ? DBNull.Value : parentId)) ?? 0L);

        db.Execute(
            """
            INSERT INTO bookmarks (parent_id, title, url, position, is_folder, created_at)
            VALUES ($parent, $title, $url, $pos, 0, $ts)
            """,
            new SqliteParameter("$parent", parentId is null ? DBNull.Value : parentId),
            new SqliteParameter("$title", title ?? string.Empty),
            new SqliteParameter("$url", url),
            new SqliteParameter("$pos", position),
            new SqliteParameter("$ts", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));

        return db.LastInsertRowId();
    }

    public long AddFolder(string name, long? parentId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        db.Execute(
            """
            INSERT INTO bookmarks (parent_id, title, url, position, is_folder, created_at)
            VALUES ($parent, $title, '', 0, 1, $ts)
            """,
            new SqliteParameter("$parent", parentId is null ? DBNull.Value : parentId),
            new SqliteParameter("$title", name),
            new SqliteParameter("$ts", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        return db.LastInsertRowId();
    }

    public List<BookmarkNode> ListAll() =>
        db.Query(
            "SELECT id, parent_id, title, url, is_folder, position, created_at FROM bookmarks ORDER BY position",
            Map);

    public List<BookmarkNode> ChildrenOf(long? parentId) =>
        db.Query(
            """
            SELECT id, parent_id, title, url, is_folder, position, created_at FROM bookmarks
            WHERE parent_id IS $parent ORDER BY position
            """,
            Map,
            new SqliteParameter("$parent", parentId is null ? DBNull.Value : parentId));

    public List<BookmarkNode> Search(string query)
    {
        var like = "%" + (query ?? string.Empty).Trim() + "%";
        return db.Query(
            """
            SELECT id, parent_id, title, url, is_folder, position, created_at FROM bookmarks
            WHERE url LIKE $q OR title LIKE $q ORDER BY position
            """,
            Map,
            new SqliteParameter("$q", like));
    }

    public void Update(long id, string title, string? url)
    {
        db.Execute(
            "UPDATE bookmarks SET title = $title, url = COALESCE($url, url) WHERE id = $id",
            new SqliteParameter("$title", title),
            new SqliteParameter("$url", url is null ? DBNull.Value : url),
            new SqliteParameter("$id", id));
    }

    public void Move(long id, long? newParentId)
    {
        db.Execute(
            "UPDATE bookmarks SET parent_id = $parent WHERE id = $id",
            new SqliteParameter("$parent", newParentId is null ? DBNull.Value : newParentId),
            new SqliteParameter("$id", id));
    }

    public void Remove(long id) =>
        db.Execute("DELETE FROM bookmarks WHERE id = $id", new SqliteParameter("$id", id));


    /// <summary>Exports bookmarks and folders using the standard Netscape Bookmark HTML format.</summary>
    public string ExportToNetscapeHtml()
    {
        var all = ListAll();
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE NETSCAPE-Bookmark-file-1>");
        sb.AppendLine("<META HTTP-EQUIV=\"Content-Type\" CONTENT=\"text/html; charset=UTF-8\">");
        sb.AppendLine("<TITLE>Aqua Bookmarks</TITLE>");
        sb.AppendLine("<H1>Aqua Bookmarks</H1>");
        sb.AppendLine("<DL><p>");
        WriteFolderNodes(sb, all, null, 1);
        sb.AppendLine("</DL><p>");
        return sb.ToString();
    }

    private static void WriteFolderNodes(StringBuilder sb, List<BookmarkNode> all, long? parentId, int depth)
    {
        var indent = new string(' ', depth * 4);
        foreach (var node in all.Where(n => n.ParentId == parentId).OrderBy(n => n.Position))
        {
            var title = WebUtility.HtmlEncode(node.Title);
            if (node.IsFolder)
            {
                sb.AppendLine($"{indent}<DT><H3>{title}</H3>");
                sb.AppendLine($"{indent}<DL><p>");
                WriteFolderNodes(sb, all, node.Id, depth + 1);
                sb.AppendLine($"{indent}</DL><p>");
            }
            else
            {
                var url = WebUtility.HtmlEncode(node.Url);
                var addDate = node.CreatedAtUnixMs / 1000;
                sb.AppendLine($"{indent}<DT><A HREF=\"{url}\" ADD_DATE=\"{addDate}\">{title}</A>");
            }
        }
    }

    /// <summary>
    /// Imports bookmarks and folders from Netscape Bookmark HTML.
    /// Unsafe schemes (javascript:, vbscript:, data:, etc.) are rejected.
    /// </summary>
    public (int Added, int Skipped) ImportFromNetscapeHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return (0, 0);
        }

        var added = 0;
        var skipped = 0;
        var folderStack = new Stack<long?>();
        folderStack.Push(null);

        var tokenRegex = new Regex(
            @"<H3\b[^>]*>(.*?)</H3>|<A\b[^>]*HREF\s*=\s*[""']([^""']+)[""'][^>]*>(.*?)</A>|</DL>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        foreach (Match m in tokenRegex.Matches(html))
        {
            if (m.Value.StartsWith("</DL", StringComparison.OrdinalIgnoreCase))
            {
                if (folderStack.Count > 1)
                {
                    folderStack.Pop();
                }
                continue;
            }

            if (m.Groups[1].Success)
            {
                var folderName = WebUtility.HtmlDecode(m.Groups[1].Value).Trim();
                if (!string.IsNullOrWhiteSpace(folderName))
                {
                    var folderId = AddFolder(folderName, folderStack.Peek());
                    folderStack.Push(folderId);
                }
                continue;
            }

            if (m.Groups[2].Success)
            {
                var url = WebUtility.HtmlDecode(m.Groups[2].Value).Trim();
                var title = WebUtility.HtmlDecode(m.Groups[3].Value).Trim();

                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    skipped++;
                    continue;
                }

                AddBookmark(url, string.IsNullOrWhiteSpace(title) ? url : title, folderStack.Peek());
                added++;
            }
        }

        return (added, skipped);
    }

    private static BookmarkNode Map(SqliteDataReader r) => new(
        r.GetInt64(0),
        r.IsDBNull(1) ? null : r.GetInt64(1),
        r.IsDBNull(2) ? string.Empty : r.GetString(2),
        r.IsDBNull(3) ? string.Empty : r.GetString(3),
        r.GetInt64(4) != 0,
        (int)r.GetInt64(5),
        r.GetInt64(6));
}

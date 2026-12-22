namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// The file's pages, numbered from 1 (<c>fileformat2.html</c> 1.2). A page belongs to one b-tree or one overflow chain, so
/// each is given out once: a second request is a cycle or a page two structures claim, and the file is malformed. That
/// also bounds the work a crafted file can cause by the file's own size.
/// </summary>
internal sealed class SqlitePages(Stream file, SqliteDatabaseHeader header)
{
    private readonly HashSet<long> taken = [];

    /// <summary>The bytes of each page that hold content.</summary>
    internal int UsableSize => header.UsableSize;

    /// <summary>The most content bytes the file could hold.</summary>
    internal long Capacity => header.PageCount * header.UsableSize;

    /// <summary>Reads a page's usable bytes.</summary>
    /// <exception cref="Sql.SqlException">There is no such page, or it was read before.</exception>
    internal byte[] Take(long number)
    {
        if (number < 1 || number > header.PageCount || !taken.Add(number))
        {
            throw SqliteErrors.Malformed();
        }

        byte[] page = new byte[header.UsableSize];
        file.Position = (number - 1) * header.PageSize;
        return file.ReadAtLeast(page, page.Length, throwOnEndOfStream: false) == page.Length ? page : throw SqliteErrors.Malformed();
    }
}

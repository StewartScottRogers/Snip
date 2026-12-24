namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>Scans an index b-tree (<c>fileformat2.html</c> 1.6) from its root page, in the index's order.</summary>
internal static class SqliteIndexTree
{
    /// <summary>
    /// The tree's records, still encoded. An interior page holds records too, each between two of its children. The walk keeps
    /// its own stack, so a tree of any depth cannot exhaust the thread's.
    /// </summary>
    /// <exception cref="Sql.SqlException">The tree is malformed. The order of its records is not checked.</exception>
    internal static IEnumerable<byte[]> ReadRecords(SqlitePages pages, long rootPage)
    {
        Stack<(long Page, byte[]? Record)> pending = new([(rootPage, null)]);
        while (pending.TryPop(out (long Page, byte[]? Record) next))
        {
            if (next.Record is not null)
            {
                yield return next.Record;
                continue;
            }

            foreach ((long, byte[]?) part in Enumerable.Reverse(PartsOf(pages, new SqliteTreePage(pages.Take(next.Page), 0, isIndex: true))))
            {
                pending.Push(part);
            }
        }
    }

    // What a page stands for, in order: its records and, on an interior page, the children around them.
    private static List<(long Page, byte[]? Record)> PartsOf(SqlitePages pages, SqliteTreePage page)
    {
        List<(long Page, byte[]? Record)> parts = [];
        foreach ((long? child, byte[] record) in page.ReadIndexRecords(pages))
        {
            if (child is long number)
            {
                parts.Add((number, null));
            }

            parts.Add((0, record));
        }

        if (!page.IsLeaf)
        {
            parts.Add((page.RightmostChild, null));
        }

        return parts;
    }
}

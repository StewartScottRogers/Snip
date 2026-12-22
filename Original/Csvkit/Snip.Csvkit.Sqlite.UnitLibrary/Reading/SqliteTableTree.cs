namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>Scans a table b-tree (<c>fileformat2.html</c> 1.6) from its root page, in rowid order.</summary>
internal static class SqliteTableTree
{
    /// <summary>The table's rows. The walk keeps its own stack, so a tree of any depth cannot exhaust the thread's.</summary>
    /// <exception cref="Sql.SqlException">The tree is malformed, or its rowids do not increase.</exception>
    internal static IEnumerable<SqliteTreeRow> ReadRows(SqlitePages pages, long rootPage)
    {
        Stack<long> pending = new([rootPage]);
        long? previous = null;
        while (pending.TryPop(out long number))
        {
            SqliteTreePage page = new(pages.Take(number), number == 1 ? SqliteDatabaseHeader.Length : 0);
            if (!page.IsLeaf)
            {
                PushChildren(pending, page);
                continue;
            }

            foreach (SqliteTreeRow row in page.ReadRows(pages))
            {
                RequireIncrease(previous, row.RowId);
                previous = row.RowId;
                yield return row;
            }
        }
    }

    private static void RequireIncrease(long? previous, long rowId)
    {
        if (rowId <= previous)
        {
            throw SqliteErrors.Malformed();
        }
    }

    private static void PushChildren(Stack<long> pending, SqliteTreePage page)
    {
        foreach (long child in Enumerable.Reverse(page.ReadChildren()))
        {
            pending.Push(child);
        }
    }
}

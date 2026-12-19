using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// SELECT DISTINCT (<c>lang_select.html</c> section 2.5): of rows equal in every column, the first is kept. Values are
/// equal under each column's collation, with NULLs equal to each other and <c>1</c> equal to <c>1.0</c> but not to
/// <c>'1'</c> (observed, sqlite3 3.50.4).
/// </summary>
/// <param name="comparers">One comparer per result column, under that column's collation.</param>
internal sealed class SqlDistinctRows(IReadOnlyList<SqlValueComparer> comparers) : IComparer<SqlOutputRow>
{
    /// <summary>The first of each set of equal rows, in their order.</summary>
    internal List<SqlOutputRow> KeepFirst(List<SqlOutputRow> rows)
    {
        bool[] kept = new bool[rows.Count];
        int previous = -1;
        foreach (int index in Enumerable.Range(0, rows.Count).OrderBy(index => rows[index], this))
        {
            kept[index] = previous < 0 || Compare(rows[previous], rows[index]) != 0;
            previous = index;
        }

        return [.. rows.Where((_, index) => kept[index])];
    }

    /// <inheritdoc/>
    public int Compare(SqlOutputRow? x, SqlOutputRow? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        for (int index = 0; index < comparers.Count; index++)
        {
            int order = comparers[index].Compare(x.Values[index], y.Values[index]);
            if (order != 0)
            {
                return order;
            }
        }

        return 0;
    }
}

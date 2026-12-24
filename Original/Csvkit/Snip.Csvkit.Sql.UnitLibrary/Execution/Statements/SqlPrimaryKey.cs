using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The PRIMARY KEY of a WITHOUT ROWID table (<c>withoutrowid.html</c>): the table is itself the index b-tree of this key, so its
/// rows are scanned in the key's order and each is known by its key alone.
/// </summary>
/// <param name="index">The key's index, whose terms repeat no column under one collation. <c>sqlite_schema</c> does not list it (<c>fileformat2.html</c> 2.6).</param>
internal sealed class SqlPrimaryKey(SqlIndex index)
{
    /// <summary>The key's index.</summary>
    internal SqlIndex Index { get; } = index;

    /// <summary>The key's terms, each a column.</summary>
    internal IReadOnlyList<SqlIndexPart> Parts { get; } = index.Keys.Parts;

    /// <summary>The terms without those that repeat an earlier one's column and collation, which SQLite ignores (<c>fileformat2.html</c> 2.4.1).</summary>
    internal static SqlIndexPart[] WithoutRepeats(IEnumerable<SqlIndexPart> parts) => [.. parts.DistinctBy(part => (part.ColumnIndex, part.Collation))];

    /// <summary>The order of two rows, 0 when they have one key.</summary>
    internal int Compare(SqlValue[] left, SqlValue[] right)
    {
        foreach (SqlIndexPart part in Parts)
        {
            int column = part.ColumnIndex!.Value;
            int order = new SqlValueComparer(part.Collation).Compare(left[column], right[column]);
            if (order != 0)
            {
                return part.Direction == SqlSortDirection.Descending ? -order : order;
            }
        }

        return 0;
    }

    /// <summary>The number of the row that has the same key as this one, or null.</summary>
    internal long? FindRowLike(SqlValue[] row) => Index.Unique!.FindConflict(Index.Unique.KeyOf(0, row), null);

    /// <summary>
    /// What an entry of an index with these terms ends with to name its row: the key's terms but those it already has under the
    /// same collation (<c>fileformat2.html</c> 2.5.1).
    /// </summary>
    internal IEnumerable<SqlIndexPart> SuffixOf(IReadOnlyList<SqlIndexPart> terms) =>
        Parts.Where(part => !terms.Any(term => (term.ColumnIndex, term.Collation) == (part.ColumnIndex, part.Collation)));

    /// <summary>
    /// The column each value of a row's record is of (<c>fileformat2.html</c> 2.4): the key's terms, then the other columns in
    /// declared order. A column the key has under two collations is there twice (observed).
    /// </summary>
    /// <param name="others">The columns a record holds, in declared order.</param>
    internal int[] RecordColumnsFrom(IEnumerable<int> others)
    {
        int[] key = [.. Parts.Select(part => part.ColumnIndex!.Value)];
        return [.. key, .. others.Except(key)];
    }
}

using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>The keys an index gives its table's rows: its terms' values, for the rows a partial index's WHERE is true for.</summary>
/// <param name="context">Evaluates expression terms and the WHERE.</param>
/// <param name="table">The indexed table.</param>
/// <param name="parts">The terms.</param>
/// <param name="where">The partial index's WHERE (<c>partialindex.html</c>), or null.</param>
internal sealed class SqlIndexKeys(SqlStatementContext context, SqlTable table, IReadOnlyList<SqlIndexPart> parts, SqlExpression? where)
{
    /// <summary>The terms.</summary>
    internal IReadOnlyList<SqlIndexPart> Parts { get; } = parts;

    /// <summary>The partial index's WHERE, or null.</summary>
    internal SqlExpression? Where { get; } = where;

    /// <summary>A row's key, or null when the index leaves the row out.</summary>
    internal SqlValue[]? KeyOf(long rowId, SqlValue[] row)
    {
        SqlTableRowScope scope = new(context, table, null, rowId, row);
        return Where is not null && context.Evaluator.IsTrue(Where, scope) != true
            ? null
            : [.. Parts.Select(part => part.ColumnIndex is int column ? table.ValueIn(row, column) : context.Evaluator.Evaluate(part.Expression, scope))];
    }

    /// <summary>
    /// Every row's entry, ordered by each term under its collation, a DESC term backwards, then by rowid (observed by
    /// scanning <c>INDEXED BY</c>, constraints' indexes included).
    /// </summary>
    internal SqlIndexEntry[] EntriesInOrder()
    {
        List<SqlIndexEntry> entries = [];
        foreach (long rowId in table.RowIds)
        {
            if (KeyOf(rowId, table.FindRow(rowId)!) is SqlValue[] key)
            {
                entries.Add(new SqlIndexEntry(key, rowId));
            }
        }

        // The rows come in rowid order and OrderBy is stable, so equal keys stay in it.
        return [.. entries.OrderBy(entry => entry.Key, Comparer<IReadOnlyList<SqlValue>>.Create(Compare))];
    }

    private int Compare(IReadOnlyList<SqlValue> left, IReadOnlyList<SqlValue> right)
    {
        for (int term = 0; term < Parts.Count; term++)
        {
            int order = new SqlValueComparer(Parts[term].Collation).Compare(left[term], right[term]);
            if (order != 0)
            {
                return Parts[term].Direction == SqlSortDirection.Descending ? -order : order;
            }
        }

        return 0;
    }
}

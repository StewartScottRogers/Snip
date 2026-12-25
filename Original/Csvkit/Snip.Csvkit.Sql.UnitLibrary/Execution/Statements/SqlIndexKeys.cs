using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>The keys an index gives its table's rows: its terms' values, for the rows a partial index's WHERE is true for.</summary>
/// <param name="context">Evaluates expression terms and the WHERE.</param>
/// <param name="table">The indexed table.</param>
/// <param name="parts">The terms.</param>
/// <param name="where">The partial index's WHERE (<c>partialindex.html</c>), or null.</param>
/// <param name="isOfConstraint">Whether the index is one SQLite makes for a UNIQUE or PRIMARY KEY constraint.</param>
internal sealed class SqlIndexKeys(SqlStatementContext context, SqlTable table, IReadOnlyList<SqlIndexPart> parts, SqlExpression? where, bool isOfConstraint)
{
    private HashSet<int>? columnsRead;

    /// <summary>The terms.</summary>
    internal IReadOnlyList<SqlIndexPart> Parts { get; } = parts;

    /// <summary>The partial index's WHERE, or null.</summary>
    internal SqlExpression? Where { get; } = where;

    /// <summary>
    /// What a row's key depends on, as <see cref="SqlColumnsRead"/> gives it for the terms and the WHERE.
    /// </summary>
    internal IReadOnlySet<int> ColumnsRead => columnsRead ??= SqlColumnsRead.By(table, [Where, .. Parts.Select(part => part.Expression)]);

    /// <summary>The terms as <see cref="SqlUniqueIndex.Terms"/> gives them, or null when rows cannot be found by the key.</summary>
    internal IReadOnlyList<SqlRowKeyTerm>? RowKeyTerms => Where is null && Parts.All(part => part.ColumnIndex is int column && !table.Columns[column].IsVirtual)
        ? [.. Parts.Select(part => new SqlRowKeyTerm(part.ColumnIndex!.Value, part.Collation))]
        : null;

    /// <summary>A row's key, or null when the index leaves the row out.</summary>
    internal SqlValue[]? KeyOf(long rowId, SqlValue[] row)
    {
        SqlTableRowScope scope = new(context, table, null, rowId, row);
        return Where is not null && context.Evaluator.IsTrue(Where, scope) != true
            ? null
            : [.. Parts.Select(part => part.ColumnIndex is int column ? table.ValueIn(row, column) : context.Evaluator.Evaluate(part.Expression, scope))];
    }

    /// <summary>What orders the entries, one per value: the terms, then the rowid or the rest of a WITHOUT ROWID table's key.</summary>
    internal IReadOnlyList<SqlIndexTerm> EntryTerms =>
        [.. Parts.Select(TermOf), .. table.PrimaryKey is null ? [new SqlIndexTerm(SqlCollations.Binary, false)] : table.PrimaryKey.SuffixOf(Parts).Select(SuffixTermOf)];

    /// <summary>
    /// Every row's entry, ordered by each term under its collation, a DESC term backwards, then by rowid or the rest of the
    /// PRIMARY KEY (observed by scanning <c>INDEXED BY</c>, constraints' indexes included).
    /// </summary>
    internal SqlIndexEntry[] EntriesInOrder()
    {
        IReadOnlyList<SqlIndexTerm> terms = EntryTerms;
        Func<long, SqlValue[], IEnumerable<SqlValue>> suffixOf = EntrySuffix();
        List<SqlIndexEntry> entries = [];
        foreach (long rowId in table.RowIds)
        {
            SqlValue[] row = table.FindRow(rowId)!;
            if (KeyOf(rowId, row) is SqlValue[] key)
            {
                entries.Add(new SqlIndexEntry([.. key, .. suffixOf(rowId, row)]));
            }
        }

        return [.. entries.OrderBy(entry => entry.Values, Comparer<IReadOnlyList<SqlValue>>.Create((left, right) => SqlIndexTerm.Compare(terms, left, right)))];
    }

    // What ends a row's entry: its rowid, or the rest of a WITHOUT ROWID table's key.
    private Func<long, SqlValue[], IEnumerable<SqlValue>> EntrySuffix()
    {
        if (table.PrimaryKey is null)
        {
            return (rowId, _) => [SqlValue.FromInteger(rowId)];
        }

        int[] columns = [.. table.PrimaryKey.SuffixOf(Parts).Select(part => part.ColumnIndex!.Value)];
        return (_, row) => columns.Select(column => row[column]);
    }

    private static SqlIndexTerm TermOf(SqlIndexPart part) => new(part.Collation, part.Direction == SqlSortDirection.Descending);

    // Observed by scanning such indexes, and by integrity_check: an index of CREATE INDEX has a DESC term of the PRIMARY KEY
    // backwards, as the key does, but a constraint's has it forwards.
    private SqlIndexTerm SuffixTermOf(SqlIndexPart part) => TermOf(part) with { IsDescending = !isOfConstraint && part.Direction == SqlSortDirection.Descending };
}

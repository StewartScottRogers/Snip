using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>One thing that must be unique in a table: its rowid, or the keys of a UNIQUE or PRIMARY KEY constraint or index.</summary>
/// <param name="Index">The keys, or null for the rowid.</param>
internal readonly record struct SqlUniqueConstraint(SqlUniqueIndex? Index)
{
    /// <summary>The rowid's.</summary>
    internal static SqlUniqueConstraint RowId { get; } = new(null);

    /// <summary>
    /// Everything unique in a table in the order SQLite checks it: the rowid first, if it has one, then
    /// <see cref="SqlTable.UniqueIndexesInCheckOrder"/>, a WITHOUT ROWID table's PRIMARY KEY among them as any other (observed).
    /// </summary>
    internal static IReadOnlyList<SqlUniqueConstraint> InCheckOrder(SqlTable table)
    {
        IEnumerable<SqlUniqueConstraint> indexes = table.UniqueIndexesInCheckOrder.Select(index => new SqlUniqueConstraint(index));
        return table.PrimaryKey is null ? [RowId, .. indexes] : [.. indexes];
    }

    /// <summary>The constraint's own ON CONFLICT, or null.</summary>
    internal SqlConflictResolution? OnConflictIn(SqlTable table) => Index is null ? table.Key.OnConflict : Index.OnConflict;

    /// <summary>What <c>UNIQUE constraint failed: label</c> names it by.</summary>
    internal string LabelIn(SqlTable table) => Index is null
        ? $"{table.Name}.{(table.Key.AliasColumn is int alias ? table.Columns[alias].Name : "rowid")}"
        : Index.Label;

    /// <summary>The rowid of another row that a row conflicts with, or null.</summary>
    /// <param name="table">The table.</param>
    /// <param name="change">An UPDATE's change of the row, which conflicts with nothing it is not held to; null for an INSERT.</param>
    /// <param name="rowId">The row's rowid.</param>
    /// <param name="row">The row's values as stored.</param>
    internal long? FindConflict(SqlTable table, SqlRowChange? change, long rowId, SqlValue[] row)
    {
        if (change is not null && !Holds(table, change))
        {
            return null;
        }

        return Index is null ? FindRowIdConflict(table, change, rowId) : Index.FindConflict(Index.KeyOf(rowId, row), change?.RowId);
    }

    private static long? FindRowIdConflict(SqlTable table, SqlRowChange? change, long rowId) =>
        change?.RowId == rowId || table.FindRow(rowId) is null ? null : rowId;

    /// <summary>
    /// Whether an UPDATE is held to the constraint: when it sets a column the key depends on, or what names the row (its rowid, or
    /// a column of a WITHOUT ROWID table's PRIMARY KEY), whether or not the value differs (observed). A key it sets nothing of
    /// may be another row's too in a database file, and is let be. A column Snip itself gives another value than the row had
    /// (REPLACE's DEFAULT for a NULL, a STORED value the file had wrong) counts as set, so no second row of a key is made.
    /// </summary>
    /// <param name="table">The table, which still has the row as it was.</param>
    /// <param name="change">The change, its row as it is to be stored.</param>
    private bool Holds(SqlTable table, SqlRowChange change)
    {
        if (Index is null || change.NewRowId is not null || IsSetIn(change, table.PrimaryKey?.Index.Keys.ColumnsRead))
        {
            return true;
        }

        SqlValue[] before = table.FindRow(change.RowId)!;
        return IsSetIn(change, Index.ColumnsRead) || Index.ColumnsRead.Any(column => IsAnother(before[column], change.Row[column]));
    }

    private static bool IsSetIn(SqlRowChange change, IReadOnlySet<int>? columns) => columns is not null && change.ColumnsSet.Overlaps(columns);

    // The place of a VIRTUAL column is null until it is read; the columns it is computed from are compared themselves.
    private static bool IsAnother(SqlValue? before, SqlValue after) => before is not null && !SqlValue.AreIdentical(before, after);
}

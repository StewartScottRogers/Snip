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
    /// <param name="oldRowId">The row's own rowid before an UPDATE, or null for an INSERT.</param>
    /// <param name="rowId">The row's rowid.</param>
    /// <param name="row">The row's values as stored.</param>
    internal long? FindConflict(SqlTable table, long? oldRowId, long rowId, SqlValue[] row)
    {
        if (Index is not null)
        {
            return Index.FindConflict(Index.KeyOf(rowId, row), oldRowId);
        }

        return rowId == oldRowId || table.FindRow(rowId) is null ? null : rowId;
    }
}

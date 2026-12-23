using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Session;

/// <summary>What one statement returned, as SQLAlchemy's <c>CursorResult</c> shows it to csvsql and sql2csv.</summary>
/// <param name="ColumnNames">The result columns' names, in order; empty for a statement that returns no rows.</param>
/// <param name="Rows">Every row, each with one value per column.</param>
/// <param name="RowsAffected">The rows an INSERT, UPDATE or DELETE wrote or removed; 0 for any other statement.</param>
public sealed record SqlResult(IReadOnlyList<string> ColumnNames, IReadOnlyList<IReadOnlyList<SqlValue>> Rows, int RowsAffected)
{
    /// <summary>
    /// Whether the statement is one that returns rows, even when it returned none (<c>rows.returns_rows</c>): true for a
    /// SELECT and for an INSERT, UPDATE or DELETE with RETURNING, which always have a column, and false for every other statement.
    /// </summary>
    public bool ReturnsRows => ColumnNames.Count > 0;
}

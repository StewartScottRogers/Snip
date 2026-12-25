using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What an UPDATE or an upsert's DO UPDATE makes of one row, not yet written.</summary>
/// <param name="RowId">The row's rowid before the change.</param>
/// <param name="NewRowId">The value assigned to the rowid or its INTEGER PRIMARY KEY, or null when none is.</param>
/// <param name="Row">The new values, before their columns' affinity is applied.</param>
/// <param name="ColumnsSet">The columns SET names (<see cref="SqlColumnTargets"/>), whether or not their values differ.</param>
internal sealed record SqlRowChange(long RowId, SqlValue? NewRowId, SqlValue[] Row, IReadOnlySet<int> ColumnsSet)
{
    /// <summary>The same change made to the row as it is by now: the columns SET does not name keep what they have there.</summary>
    /// <param name="rowId">The row's rowid by now.</param>
    /// <param name="row">Its values by now.</param>
    internal SqlRowChange Over(long rowId, SqlValue[] row) =>
        this with { RowId = rowId, Row = [.. row.Select((value, column) => ColumnsSet.Contains(column) ? Row[column] : value)] };
}


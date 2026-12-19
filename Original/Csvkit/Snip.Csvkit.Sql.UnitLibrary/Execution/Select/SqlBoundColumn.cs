using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// A column a reference resolved to: one column of a source, read from one or more places in the row. A column a USING or
/// NATURAL join merged is read from the left's place, else the right's, so a RIGHT or FULL join's unmatched row shows the
/// right's value (observed, sqlite3 3.50.4).
/// </summary>
/// <param name="Source">The source whose column it is: the left one of a merged column.</param>
/// <param name="Index">The column's index in the source.</param>
/// <param name="Slots">The places in the row its value is read from, the first that is not NULL winning.</param>
internal sealed record SqlBoundColumn(SqlSource Source, int Index, IReadOnlyList<int> Slots)
{
    /// <summary>The column's definition: name, affinity and collation.</summary>
    internal SqlTableColumn Column => Source.Columns[Index];

    /// <summary>True for a column a USING or NATURAL join merged.</summary>
    internal bool IsMerged => Slots.Count > 1;

    /// <summary>The column's value in a row.</summary>
    internal SqlValue ValueIn(IReadOnlyList<SqlValue> row) =>
        Slots.Select(slot => row[slot]).FirstOrDefault(value => !value.IsNull) ?? SqlValue.Null;
}

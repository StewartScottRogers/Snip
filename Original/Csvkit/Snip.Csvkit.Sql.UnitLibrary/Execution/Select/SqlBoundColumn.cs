using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// A column a reference resolved to: one column of a source, read from one or more places in the row. A column a USING or
/// NATURAL join merged is read from the left's place, else the right's, so a RIGHT or FULL join's unmatched row shows the
/// right's value (observed, sqlite3 3.50.4).
/// </summary>
/// <param name="Source">The source whose column it is: the left one of a merged column.</param>
/// <param name="Column">The column's definition: name, affinity and collation.</param>
/// <param name="Slots">The places in the row its value is read from, the first that is not NULL winning.</param>
internal sealed record SqlBoundColumn(SqlSource Source, SqlTableColumn Column, IReadOnlyList<int> Slots)
{
    /// <summary>The source each of <see cref="Slots"/> belongs to.</summary>
    internal IReadOnlyList<SqlSource> SlotSources { get; init; } = [Source];

    /// <summary>True for a column a USING or NATURAL join merged.</summary>
    internal bool IsMerged => Slots.Count > 1;

    /// <summary>The column's value in a row.</summary>
    /// <exception cref="SqlException">It is a VIRTUAL generated column, and its expression fails for the row.</exception>
    internal SqlValue ValueIn(SqlValue[] row) =>
        Slots.Zip(SlotSources, (slot, source) => source.ValueIn(row, slot)).FirstOrDefault(value => !value.IsNull) ?? SqlValue.Null;
}

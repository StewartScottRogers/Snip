using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>A table's columns and its rows, as a FROM clause reads them.</summary>
/// <param name="Columns">The columns, in declared order.</param>
/// <param name="Rows">The rows in the order a scan visits them (rowid order, or a WITHOUT ROWID table's PRIMARY KEY's), each with one value per column.</param>
public sealed record SqlTableContents(IReadOnlyList<SqlTableColumn> Columns, IReadOnlyList<IReadOnlyList<SqlValue>> Rows)
{
    /// <summary>The position of the INTEGER PRIMARY KEY column, which is the rowid itself, or null when there is none.</summary>
    internal int? RowIdColumn { get; init; }

    /// <summary>
    /// The rows' rowids, in the rows' order, read only when a SELECT names them; null for what has none (a subquery, a
    /// view, a common table expression, a WITHOUT ROWID table).
    /// </summary>
    internal IEnumerable<long>? RowIds { get; init; }

    /// <summary>What finds the rows by key, or null for what has no key (a subquery, a view, a common table expression, a schema table).</summary>
    internal ISqlKeyedRows? KeyedRows { get; init; }

    /// <summary>What gives a VIRTUAL generated column's value in a row that has null in its place; null when no row does.</summary>
    internal SqlVirtualColumnReader? VirtualColumns { get; init; }
}

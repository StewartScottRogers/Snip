using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>A table's columns and its rows, as a FROM clause reads them.</summary>
/// <param name="Columns">The columns, in declared order.</param>
/// <param name="Rows">The rows in the order a scan visits them (rowid order), each with one value per column.</param>
public sealed record SqlTableContents(IReadOnlyList<SqlTableColumn> Columns, IReadOnlyList<IReadOnlyList<SqlValue>> Rows);

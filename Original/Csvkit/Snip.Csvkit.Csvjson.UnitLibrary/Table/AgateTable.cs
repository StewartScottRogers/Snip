using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvjson.Table;

/// <summary>
/// The parts of an agate 1.14.2 <c>Table</c> csvjson reads (<c>agate/table/__init__.py</c>): the deduplicated column
/// names, each column's inferred type, and the rows, each cast cell by cell and padded with <c>None</c> to the
/// table's width.
/// </summary>
/// <param name="ColumnNames">The column names (<c>table.column_names</c>).</param>
/// <param name="ColumnTypes">The column types (<c>table.column_types</c>).</param>
/// <param name="Rows">The rows (<c>table.rows</c>), each as wide as <paramref name="ColumnNames"/>.</param>
internal sealed record AgateTable(IReadOnlyList<string> ColumnNames, IReadOnlyList<AgateDataType> ColumnTypes, IReadOnlyList<object?[]> Rows);

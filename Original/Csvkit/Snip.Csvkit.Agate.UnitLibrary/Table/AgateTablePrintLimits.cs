namespace Snip.Csvkit.Agate.Table;

/// <summary><c>print_table</c>'s limits (agate/table/print_table.py line 10); <see langword="null"/> is <c>None</c>, no limit.</summary>
/// <param name="MaxRows"><c>max_rows</c>: rows shown before a row of ellipses.</param>
/// <param name="MaxColumns"><c>max_columns</c>: columns shown before a column of ellipses.</param>
/// <param name="MaxColumnWidth"><c>max_column_width</c>: longer values are cut and end in <c>...</c>.</param>
/// <param name="MaxPrecision"><c>max_precision</c>: a number's most decimal places before it is cut; <see langword="null"/> is infinity.</param>
public sealed record AgateTablePrintLimits(long? MaxRows, long? MaxColumns, long? MaxColumnWidth, long? MaxPrecision);

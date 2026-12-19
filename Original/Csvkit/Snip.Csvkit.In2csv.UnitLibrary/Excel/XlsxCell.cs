namespace Snip.Csvkit.In2csv.Excel;

/// <summary>One cell as openpyxl 3.1.5's <c>WorkSheetParser.parse_cell</c> returns it in read-only mode.</summary>
/// <param name="Row">The row number, from 1.</param>
/// <param name="Column">The column number, from 1.</param>
/// <param name="Value">The value: None, a string, an int, a float, a bool, a date, a datetime, a time or a timedelta.</param>
/// <param name="StyleId">The cell's style (<c>s</c>), whose number format <c>has_date_elements</c> reads.</param>
internal sealed record XlsxCell(int Row, int Column, object? Value, int StyleId);

using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>
/// agate-excel 0.4.3's <c>Table.from_xlsx</c> (<c>agateexcel/table_xlsx.py</c>) over an openpyxl read-only workbook:
/// the sheet chosen by name, index or as the active one; its dimensions recalculated under
/// <c>--reset-dimensions</c> or when they claim a single cell; the header row's values as names; and each datetime
/// read as a time, a date or itself.
/// </summary>
internal static class XlsxTableReader
{
    private static readonly AgateWarningSite TableLocation = new("agateexcel/table_xlsx.py", 122, "tables[sheet.title] = agate.Table(rows, column_names, **kwargs)");
    private static readonly DateTime MacEpochDate = new(1904, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

    /// <summary><c>from_xlsx(f, sheet=sheet, ...)</c> for one sheet.</summary>
    /// <param name="book">The workbook.</param>
    /// <param name="sheet">A name (<see cref="string"/>), an index (<see cref="int"/>), or <see langword="null"/> for the active sheet.</param>
    /// <param name="options">The other arguments.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException">What openpyxl or agate raises.</exception>
    public static AgateTable Read(XlsxWorkbook book, object? sheet, XlsxReadOptions options) =>
        ReadSheet(Select(book, sheet), options).Table;

    /// <summary>
    /// <c>from_xlsx(f, sheet=[...], ...)</c>: each sheet's table by its title, a title read twice keeping its first
    /// place and its last table (an <c>OrderedDict</c>).
    /// </summary>
    /// <param name="book">The workbook.</param>
    /// <param name="sheets">Names and indexes.</param>
    /// <param name="options">The other arguments.</param>
    /// <returns>The titles and tables, in order.</returns>
    /// <exception cref="PythonException">What openpyxl or agate raises.</exception>
    public static List<(string Title, AgateTable Table)> ReadMany(XlsxWorkbook book, IEnumerable<object> sheets, XlsxReadOptions options)
    {
        List<(string Title, AgateTable Table)> tables = [];
        foreach (object sheet in sheets)
        {
            (string title, AgateTable table) = ReadSheet(Select(book, sheet), options);
            int existing = tables.FindIndex(entry => entry.Title == title);
            if (existing < 0)
            {
                tables.Add((title, table));
            }
            else
            {
                tables[existing] = (title, table);
            }
        }

        return tables;
    }

    private static XlsxSheet? Select(XlsxWorkbook book, object? sheet) => sheet switch
    {
        string title => book.ByName(title),
        int index => book.ByIndex(index),
        _ => book.Active,
    };

    /// <summary>table_xlsx.py lines 74-122 for one sheet.</summary>
    private static (string Title, AgateTable Table) ReadSheet(XlsxSheet? sheet, XlsxReadOptions options)
    {
        XlsxWorksheet worksheet = Worksheet(sheet, options.ResetDimensions);
        if (options.ResetDimensions || (worksheet.MaxColumn == 1 && worksheet.MaxRow == 1))
        {
            worksheet.ResetDimensions();
            worksheet.CalculateDimension();
        }

        int firstRow = 1 + options.SkipLines;
        List<object?>? columnNames = options.Header ? ColumnNames(worksheet, firstRow) : null;
        int offset = options.Header ? 1 : 0;
        List<IReadOnlyList<object?>> rows = [.. worksheet.IterRows(firstRow + offset, null).Select(row => (IReadOnlyList<object?>)[.. row.Select(cell => Normalise(cell, worksheet.Styles))])];
        return (worksheet.Title, AgateTable.Create(rows, columnNames, new AgateTypeTester(types: options.PossibleTypes), options.Warnings, TableLocation, In2csvValueStr.Cast));
    }

    /// <summary>A chartsheet or a missing active sheet has none of a worksheet's attributes.</summary>
    private static XlsxWorksheet Worksheet(XlsxSheet? sheet, bool resetDimensions) =>
        sheet?.Worksheet ?? throw new PythonException(
            "AttributeError",
            $"'{(sheet is null ? "NoneType" : "Chartsheet")}' object has no attribute '{(resetDimensions ? "reset_dimensions" : "max_column")}'");

    /// <summary>Lines 95-98: the header row's values, None or <c>str(value)</c>.</summary>
    private static List<object?> ColumnNames(XlsxWorksheet worksheet, int row) =>
        [.. worksheet.IterRows(row, row).SelectMany(cells => cells).Select(cell => cell?.Value is null ? null : (object)In2csvValueStr.Str(cell.Value))];

    /// <summary>
    /// Lines 106-117: a datetime on 1904-01-01 whose format has no <c>d</c> or <c>y</c> is a time, one at midnight a
    /// date. <c>normalize_datetime</c> changes nothing here: openpyxl's datetimes hold whole milliseconds, never
    /// under 1000 or over 999000 microseconds.
    /// </summary>
    private static object? Normalise(XlsxCell? cell, XlsxStyles styles)
    {
        object? value = cell?.Value;
        return value is PythonDateTime dateTime ? NormaliseDateTime(dateTime, styles.NumberFormat(cell!.StyleId)) : value;
    }

    private static object NormaliseDateTime(PythonDateTime dateTime, string numberFormat)
    {
        DateTime value = dateTime.Value;
        if (value.Date == MacEpochDate && !HasDateElements(numberFormat))
        {
            return new PythonTime(value.Hour, value.Minute, value.Second, (int)(value.Ticks % TimeSpan.TicksPerSecond / 10));
        }

        return value.TimeOfDay == TimeSpan.Zero ? new PythonDate(DateOnly.FromDateTime(value)) : dateTime;
    }

    /// <summary><c>has_date_elements</c>: the format holds a lower-case <c>d</c> or <c>y</c>.</summary>
    private static bool HasDateElements(string format) => format.Contains('d', StringComparison.Ordinal) || format.Contains('y', StringComparison.Ordinal);
}

using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// agate 1.14.2's <c>Table.print_table</c> (<c>agate/table/print_table.py</c> lines 10-156) with agate's default
/// characters (<c>agate/config.py</c> lines 38-61): a GitHub Flavored Markdown table, text left-justified and every
/// other type right-justified, numbers written by <see cref="AgateNumberFormat"/>.
/// </summary>
public static class AgateTablePrinter
{
    /// <summary><c>ellipsis_chars</c> and <c>text_truncation_chars</c>.</summary>
    private const string Ellipsis = "...";

    /// <summary><c>number_truncation_chars</c>' default, which csvlook's <c>--no-number-ellipsis</c> sets to empty.</summary>
    public const string NumberTruncation = "\u2026";

    /// <summary>Writes <paramref name="table"/> as <c>print_table</c> does.</summary>
    /// <param name="table">The table.</param>
    /// <param name="output">Where the lines go.</param>
    /// <param name="limits">The row, column, width and precision limits.</param>
    /// <param name="numberTruncation">The characters after a number cut to the precision limit.</param>
    public static void Print(AgateTable table, TextWriter output, AgateTablePrintLimits limits, string numberTruncation)
    {
        long maxRows = limits.MaxRows ?? table.Rows.Count;
        long maxColumns = limits.MaxColumns ?? table.ColumnNames.Count;
        bool rowsTruncated = maxRows < table.Rows.Count;
        List<string> columnNames = ShownColumnNames(table, maxColumns, limits.MaxColumnWidth);
        int[] widths = [.. columnNames.Select(PythonCodePointText.Length)];
        List<NumberFormatter?> numberFormatters = NumberFormatters(table, maxRows, maxColumns, limits.MaxPrecision, numberTruncation);
        List<List<string>> formattedData = FormatRows(table, maxRows, maxColumns, limits.MaxColumnWidth, numberFormatters, widths);
        WriteTable(output, table, columnNames, widths, formattedData, rowsTruncated);
    }

    /// <summary>Lines 141-156: the header, the divider, the rows, and a row of ellipses when rows were left out.</summary>
    private static void WriteTable(TextWriter output, AgateTable table, List<string> columnNames, int[] widths, List<List<string>> formattedData, bool rowsTruncated)
    {
        WriteRow(output, table, columnNames, widths);
        output.Write("| " + string.Join(" | ", widths.Select(width => new string('-', width))) + " |\n");
        foreach (List<string> formattedRow in formattedData)
        {
            WriteRow(output, table, formattedRow, widths);
        }

        if (rowsTruncated)
        {
            WriteRow(output, table, [.. columnNames.Select(_ => Ellipsis)], widths);
        }
    }

    /// <summary>Lines 56-64: the names before <c>max_columns</c>, each cut to the width, then <c>...</c> when columns are left out.</summary>
    private static List<string> ShownColumnNames(AgateTable table, long maxColumns, long? maxColumnWidth)
    {
        List<string> columnNames = [.. table.ColumnNames.Take(PythonSlice.Stop(maxColumns, table.ColumnNames.Count)).Select(name => Truncate(name, maxColumnWidth))];
        if (maxColumns < table.ColumnNames.Count)
        {
            columnNames.Add(Ellipsis);
        }

        return columnNames;
    }

    /// <summary>Lines 70-83: a formatter for each <c>Number</c> column before <c>max_columns</c>.</summary>
    private static List<NumberFormatter?> NumberFormatters(AgateTable table, long maxRows, long maxColumns, long? maxPrecision, string numberTruncation)
    {
        List<NumberFormatter?> formatters = [];
        for (int i = 0; i < table.ColumnTypes.Count && i < maxColumns; i++)
        {
            formatters.Add(table.ColumnTypes[i] is AgateNumber ? NumberFormatterOf(table, i, maxRows, maxPrecision, numberTruncation) : null);
        }

        return formatters;
    }

    private static NumberFormatter NumberFormatterOf(AgateTable table, int column, long maxRows, long? maxPrecision, string numberTruncation)
    {
        IEnumerable<object?> values = table.Rows.Take(PythonSlice.Stop(maxRows, table.Rows.Count)).Select(row => row[column]);
        long maxPlaces = AgateNumberFormat.MaxPrecision(values);
        return maxPlaces > maxPrecision
            ? new NumberFormatter(maxPrecision.Value, numberTruncation)
            : new NumberFormatter(maxPlaces, string.Empty);
    }

    /// <summary>Lines 85-117: each shown row's values as text, widening <paramref name="widths"/> to fit them.</summary>
    private static List<List<string>> FormatRows(AgateTable table, long maxRows, long maxColumns, long? maxColumnWidth, List<NumberFormatter?> numberFormatters, int[] widths)
    {
        List<List<string>> formattedData = [];
        foreach (IReadOnlyList<object?> row in table.Rows.Take((int)Math.Min(Math.Max(maxRows, 0), table.Rows.Count)))
        {
            List<string> formattedRow = [];
            for (int j = 0; j < row.Count; j++)
            {
                string text = Truncate(FormatValue(row[j], j, maxColumns, numberFormatters), maxColumnWidth);
                widths[j] = Math.Max(widths[j], PythonCodePointText.Length(text));
                formattedRow.Add(text);
                if (j >= maxColumns)
                {
                    break;
                }
            }

            formattedData.Add(formattedRow);
        }

        return formattedData;
    }

    private static string FormatValue(object? value, int column, long maxColumns, List<NumberFormatter?> numberFormatters)
    {
        if (column >= maxColumns)
        {
            return Ellipsis;
        }

        return value switch
        {
            null => string.Empty,
            PythonDecimal { Kind: not PythonDecimalKind.Infinity } number =>
                AgateNumberFormat.FormatDecimal(number, numberFormatters[column]!.DecimalPlaces, numberFormatters[column]!.Suffix),
            bool flag => flag ? "True" : "False",
            _ => value.ToString()!.Replace("\n", "\u21B5", StringComparison.Ordinal),
        };
    }

    /// <summary>Lines 58-61 and 106-107: text longer than the width is cut to leave room for <c>...</c>.</summary>
    private static string Truncate(string text, long? maxColumnWidth) =>
        maxColumnWidth is long width && PythonCodePointText.Length(text) > width
            ? PythonCodePointText.Prefix(text, width - Ellipsis.Length) + Ellipsis
            : text;

    /// <summary>Lines 122-139: <c>| </c>, each value justified to its width, joined by <c> | </c>, then <c> |</c>.</summary>
    private static void WriteRow(TextWriter output, AgateTable table, IReadOnlyList<string> formattedRow, int[] widths)
    {
        IEnumerable<string> cells = formattedRow.Select((text, j) => table.ColumnTypes[j] is AgateText
            ? PythonCodePointText.LeftJustify(text, widths[j])
            : PythonCodePointText.RightJustify(text, widths[j]));
        output.Write("|" + string.Join("|", cells.Select(cell => $" {cell} ")) + "|\n");
    }

    /// <summary>A <c>Number</c> column's pattern: its decimal places and the ellipsis after a cut number.</summary>
    private sealed record NumberFormatter(long DecimalPlaces, string Suffix);
}

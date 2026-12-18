using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvsort;

/// <summary>
/// agate 1.14.2's <c>Table.to_csv</c> (<c>agate/table/to_csv.py</c> lines 4-45) to standard output: the column
/// names, then each row through its column type's <c>csvify</c>.
/// </summary>
internal static class AgateTableCsvWriter
{
    /// <summary>Writes the table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="lineNumbers">Whether <c>-l</c> asks the writer for a <c>line_number</c> column.</param>
    public static void Write(AgateTable table, TextWriter output, bool lineNumbers)
    {
        AgateCsvWriter writer = new(output, new CsvDialectOptions(), lineNumbers);
        writer.WriteRow(table.ColumnNames);
        foreach (IReadOnlyList<object?> row in table.Rows)
        {
            writer.WriteRow(row.Select(Csvify));
        }
    }

    /// <summary>
    /// <c>csvify</c>: <c>None</c> stays <c>None</c>; <c>Date</c> and <c>DateTime</c> write <c>isoformat()</c>
    /// (<c>agate/data_types/date.py</c>, <c>date_time.py</c>); every other type writes <c>str(d)</c>
    /// (<c>agate/data_types/base.py</c>).
    /// </summary>
    internal static string? Csvify(object? value) => value switch
    {
        null => null,
        PythonDateTime dateTime => dateTime.IsoFormat(),
        bool flag => flag ? "True" : "False",
        _ => value.ToString(),
    };
}

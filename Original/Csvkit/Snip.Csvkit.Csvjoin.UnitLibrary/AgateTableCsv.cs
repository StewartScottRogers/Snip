using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// agate 1.14.2's <c>Table.to_csv</c> (<c>agate/table/to_csv.py</c>) to a stream: the column names, then each
/// row through its column type's <c>csvify</c>, written by agate's writer with <c>\n</c> line endings.
/// </summary>
internal static class AgateTableCsv
{
    /// <summary>Writes <paramref name="table"/>.</summary>
    /// <param name="table">The table.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="lineNumbers">Whether <c>-l</c> asks for a line number column first.</param>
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
    /// <c>csvify</c>: <c>DateTime</c> writes <c>isoformat()</c> (with <c>T</c>); every other type's value is written
    /// as its <c>str()</c> (<c>Date</c>'s <c>isoformat()</c> is its <c>str()</c>), and None as an empty field.
    /// </summary>
    private static object? Csvify(object? value) => value is PythonDateTime dateTime ? dateTime.IsoFormat() : value;
}

namespace Snip.Csvkit.Arguments.Common;

/// <summary>
/// csvkit 2.2.0's <c>get_rows_and_column_names_and_column_ids</c> (<c>csvkit/cli.py</c> lines 406-433): the
/// rows after the header, the column names (default headers with <c>-H</c>) and the positions
/// <c>-c</c>/<c>--columns</c> and <c>-C</c>/<c>--not-columns</c> select.
/// </summary>
/// <param name="Rows">The data rows, read lazily; with <c>-H</c> the first row is among them.</param>
/// <param name="ColumnNames">The column names.</param>
/// <param name="ColumnIds">The selected zero-based column positions.</param>
public sealed record ColumnSelection(IEnumerable<IReadOnlyList<object?>> Rows, ColumnNames ColumnNames, IReadOnlyList<int> ColumnIds)
{
    /// <summary>Reads the header and selects the columns, as <c>get_rows_and_column_names_and_column_ids(**kwargs)</c> does.</summary>
    /// <param name="arguments">The tool's parsed arguments; it must have <c>columns</c>, and may have <c>not_columns</c>.</param>
    /// <param name="readerArguments">The reader keyword arguments the tool passes.</param>
    /// <param name="lines">The input lines, each with its line ending.</param>
    /// <param name="lineNumbers">The <c>line_numbers</c> keyword argument: a line number column comes first and column numbers shift by one.</param>
    /// <returns>The rows, names and selected positions; all empty when the input has no rows.</returns>
    /// <exception cref="ColumnIdentifierException">A column identifier is invalid.</exception>
    public static ColumnSelection Read(CommonArguments arguments, CsvReaderArguments readerArguments, IEnumerable<string> lines, bool lineNumbers = false)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(readerArguments);
        Agate.Csv.AgateCsvReader reader = readerArguments.CreateReader(arguments.SkipLines(lines), lineNumbers);
        IReadOnlyList<object?>? first = reader.ReadRow();
        if (first is null)
        {
            return new ColumnSelection([], new ColumnNames([], isTuple: false), []);
        }

        bool noHeaderRow = CommonArguments.IsTrue(arguments.GetAttribute("no_header_row"));
        ColumnNames names = noHeaderRow ? DefaultHeaders.Make(first.Count) : new ColumnNames(first, isTuple: false);
        IEnumerable<IReadOnlyList<object?>> rows = noHeaderRow ? ReadRows(reader).Prepend(first) : ReadRows(reader);
        int columnOffset = arguments.GetColumnOffset() - (lineNumbers ? 1 : 0);
        IReadOnlyList<int> columnIds = ColumnIdentifiers.Parse(
            arguments.GetAttribute("columns") as string,
            names,
            columnOffset,
            arguments.GetAttributeOrNone("not_columns") as string);
        return new ColumnSelection(rows, names, columnIds);
    }

    private static IEnumerable<IReadOnlyList<object?>> ReadRows(Agate.Csv.AgateCsvReader reader)
    {
        while (reader.ReadRow() is IReadOnlyList<object?> row)
        {
            yield return row;
        }
    }
}

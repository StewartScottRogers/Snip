using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// agate 1.14.2's <c>Table</c> (<c>agate/table/__init__.py</c>): the column names, each column's data type, and the
/// rows of cast values (a <see cref="string"/>, <see cref="bool"/>, <see cref="PythonDecimal"/>,
/// <see cref="PythonDate"/>, <see cref="PythonDateTime"/>, <see cref="PythonTimeDelta"/> or <see langword="null"/>),
/// each row as long as the names.
/// </summary>
/// <param name="ColumnNames">The column names (<c>_column_names</c>).</param>
/// <param name="ColumnTypes">The column types (<c>_column_types</c>).</param>
/// <param name="Rows">The rows (<c>_rows</c>).</param>
public sealed record AgateTable(IReadOnlyList<string> ColumnNames, IReadOnlyList<AgateDataType> ColumnTypes, IReadOnlyList<IReadOnlyList<object?>> Rows)
{
    /// <summary>
    /// Ports <c>Table(rows, column_names, column_types=TypeTester)</c> (lines 73-140): the names made unique
    /// (<c>deduplicate</c>), or, when none are given or the header is empty, letter names as wide as the first row
    /// with a <c>RuntimeWarning</c> (lines 81-91); the types the tester infers over every row; then each row padded
    /// with None and cast, a row longer than the names raising <c>ValueError</c> (lines 119-140).
    /// </summary>
    /// <param name="rows">The rows as read.</param>
    /// <param name="columnNames">The header, or <see langword="null"/> when there is none.</param>
    /// <param name="tester">The type tester (<c>get_column_types</c>).</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <param name="tableSite">Where Python reports the <c>Column names not specified</c> warning: the caller of <c>Table(...)</c>.</param>
    /// <param name="valueCast">How a value that is not a string is tested and cast; <see cref="AgateValueCast.ForCsv"/> when omitted.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a name that is not a string or a row longer than the names, or what a type's <c>cast</c> raises.</exception>
    public static AgateTable Create(
        IReadOnlyList<IReadOnlyList<object?>> rows,
        IReadOnlyList<object?>? columnNames,
        AgateTypeTester tester,
        AgateWarnings warnings,
        AgateWarningSite tableSite,
        AgateValueCast? valueCast = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(tester);
        AgateValueCast cast = valueCast ?? AgateValueCast.ForCsv;
        IReadOnlyList<string> names = columnNames is { Count: > 0 }
            ? AgateColumnNames.Deduplicate(columnNames, warnings)
            : LetterNames(rows, warnings, tableSite);
        IReadOnlyList<AgateDataType> types = tester.Run(rows, names, cast.Test);
        List<IReadOnlyList<object?>> castRows = new(rows.Count);
        for (int index = 0; index < rows.Count; index++)
        {
            castRows.Add(CastRow(rows[index], index, types, cast));
        }

        return new AgateTable(names, types, castRows);
    }

    /// <summary>
    /// Ports <c>Table._fork</c> with new names and rows (as <c>join</c> calls it): the names made unique again, with
    /// <c>deduplicate</c>'s warnings.
    /// </summary>
    /// <param name="columnNames">The new names.</param>
    /// <param name="columnTypes">The new types, one per name.</param>
    /// <param name="rows">The new rows.</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <returns>The table.</returns>
    public static AgateTable Fork(IReadOnlyList<string> columnNames, IReadOnlyList<AgateDataType> columnTypes, IReadOnlyList<IReadOnlyList<object?>> rows, AgateWarnings warnings)
    {
        ArgumentNullException.ThrowIfNull(columnNames);
        return new AgateTable(AgateColumnNames.Deduplicate([.. columnNames], warnings), columnTypes, rows);
    }

    /// <summary>
    /// Ports <c>Table.to_csv(f, **writer_kwargs)</c> (<c>agate/table/to_csv.py</c>): the column names, then each row
    /// through its column type's <c>csvify</c>, written by agate's writer with <c>\n</c> line endings.
    /// </summary>
    /// <param name="output">Where the CSV goes.</param>
    /// <param name="lineNumbers">Whether <c>-l</c> asks the writer for a <c>line_number</c> column first.</param>
    public void WriteCsv(TextWriter output, bool lineNumbers)
    {
        AgateCsvWriter writer = new(output, new CsvDialectOptions(), lineNumbers);
        writer.WriteRow(ColumnNames);
        foreach (IReadOnlyList<object?> row in Rows)
        {
            writer.WriteRow(row.Select(Csvify));
        }
    }

    /// <summary>
    /// <c>csvify</c>: <c>DateTime</c> writes <c>isoformat()</c> with <c>T</c> (date_time.py line 124); every other
    /// type's value is written as its <c>str()</c> (<c>Date</c>'s <c>isoformat()</c> is its <c>str()</c>), None as an
    /// empty field.
    /// </summary>
    private static object? Csvify(object? value) => value is PythonDateTime dateTime ? dateTime.IsoFormat() : value;

    /// <summary>Lines 81-91: no names, so the first row's width gives letter names, with a <c>RuntimeWarning</c>; no rows give none.</summary>
    private static List<string> LetterNames(IReadOnlyList<IReadOnlyList<object?>> rows, AgateWarnings warnings, AgateWarningSite tableSite)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        List<string> names = [.. Enumerable.Range(0, rows[0].Count).Select(AgateColumnNames.LetterName)];
        warnings.Warn(tableSite, "RuntimeWarning", $"Column names not specified. \"{AgateColumnNames.TupleStr(names)}\" will be used as names.");
        return names;
    }

    /// <summary>Lines 123-140: a row longer than the columns is refused, a shorter one padded with None, and each value cast.</summary>
    private static List<object?> CastRow(IReadOnlyList<object?> row, int index, IReadOnlyList<AgateDataType> types, AgateValueCast cast)
    {
        if (row.Count > types.Count)
        {
            throw new PythonException("ValueError", string.Create(CultureInfo.InvariantCulture, $"Row {index} has {row.Count} values, but Table only has {types.Count} columns."));
        }

        return [.. types.Select((type, column) => cast.Cast(type, column < row.Count ? row[column] : null))];
    }
}

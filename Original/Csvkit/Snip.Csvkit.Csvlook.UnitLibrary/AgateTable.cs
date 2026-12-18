using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvlook;

/// <summary>
/// agate 1.14.2's <c>Table</c> as <c>Table(rows, column_names, column_types=TypeTester)</c> builds it
/// (<c>agate/table/__init__.py</c> lines 77-150): the column names, the inferred types, and every row cast to them.
/// </summary>
internal sealed class AgateTable
{
    private AgateTable(IReadOnlyList<string> columnNames, IReadOnlyList<AgateDataType> columnTypes, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        ColumnNames = columnNames;
        ColumnTypes = columnTypes;
        Rows = rows;
    }

    /// <summary>Gets the column names.</summary>
    public IReadOnlyList<string> ColumnNames { get; }

    /// <summary>Gets each column's data type.</summary>
    public IReadOnlyList<AgateDataType> ColumnTypes { get; }

    /// <summary>Gets the rows, each as long as <see cref="ColumnNames"/>, holding cast values.</summary>
    public IReadOnlyList<IReadOnlyList<object?>> Rows { get; }

    /// <summary>
    /// Ports <c>Table.__init__</c>: names from <paramref name="columnNames"/> deduplicated, or, when none are given
    /// or the header is empty, letter names as wide as the first row with a <c>RuntimeWarning</c> (lines 82-93);
    /// the types <paramref name="typeTester"/> infers over every row (lines 109-112); then each row padded with
    /// <c>None</c> and cast, a row wider than the names raising <c>ValueError</c> (lines 120-138).
    /// </summary>
    /// <param name="rows">The data rows: strings, floats from a <c>-u 2</c> reader, or <see langword="null"/>.</param>
    /// <param name="columnNames">The header row, or <see langword="null"/> when there is none.</param>
    /// <param name="typeTester">The type tester.</param>
    /// <param name="warn">Receives each warning; the column names warning is given only when <paramref name="warnColumnNames"/> is set.</param>
    /// <param name="warnColumnNames">Whether the <c>Column names not specified</c> warning is shown (csvkit ignores it under <c>-H</c>).</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException">A row is wider than the names, a name is a float, or a value fails to cast.</exception>
    public static AgateTable Create(
        IEnumerable<IReadOnlyList<object?>> rows,
        IReadOnlyList<object?>? columnNames,
        AgateTypeTester typeTester,
        Action<PythonWarning> warn,
        bool warnColumnNames)
    {
        List<IReadOnlyList<string?>> textRows = [.. rows.Select(row => (IReadOnlyList<string?>)[.. row.Select(TextOf)])];
        IReadOnlyList<string> names = columnNames is { Count: > 0 }
            ? AgateColumnNames.Deduplicate(columnNames, warn)
            : LetterNames(textRows, warn, warnColumnNames);
        IReadOnlyList<AgateDataType> types = typeTester.Run(textRows, names);
        List<IReadOnlyList<object?>> castRows = [];
        for (int i = 0; i < textRows.Count; i++)
        {
            castRows.Add(CastRow(textRows[i], i, names.Count, types));
        }

        return new AgateTable(names, types, castRows);
    }

    /// <summary>
    /// A field as the type tester and <c>cast</c> read it: a float as its <c>repr</c>, which agate's <c>Number</c>
    /// and <c>Text</c> cast it through (ADR-0140).
    /// </summary>
    private static string? TextOf(object? field) => field is double number ? PythonFloatText.Repr(number) : (string?)field;

    private static IReadOnlyList<string> LetterNames(List<IReadOnlyList<string?>> rows, Action<PythonWarning> warn, bool warnColumnNames)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        List<string> names = [.. Enumerable.Range(0, rows[0].Count).Select(AgateColumnNames.LetterName)];
        if (warnColumnNames)
        {
            warn(new PythonWarning("agate/table/from_csv.py", 104, "RuntimeWarning", $"Column names not specified. \"{PythonTuple(names)}\" will be used as names.", "return Table(rows, column_names, column_types, row_names=row_names)"));
        }

        return names;
    }

    /// <summary><c>str(tuple_of_names)</c>: <c>('a', 'b')</c>, <c>('a',)</c> for one and <c>()</c> for none.</summary>
    private static string PythonTuple(List<string> names) => names.Count == 1
        ? $"('{names[0]}',)"
        : "(" + string.Join(", ", names.Select(name => $"'{name}'")) + ")";

    private static object?[] CastRow(IReadOnlyList<string?> row, int index, int width, IReadOnlyList<AgateDataType> types)
    {
        if (row.Count > width)
        {
            throw new PythonException("ValueError", string.Create(CultureInfo.InvariantCulture, $"Row {index} has {row.Count} values, but Table only has {width} columns."));
        }

        object?[] values = new object?[width];
        for (int j = 0; j < width; j++)
        {
            values[j] = types[j].Cast(j < row.Count ? row[j] : null);
        }

        return values;
    }
}

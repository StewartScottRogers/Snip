using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvsort;

/// <summary>
/// The parts of agate 1.14.2's <c>Table</c> (<c>agate/table/__init__.py</c>) csvsort uses: the column names,
/// the column types a <c>TypeTester</c> inferred, and the rows, each value cast to its column's type.
/// </summary>
/// <param name="ColumnNames">The column names.</param>
/// <param name="ColumnTypes">The column types, one per name.</param>
/// <param name="Rows">The rows, each as long as the names.</param>
internal sealed record AgateTable(IReadOnlyList<string> ColumnNames, IReadOnlyList<AgateDataType> ColumnTypes, IReadOnlyList<IReadOnlyList<object?>> Rows)
{
    /// <summary>
    /// <c>Table(rows, column_names, column_types)</c> with a <c>TypeTester</c> (lines 73-142): names the columns,
    /// infers their types, then pads each short row with nulls and casts every value.
    /// </summary>
    /// <param name="rows">The rows the reader gave: strings, and floats under a non-numeric quoting.</param>
    /// <param name="columnNames">The header row, or <see langword="null"/> when there is none.</param>
    /// <param name="tester">The type tester.</param>
    /// <param name="warn">Receives each warning's text.</param>
    /// <param name="ignoreNamesNotSpecified">Whether csvkit's <c>-H</c> filter hides the <c>Column names not specified</c> warning (<c>csvkit/cli.py</c> lines 142-144).</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a row longer than the columns or a name that is not a string, or what a type's <c>cast</c> raises.</exception>
    public static AgateTable Create(
        IReadOnlyList<IReadOnlyList<object?>> rows,
        IReadOnlyList<object?>? columnNames,
        AgateTypeTester tester,
        Action<string> warn,
        bool ignoreNamesNotSpecified)
    {
        IReadOnlyList<string> names = Names(rows, columnNames, warn, ignoreNamesNotSpecified);
        List<IReadOnlyList<string?>> textRows = [.. rows.Select(TextRow)];
        IReadOnlyList<AgateDataType> types = AdjustForFloats(tester.Run(textRows, names), tester, rows, textRows);
        List<IReadOnlyList<object?>> castRows = [];
        for (int index = 0; index < textRows.Count; index++)
        {
            castRows.Add(Cast(textRows[index], index, types));
        }

        return new AgateTable(names, types, castRows);
    }

    /// <summary>Lines 79-91: the header deduplicated when it has any cell, else letter names.</summary>
    private static IReadOnlyList<string> Names(IReadOnlyList<IReadOnlyList<object?>> rows, IReadOnlyList<object?>? columnNames, Action<string> warn, bool ignoreNamesNotSpecified)
    {
        if (columnNames is { Count: > 0 })
        {
            return AgateColumnNames.Deduplicate(columnNames, warn);
        }

        return LetterNames(rows, ignoreNamesNotSpecified ? static _ => { } : warn);
    }

    private static IReadOnlyList<string?> TextRow(IReadOnlyList<object?> row) => [.. row.Select(Text)];

    /// <summary>Lines 81-91: the first row's letter names, with a <c>RuntimeWarning</c>; no names when there are no rows.</summary>
    private static IReadOnlyList<string> LetterNames(IReadOnlyList<IReadOnlyList<object?>> rows, Action<string> warn)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        List<string> names = [.. Enumerable.Range(0, rows[0].Count).Select(AgateColumnNames.LetterName)];
        warn(PythonWarning.ColumnNamesNotSpecified.Format($"Column names not specified. \"{TupleRepr(names)}\" will be used as names."));
        return names;
    }

    /// <summary><c>str(tuple)</c> of letter names: <c>('a', 'b')</c>, <c>('a',)</c> or <c>()</c>.</summary>
    private static string TupleRepr(List<string> names) =>
        "(" + string.Join(", ", names.Select(name => "'" + name + "'")) + (names.Count == 1 ? ",)" : ")");

    /// <summary>A value as a string a type casts: a float as <c>repr(float)</c>, which every agate type casts as it casts the float, but for the rule <see cref="AdjustForFloats"/> applies.</summary>
    private static string? Text(object? value) => value is double number ? PythonFloatRepr.Format(number) : (string?)value;

    /// <summary>
    /// A float casts only to <c>Number</c> (<c>Decimal(repr(d))</c>) and <c>Text</c> (<c>str(d)</c>):
    /// <c>Boolean</c>, <c>TimeDelta</c>, <c>Date</c> and <c>DateTime</c> raise <c>CastError</c> for any value that
    /// is not a string. So a column holding a float is <c>Number</c> when every value tested casts to it, else <c>Text</c>.
    /// </summary>
    private static IReadOnlyList<AgateDataType> AdjustForFloats(
        IReadOnlyList<AgateDataType> types, AgateTypeTester tester, IReadOnlyList<IReadOnlyList<object?>> rows, List<IReadOnlyList<string?>> textRows)
    {
        List<AgateDataType> adjusted = [.. types];
        AgateDataType? number = tester.PossibleTypes.FirstOrDefault(type => type is AgateNumber);
        for (int column = 0; column < adjusted.Count; column++)
        {
            if (rows.Any(row => column < row.Count && row[column] is double))
            {
                adjusted[column] = number is not null && textRows.All(row => column >= row.Count || number.Test(row[column]))
                    ? number
                    : tester.PossibleTypes[^1];
            }
        }

        return adjusted;
    }

    /// <summary>Lines 123-140: a row longer than the columns raises; a shorter one is padded with nulls; every value is cast.</summary>
    private static object?[] Cast(IReadOnlyList<string?> row, int index, IReadOnlyList<AgateDataType> types)
    {
        if (row.Count > types.Count)
        {
            throw new PythonException("ValueError", string.Create(CultureInfo.InvariantCulture, $"Row {index} has {row.Count} values, but Table only has {types.Count} columns."));
        }

        return [.. types.Select((type, column) => type.Cast(column < row.Count ? row[column] : null))];
    }
}

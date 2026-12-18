using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// The part of agate 1.14.2's <c>Table</c> (<c>agate/table/__init__.py</c>) csvjoin needs: column names made
/// unique, and rows of cast values (a <see cref="string"/>, <see cref="bool"/>, <see cref="PythonDecimal"/>,
/// <see cref="PythonDate"/>, <see cref="PythonDateTime"/>, <see cref="PythonTimeDelta"/> or <see langword="null"/>),
/// each as long as the names.
/// </summary>
internal sealed class AgateTable
{
    private AgateTable(IReadOnlyList<string> columnNames, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        ColumnNames = columnNames;
        Rows = rows;
    }

    /// <summary>Gets the column names (<c>_column_names</c>).</summary>
    public IReadOnlyList<string> ColumnNames { get; }

    /// <summary>Gets the rows (<c>_rows</c>).</summary>
    public IReadOnlyList<IReadOnlyList<object?>> Rows { get; }

    /// <summary>
    /// Ports <c>Table.__init__</c> for rows read from a CSV file: the names made unique (<c>deduplicate</c>), or
    /// letter names from the first row's width when there are none (with agate's <c>RuntimeWarning</c>); the types
    /// inferred by <paramref name="typeTester"/>; then each row padded with <c>None</c> and cast.
    /// </summary>
    /// <param name="rows">The rows the reader returns after the header, read as they are enumerated.</param>
    /// <param name="columnNames">The header row, or <see langword="null"/> when there is none.</param>
    /// <param name="typeTester">The type tester (<c>get_column_types</c>).</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a name that is not a string or None, or a row longer than the names.</exception>
    public static AgateTable Create(IEnumerable<IReadOnlyList<object?>> rows, IReadOnlyList<object?>? columnNames, AgateTypeTester typeTester, PythonWarnings warnings)
    {
        using IEnumerator<IReadOnlyList<object?>> enumerator = rows.GetEnumerator();
        List<IReadOnlyList<object?>> read = [];
        IReadOnlyList<string> names = columnNames is { Count: > 0 }
            ? Deduplicate(columnNames, warnings)
            : NamesFromFirstRow(enumerator, read, warnings);
        while (enumerator.MoveNext())
        {
            read.Add(enumerator.Current);
        }

        List<IReadOnlyList<string?>> texts = [.. read.Select(row => (IReadOnlyList<string?>)[.. row.Select(Str)])];
        IReadOnlyList<AgateDataType> types = typeTester.Run(texts, names);
        return new AgateTable(names, [.. texts.Select((row, index) => CastRow(row, index, types))]);
    }

    /// <summary>
    /// Lines 9-18 of <c>__init__</c>: with no names, the first row (kept in <paramref name="read"/>) gives letter names and
    /// a <c>RuntimeWarning</c>; with no rows either, there are no columns.
    /// </summary>
    private static IReadOnlyList<string> NamesFromFirstRow(IEnumerator<IReadOnlyList<object?>> enumerator, List<IReadOnlyList<object?>> read, PythonWarnings warnings)
    {
        if (!enumerator.MoveNext())
        {
            return [];
        }

        read.Add(enumerator.Current);
        List<string> names = [.. Enumerable.Range(0, enumerator.Current.Count).Select(DefaultHeaders.LetterName)];
        warnings.Warn(PythonWarningSite.TableWithoutColumnNames, "RuntimeWarning", $"Column names not specified. \"{TupleStr(names)}\" will be used as names.");
        return names;
    }

    /// <summary>Ports <c>Table._fork</c> after a join: the names made unique again, the rows kept.</summary>
    /// <param name="columnNames">The joined names.</param>
    /// <param name="rows">The joined rows.</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <returns>The table.</returns>
    public static AgateTable Fork(IReadOnlyList<string> columnNames, IReadOnlyList<IReadOnlyList<object?>> rows, PythonWarnings warnings) =>
        new(Deduplicate([.. columnNames], warnings), rows);

    /// <summary>
    /// Ports <c>utils.deduplicate(values, column_names=True)</c> (agate/utils.py lines 253-292): an empty name (or
    /// any Python false value) becomes its letter name with an <c>UnnamedColumnWarning</c>; a repeated one gets
    /// <c>_2</c>, <c>_3</c> and so on with a <c>DuplicateColumnWarning</c>.
    /// </summary>
    private static List<string> Deduplicate(IReadOnlyList<object?> values, PythonWarnings warnings)
    {
        List<string> finalValues = [];
        for (int i = 0; i < values.Count; i++)
        {
            string newValue = ColumnName(values[i], i, warnings);
            string finalValue = newValue;
            int duplicates = 0;
            while (finalValues.Contains(finalValue))
            {
                finalValue = $"{newValue}_{duplicates + 2}";
                duplicates++;
            }

            if (duplicates > 0)
            {
                warnings.Warn(PythonWarningSite.DuplicateColumn, "DuplicateColumnWarning", $"Column name \"{newValue}\" already exists in Table. Column will be renamed to \"{finalValue}\".");
            }

            finalValues.Add(finalValue);
        }

        return finalValues;
    }

    /// <summary>Lines 269-276: <c>if not value</c> gives the letter name, a string is kept, anything else is a <c>ValueError</c>.</summary>
    private static string ColumnName(object? value, int index, PythonWarnings warnings)
    {
        if (IsPythonFalse(value))
        {
            string letterName = DefaultHeaders.LetterName(index);
            warnings.Warn(PythonWarningSite.UnnamedColumn, "UnnamedColumnWarning", $"Column {index} has no name. Using \"{letterName}\".");
            return letterName;
        }

        return value as string ?? throw new PythonException("ValueError", "Column names must be strings or None.");
    }

    /// <summary>Python's <c>not value</c> for a header value, which the reader gives as a string, a float or None.</summary>
    private static bool IsPythonFalse(object? value) =>
        value is null || (value is string text ? text.Length == 0 : (double)value == 0);

    /// <summary>
    /// A value as agate's types take it: a string or None as it is, and a float (read under
    /// <c>QUOTE_NONNUMERIC</c>) as its <c>repr</c>, which <c>Number</c> and <c>Text</c> cast as they cast the float.
    /// </summary>
    private static string? Str(object? value) => value is null or string ? (string?)value : new ColumnNames([value], isTuple: false).StrAt(0);

    /// <summary><c>str(tuple)</c> of the names.</summary>
    private static string TupleStr(IReadOnlyList<string> names) =>
        "(" + string.Join(", ", names.Select(PythonStrings.Repr)) + (names.Count == 1 ? ",)" : ")");

    /// <summary><c>Table.__init__</c>'s cast loop: a row longer than the names is a <c>ValueError</c>, a shorter one is padded with None.</summary>
    private static List<object?> CastRow(IReadOnlyList<string?> row, int index, IReadOnlyList<AgateDataType> types)
    {
        if (row.Count > types.Count)
        {
            throw new PythonException("ValueError", $"Row {index} has {row.Count} values, but Table only has {types.Count} columns.");
        }

        return [.. types.Select((type, column) => type.Cast(column < row.Count ? row[column] : null))];
    }
}

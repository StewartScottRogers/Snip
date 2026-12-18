using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.Json;

namespace Snip.Csvkit.In2csv.Table;

/// <summary>
/// agate 1.14.2's <c>Table</c> as in2csv uses it (<c>agate/table/__init__.py</c> lines 73-140, <c>to_csv.py</c>):
/// the column names deduplicated, each column's type inferred by csvkit's <c>TypeTester</c>, every value cast to
/// its column's type, and the table written as CSV with each type's <c>csvify</c>.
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

    /// <summary>Gets the rows of cast values.</summary>
    public IReadOnlyList<IReadOnlyList<object?>> Rows { get; }

    /// <summary>
    /// <c>Table(rows, column_names, column_types)</c> with a <c>TypeTester</c>: names deduplicated when given (lines
    /// 79-80), else letter names from the first row's width with a <c>RuntimeWarning</c> (lines 81-91); types
    /// inferred over every row; each row padded with None or refused when longer than the names (lines 123-138).
    /// </summary>
    /// <param name="rows">The rows as read.</param>
    /// <param name="columnNames">The names, or <see langword="null"/> or empty for letter names.</param>
    /// <param name="possibleTypes">The <c>TypeTester</c>'s types, in order of preference.</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <param name="tableLocation">Where Python reports the <c>Column names not specified</c> warning.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a name that is not a string or a row longer than the names.</exception>
    public static AgateTable Create(
        IReadOnlyList<IReadOnlyList<object?>> rows,
        IReadOnlyList<object?>? columnNames,
        IReadOnlyList<AgateDataType> possibleTypes,
        AgateWarnings warnings,
        AgateWarningLocation tableLocation)
    {
        IReadOnlyList<string> names = columnNames is { Count: > 0 }
            ? Deduplicate(columnNames, warnings)
            : LetterNames(rows, warnings, tableLocation);
        IReadOnlyList<AgateDataType> types = InferTypes(rows, names.Count, possibleTypes);
        List<IReadOnlyList<object?>> castRows = [];
        for (int index = 0; index < rows.Count; index++)
        {
            castRows.Add(CastRow(rows[index], index, types));
        }

        return new AgateTable(names, types, castRows);
    }

    /// <summary><c>to_csv(f, **writer_kwargs)</c>: the names, then each row through its column's <c>csvify</c>.</summary>
    /// <param name="output">Where the CSV goes.</param>
    /// <param name="lineNumbers">Whether <c>-l</c> puts a line number column first.</param>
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
    /// <c>csvify</c>: None as None; a date as <c>isoformat()</c> (date.py line 102); a datetime as
    /// <c>isoformat()</c> with <c>T</c> (date_time.py line 124); a Decimal as itself and anything else as
    /// <c>str(d)</c> (number.py line 109, base.py line 43), both written as their <c>str</c>.
    /// </summary>
    private static object? Csvify(object? value) => value switch
    {
        null => null,
        PythonDateTime dateTime => dateTime.IsoFormat(),
        bool flag => flag ? "True" : "False",
        _ => value.ToString(),
    };

    /// <summary><c>utils.deduplicate(column_names, column_names=True)</c> (agate/utils.py lines 253-292).</summary>
    private static List<string> Deduplicate(IReadOnlyList<object?> columnNames, AgateWarnings warnings)
    {
        List<string> finalValues = [];
        for (int index = 0; index < columnNames.Count; index++)
        {
            string newValue = NameOf(columnNames[index], index, warnings);
            string finalValue = newValue;
            int duplicates = 0;
            while (finalValues.Contains(finalValue, StringComparer.Ordinal))
            {
                finalValue = newValue + "_" + (duplicates + 2).ToString(CultureInfo.InvariantCulture);
                duplicates++;
            }

            if (duplicates > 0)
            {
                warnings.Warn(AgateWarningLocation.DuplicateColumn, "DuplicateColumnWarning", $"Column name \"{newValue}\" already exists in Table. Column will be renamed to \"{finalValue}\".");
            }

            finalValues.Add(finalValue);
        }

        return finalValues;
    }

    /// <summary>Lines 269-276: a false name gets its letter name and an <c>UnnamedColumnWarning</c>; a name that is not a string is refused.</summary>
    private static string NameOf(object? value, int index, AgateWarnings warnings)
    {
        if (!PythonValues.IsTrue(value))
        {
            string letterName = DefaultHeaders.LetterName(index);
            warnings.Warn(AgateWarningLocation.UnnamedColumn, "UnnamedColumnWarning", string.Create(CultureInfo.InvariantCulture, $"Column {index} has no name. Using \"{letterName}\"."));
            return letterName;
        }

        return value as string ?? throw new PythonException("ValueError", "Column names must be strings or None.");
    }

    /// <summary>Lines 81-91: no names, so the first row's width gives letter names, with a <c>RuntimeWarning</c>; no rows give none.</summary>
    private static List<string> LetterNames(IReadOnlyList<IReadOnlyList<object?>> rows, AgateWarnings warnings, AgateWarningLocation tableLocation)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        List<string> names = [.. Enumerable.Range(0, rows[0].Count).Select(DefaultHeaders.LetterName)];
        warnings.Warn(tableLocation, "RuntimeWarning", $"Column names not specified. \"{TupleRepr(names)}\" will be used as names.");
        return names;
    }

    /// <summary><c>str(tuple)</c> of names: <c>()</c>, <c>('a',)</c>, <c>('a', 'b')</c>.</summary>
    private static string TupleRepr(List<string> names) => names.Count == 1
        ? "(" + PythonStrings.Repr(names[0]) + ",)"
        : "(" + string.Join(", ", names.Select(PythonStrings.Repr)) + ")";

    /// <summary>
    /// <c>TypeTester.run</c> (agate/type_tester.py lines 76-131) with no <c>force</c> and no <c>limit</c>: each
    /// column keeps the types every value it holds casts to, testing no more once one is left, and takes the
    /// first of them in preference order.
    /// </summary>
    private static List<AgateDataType> InferTypes(IReadOnlyList<IReadOnlyList<object?>> rows, int columnCount, IReadOnlyList<AgateDataType> possibleTypes)
    {
        List<HashSet<AgateDataType>> hypotheses = [.. Enumerable.Range(0, columnCount).Select(_ => new HashSet<AgateDataType>(possibleTypes, ReferenceEqualityComparer.Instance))];
        foreach (IReadOnlyList<object?> row in rows)
        {
            for (int column = 0; column < columnCount && column < row.Count; column++)
            {
                HashSet<AgateDataType> remaining = hypotheses[column];
                if (remaining.Count > 1)
                {
                    remaining.RemoveWhere(type => !AgateValueCast.Test(type, row[column]));
                }
            }
        }

        return [.. hypotheses.Select(remaining => possibleTypes.First(remaining.Contains))];
    }

    /// <summary>Lines 123-140: a row longer than the names is refused, a shorter one padded with None, and each value cast.</summary>
    private static List<object?> CastRow(IReadOnlyList<object?> row, int index, IReadOnlyList<AgateDataType> types)
    {
        if (row.Count > types.Count)
        {
            throw new PythonException("ValueError", string.Create(CultureInfo.InvariantCulture, $"Row {index} has {row.Count} values, but Table only has {types.Count} columns."));
        }

        return [.. types.Select((type, column) => AgateValueCast.Cast(type, column < row.Count ? row[column] : null))];
    }
}

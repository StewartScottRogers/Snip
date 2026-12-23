using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.Table;

/// <summary>
/// agate 1.14.2's <c>Table.to_json</c> (agate/table/to_json.py) as csvjson's <c>output_json</c> calls it
/// (csvjson.py lines 124-130), with each type's <c>jsonify</c> (agate/data_types/*.py): a number as a float, a
/// date, datetime, timedelta or text as a string, a boolean as itself.
/// </summary>
internal static class AgateTableJson
{
    /// <summary>Writes the table as a JSON array of objects, an object keyed by a column, or one object per line.</summary>
    /// <param name="table">The table.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="key">The <c>-k</c> column name, or <see langword="null"/>.</param>
    /// <param name="newline">Whether <c>--stream</c> asks for one object per line.</param>
    /// <param name="indent">The <c>-i</c> indent, or <see langword="null"/>.</param>
    /// <exception cref="PythonException">
    /// <c>ValueError</c> for <c>--stream</c> with <c>-i</c> or a repeated key, <c>KeyError</c> for a key that names no column.
    /// </exception>
    public static void Write(AgateTable table, TextWriter output, string? key, bool newline, BigInteger? indent)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (newline && indent is not null)
        {
            throw new PythonException("ValueError", "newline and indent may not be specified together.");
        }

        PythonJsonEncoder encoder = new(output, indent, ensureAscii: false, defaultValue: null);
        if (key is not null)
        {
            encoder.Dump(Keyed(table, key));
            return;
        }

        if (newline)
        {
            foreach (IReadOnlyList<object?> row in table.Rows)
            {
                encoder.Dump(RowObject(table, row));
                output.Write('\n');
            }

            return;
        }

        encoder.Dump(table.Rows.Select(row => (object?)RowObject(table, row)).ToList());
    }

    /// <summary>to_json.py lines 63-79: each row under its key column's value as <c>str()</c>, a number normalized first.</summary>
    private static PythonDict Keyed(AgateTable table, string key)
    {
        PythonDict output = new();
        foreach (IReadOnlyList<object?> row in table.Rows)
        {
            int column = IndexOfColumn(table, key);
            string text = KeyText(row[column]);
            if (output.ContainsKey(text))
            {
                throw new PythonException("ValueError", $"Value {text} is not unique in the key column.");
            }

            output.Set(text, RowObject(table, row));
        }

        return output;
    }

    /// <summary><c>row[key]</c> by name (agate/mapped_sequence.py line 88), or <c>KeyError</c>.</summary>
    private static int IndexOfColumn(AgateTable table, string key)
    {
        int column = table.ColumnNames.ToList().IndexOf(key);
        return column >= 0 ? column : throw new PythonException("KeyError", PythonStrings.Repr(key));
    }

    /// <summary><c>str(row[key].normalize())</c> for a <c>Decimal</c>, else <c>str(row[key])</c>.</summary>
    private static string KeyText(object? value) => value switch
    {
        null => "None",
        bool flag => flag ? "True" : "False",
        PythonDecimal number => PythonDecimalNormalize.Str(number),
        _ => value.ToString()!,
    };

    private static PythonDict RowObject(AgateTable table, IReadOnlyList<object?> row)
    {
        PythonDict data = new();
        for (int column = 0; column < row.Count; column++)
        {
            data.Set(table.ColumnNames[column], Jsonify(row[column]));
        }

        return data;
    }

    /// <summary>Each type's <c>jsonify</c>: <c>None</c> stays <c>None</c>.</summary>
    private static object? Jsonify(object? value) => value switch
    {
        PythonDecimal number => PythonValues.DecimalToFloat(number),
        PythonDate date => date.IsoFormat(),
        PythonDateTime dateTime => dateTime.IsoFormat(),
        PythonTimeDelta delta => delta.ToString(),
        _ => value,
    };
}

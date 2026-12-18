using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvstack;

/// <summary>
/// agate 1.14.2's <c>agate.csv.DictWriter</c> (<c>agate/csv_py3.py</c> lines 102-137) over CPython 3.14's
/// <c>csv.DictWriter</c> (<c>Lib/csv.py</c>): writes each dictionary's values in field name order, a missing key
/// as an empty field, after writing each <c>\r</c> in a string value as <c>\n</c>; with line numbers, a
/// <c>line_number</c> field first. A key outside the field names raises <c>ValueError</c> (<c>extrasaction='raise'</c>).
/// A dictionary is a list of key and value pairs, as <see cref="CsvDictReader"/> gives it.
/// </summary>
internal sealed class AgateCsvDictWriter
{
    private const string LineNumberField = "line_number";

    private readonly AgateCsvWriter writer;
    private readonly List<object?> fieldNames;
    private readonly bool lineNumbers;
    private int rowCount;

    /// <summary>Creates the writer; with <paramref name="lineNumbers"/>, <c>line_number</c> is inserted first in <paramref name="fieldNames"/>, as agate does.</summary>
    /// <param name="output">Where the records go.</param>
    /// <param name="fieldNames">The field names, in order; changed in place as agate changes the list it is given.</param>
    /// <param name="lineNumbers">Whether to put a line number field first.</param>
    public AgateCsvDictWriter(TextWriter output, List<object?> fieldNames, bool lineNumbers)
    {
        this.fieldNames = fieldNames;
        this.lineNumbers = lineNumbers;
        if (lineNumbers)
        {
            fieldNames.Insert(0, LineNumberField);
        }

        writer = new AgateCsvWriter(output, new CsvDialectOptions());
    }

    /// <summary>Sets <paramref name="key"/> in a Python <c>dict</c>: a new key goes last, an existing one keeps its place.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    public static void Assign(List<KeyValuePair<object?, object?>> dictionary, object? key, object? value)
    {
        int index = dictionary.FindIndex(pair => Equals(pair.Key, key));
        if (index < 0)
        {
            dictionary.Add(new(key, value));
        }
        else
        {
            dictionary[index] = new(dictionary[index].Key, value);
        }
    }

    /// <summary><c>writeheader()</c>: writes <c>dict(zip(fieldnames, fieldnames))</c> through <see cref="WriteRow"/>.</summary>
    public void WriteHeader()
    {
        List<KeyValuePair<object?, object?>> header = [];
        foreach (object? name in fieldNames)
        {
            Assign(header, name, name);
        }

        WriteRow(header);
    }

    /// <summary><c>writerow(row)</c>.</summary>
    /// <param name="row">The dictionary.</param>
    /// <exception cref="PythonException"><c>ValueError: dict contains fields not in fieldnames: ...</c>.</exception>
    public void WriteRow(IReadOnlyList<KeyValuePair<object?, object?>> row)
    {
        List<KeyValuePair<object?, object?>> copy = [.. row.Select(ReplaceCarriageReturns)];
        if (lineNumbers)
        {
            Assign(copy, LineNumberField, rowCount == 0 ? LineNumberField : rowCount);
            rowCount++;
        }

        ThrowOnFieldsNotInFieldNames(copy);
        writer.WriteRow(fieldNames.Select(name => Lookup(copy, name)));
    }

    private static KeyValuePair<object?, object?> ReplaceCarriageReturns(KeyValuePair<object?, object?> pair) =>
        pair.Value is string text ? new(pair.Key, text.Replace('\r', '\n')) : pair;

    /// <summary><c>_dict_to_list</c>'s <c>extrasaction == 'raise'</c> check (<c>Lib/csv.py</c>).</summary>
    private void ThrowOnFieldsNotInFieldNames(List<KeyValuePair<object?, object?>> row)
    {
        List<object?> wrongFields = [.. row.Select(pair => pair.Key).Where(key => !fieldNames.Contains(key))];
        if (wrongFields.Count > 0)
        {
            throw new PythonException("ValueError", "dict contains fields not in fieldnames: " + string.Join(", ", wrongFields.Select(Repr)));
        }
    }

    private static string Repr(object? key) => key is null ? "None" : PythonStrings.Repr((string)key);

    /// <summary><c>rowdict.get(key, self.restval)</c> with <c>restval=''</c>.</summary>
    private static object? Lookup(List<KeyValuePair<object?, object?>> row, object? key)
    {
        int index = row.FindIndex(pair => Equals(pair.Key, key));
        return index < 0 ? string.Empty : row[index].Value;
    }
}

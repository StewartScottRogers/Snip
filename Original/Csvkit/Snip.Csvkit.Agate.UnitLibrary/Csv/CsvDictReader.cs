namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// CPython 3.14's <c>csv.DictReader</c> (<c>Lib/csv.py</c>), which agate 1.14.2's <c>DictReader</c>
/// subclasses unchanged: maps each record onto the field names, read from the first record unless given.
/// A record is a Python <c>dict</c>: keys in first-assigned order, a repeated key keeping its first place
/// and its last value.
/// </summary>
public sealed class CsvDictReader
{
    private readonly CsvReader reader;
    private IReadOnlyList<object?>? fieldNames;

    /// <summary>Creates a dictionary reader.</summary>
    /// <param name="reader">The record reader.</param>
    /// <param name="fieldNames">The keys, or <see langword="null"/> to read them from the first record.</param>
    /// <param name="restKey">The key a long record's extra fields go under (<c>restkey</c>).</param>
    /// <param name="restValue">The value a short record's missing keys get (<c>restval</c>).</param>
    public CsvDictReader(CsvReader reader, IReadOnlyList<object?>? fieldNames = null, object? restKey = null, object? restValue = null)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.reader = reader;
        this.fieldNames = fieldNames;
        RestKey = restKey;
        RestValue = restValue;
    }

    /// <summary>Gets the key a long record's extra fields go under.</summary>
    public object? RestKey { get; }

    /// <summary>Gets the value a short record's missing keys get.</summary>
    public object? RestValue { get; }

    /// <summary>Gets the line number of the last record returned (<c>line_num</c>).</summary>
    public long LineNumber { get; private set; }

    /// <summary>
    /// Gets or sets the field names. Reading them when none are set reads the first record, or gives
    /// <see langword="null"/> when the input is empty.
    /// </summary>
    public IReadOnlyList<object?>? FieldNames
    {
        get
        {
            fieldNames ??= reader.ReadRow();
            LineNumber = reader.LineNumber;
            return fieldNames;
        }

        set => fieldNames = value;
    }

    /// <summary>Reads the next non-blank record as a dictionary, as <c>next(dict_reader)</c> does.</summary>
    /// <returns>The record's key and value pairs, or <see langword="null"/> at the end of the input.</returns>
    /// <exception cref="PythonException">
    /// <c>TypeError: 'NoneType' object is not iterable</c> when there are no field names but a record follows.
    /// </exception>
    public IReadOnlyList<KeyValuePair<object?, object?>>? ReadRow()
    {
        if (LineNumber == 0)
        {
            _ = FieldNames;
        }

        IReadOnlyList<object?>? row = reader.ReadRow();
        LineNumber = reader.LineNumber;
        while (row is { Count: 0 })
        {
            row = reader.ReadRow();
        }

        return row is null ? null : ToDictionary(row);
    }

    private static void Assign(List<KeyValuePair<object?, object?>> dictionary, object? key, object? value)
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

    private List<KeyValuePair<object?, object?>> ToDictionary(IReadOnlyList<object?> row)
    {
        IReadOnlyList<object?> names = fieldNames ?? throw new PythonException("TypeError", "'NoneType' object is not iterable");
        List<KeyValuePair<object?, object?>> dictionary = [];
        for (int index = 0; index < Math.Min(names.Count, row.Count); index++)
        {
            Assign(dictionary, names[index], row[index]);
        }

        if (names.Count < row.Count)
        {
            Assign(dictionary, RestKey, row.Skip(names.Count).ToList());
        }

        foreach (object? key in names.Skip(row.Count))
        {
            Assign(dictionary, key, RestValue);
        }

        return dictionary;
    }
}

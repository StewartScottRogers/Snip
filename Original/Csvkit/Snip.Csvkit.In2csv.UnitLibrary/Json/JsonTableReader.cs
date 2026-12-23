using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Json;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Json;

/// <summary>
/// agate 1.14.2's <c>Table.from_json</c> (<c>agate/table/from_json.py</c>), <c>Table.from_object</c>
/// (<c>from_object.py</c>) and <c>utils.parse_object</c> (<c>utils.py</c> lines 222-242), as in2csv calls them for the
/// <c>json</c> and <c>ndjson</c> formats.
/// </summary>
internal static class JsonTableReader
{
    /// <summary>
    /// <c>from_json(f, key=key, newline=newline, column_types=...)</c>: the document (or, for ndjson, each line's
    /// document) decoded with <c>parse_float=Decimal</c>; a top-level object needs <c>key</c> and is replaced by its value.
    /// </summary>
    /// <param name="lines">The input's lines.</param>
    /// <param name="key">The <c>-k</c>/<c>--key</c> value, or <see langword="null"/>.</param>
    /// <param name="newline">Whether the input is newline-delimited JSON.</param>
    /// <param name="possibleTypes">The <c>TypeTester</c>'s types.</param>
    /// <param name="warnings">Where agate's warnings go.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException">What agate or <c>json</c> raises.</exception>
    public static AgateTable Read(IEnumerable<string> lines, string? key, bool newline, IReadOnlyList<AgateDataType> possibleTypes, AgateWarnings warnings)
    {
        if (key is not null && newline)
        {
            throw new PythonException("ValueError", "key and newline may not be specified together.");
        }

        object? document = newline
            ? lines.Select(line => PythonJsonDecoder.Loads(line, floatsAsDecimals: true)).ToList()
            : PythonJsonDecoder.Loads(string.Concat(lines), floatsAsDecimals: true);
        if (document is PythonDict dictionary)
        {
            document = ValueOfKey(dictionary, key);
        }

        return FromObject(document, possibleTypes, warnings);
    }

    /// <summary>from_json.py lines 65-71: <c>js[key]</c>, after refusing a missing or empty key.</summary>
    private static object? ValueOfKey(PythonDict dictionary, string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            throw new PythonException("TypeError", "When converting a JSON document with a top-level dictionary element, a key must be specified.");
        }

        return dictionary.ContainsKey(key) ? dictionary.Get(key) : throw new PythonException("KeyError", PythonStrings.Repr(key));
    }

    /// <summary>
    /// <c>Table.from_object(obj)</c>: each item flattened by <c>parse_object</c>, the names in the order first seen,
    /// and each row's missing names filled with None.
    /// </summary>
    private static AgateTable FromObject(object? document, IReadOnlyList<AgateDataType> possibleTypes, AgateWarnings warnings)
    {
        List<string> columnNames = [];
        List<PythonDict> rowObjects = [];
        foreach (object? item in Iterate(document))
        {
            PythonDict parsed = ParseObject(item, string.Empty);
            columnNames.AddRange(parsed.Keys.Cast<string>().Where(name => !columnNames.Contains(name, StringComparer.Ordinal)).ToList());
            rowObjects.Add(parsed);
        }

        List<IReadOnlyList<object?>> rows = [.. rowObjects.Select(row => (IReadOnlyList<object?>)[.. columnNames.Select(row.Get)])];
        return AgateTable.Create(rows, [.. columnNames], new AgateTypeTester(types: possibleTypes), warnings, AgateWarningSite.FromObjectTable, In2csvValueStr.Cast);
    }

    /// <summary><c>for sub in obj</c>: a list's items, a dict's keys, a string's characters; anything else is not iterable.</summary>
    private static IEnumerable<object?> Iterate(object? value) => value switch
    {
        List<object?> items => items,
        PythonDict dictionary => dictionary.Keys,
        string text => TextElements(text),
        _ => throw new PythonException("TypeError", $"'{PythonValues.TypeName(value)}' object is not iterable"),
    };

    /// <summary>A string's code points, each as a one-character string.</summary>
    private static IEnumerable<object?> TextElements(string text)
    {
        for (int index = 0; index < text.Length; index++)
        {
            int length = char.IsSurrogatePair(text, index) ? 2 : 1;
            yield return text.Substring(index, length);
            index += length - 1;
        }
    }

    /// <summary>
    /// <c>parse_object(obj, path)</c>: a dict's items and a list's items (keyed by index) flattened under
    /// <c>path + key + '/'</c>; any other value keyed by its path stripped of <c>/</c>.
    /// </summary>
    private static PythonDict ParseObject(object? value, string path)
    {
        PythonDict flattened = new();
        IEnumerable<(string Key, object? Value)>? members = value switch
        {
            PythonDict dictionary => dictionary.Keys.Cast<string>().Select(key => (key, dictionary.Get(key))),
            List<object?> items => items.Select((item, index) => (index.ToString(CultureInfo.InvariantCulture), item)),
            _ => null,
        };
        if (members is null)
        {
            flattened.Set(path.Trim('/'), value);
            return flattened;
        }

        foreach ((string key, object? member) in members)
        {
            PythonDict nested = ParseObject(member, path + key + "/");
            foreach (string name in nested.Keys.Cast<string>())
            {
                flattened.Set(name, nested.Get(name));
            }
        }

        return flattened;
    }
}

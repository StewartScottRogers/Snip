using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Aggregations;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvstat.Formatting;

namespace Snip.Csvkit.Csvstat.Reports;

/// <summary>
/// csvstat's <c>--json</c> report: <c>print_json</c> (<c>csvkit/utilities/csvstat.py</c> lines 345-351), which is
/// <c>json.dump(data, f, default=default_float_decimal, ensure_ascii=False, indent=indent)</c> through CPython 3.14's
/// pure-Python <c>_make_iterencode</c> (<c>Lib/json/encoder.py</c>) for the values csvstat's rows hold. No newline
/// follows the document.
/// </summary>
public static class CsvstatJsonReport
{
    /// <summary><c>ESCAPE_DCT</c>'s named escapes.</summary>
    private static readonly Dictionary<char, string> Escapes = new()
    {
        ['\\'] = @"\\",
        ['"'] = "\\\"",
        ['\b'] = @"\b",
        ['\f'] = @"\f",
        ['\n'] = @"\n",
        ['\r'] = @"\r",
        ['\t'] = @"\t",
    };

    /// <summary>Ports <c>print_json</c>.</summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIds">The columns.</param>
    /// <param name="statistics">Each column's statistics.</param>
    /// <param name="indent">The <c>-i</c> value, or <see langword="null"/>.</param>
    /// <param name="output">Standard output.</param>
    /// <exception cref="PythonException"><c>OverflowError</c> for an indent too large for an index.</exception>
    public static void Print(AgateTable table, IReadOnlyList<int> columnIds, IReadOnlyDictionary<int, IReadOnlyDictionary<string, object?>> statistics, BigInteger? indent, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        string? indentText = indent is BigInteger spaces ? IndentText(spaces) : null;
        List<object?> data = [.. CsvstatRows.Rows(table, columnIds, statistics)];
        StringBuilder text = new();
        Encode(data, indentText, 0, text);
        output.Write(text.ToString());
    }

    /// <summary><c>' ' * indent</c>: no spaces for a negative indent; past an index-sized integer, <c>OverflowError</c>.</summary>
    private static string IndentText(BigInteger spaces) =>
        spaces > int.MaxValue
            ? throw new PythonException("OverflowError", "cannot fit 'int' into an index-sized integer")
            : new string(' ', (int)BigInteger.Max(spaces, 0));

    private static void Encode(object? value, string? indent, int level, StringBuilder text)
    {
        if (value is IReadOnlyList<CsvstatFrequentValue> frequencies)
        {
            value = FrequencyObjects(frequencies);
        }

        if (value is List<object?> list)
        {
            EncodeContainer('[', ']', [.. list.Select(item => ((string?)null, item))], indent, level, text);
            return;
        }

        if (value is List<KeyValuePair<string, object?>> dictionary)
        {
            EncodeContainer('{', '}', [.. dictionary.Select(pair => ((string?)pair.Key, pair.Value))], indent, level, text);
            return;
        }

        text.Append(Scalar(value));
    }

    /// <summary><c>_rows</c>' frequent values as the list of <c>{"value": ..., "count": ...}</c> dictionaries it builds.</summary>
    private static List<object?> FrequencyObjects(IReadOnlyList<CsvstatFrequentValue> frequencies) =>
        [.. frequencies.Select(row => (object?)new List<KeyValuePair<string, object?>> { new("value", row.Value), new("count", row.Count) })];

    /// <summary>
    /// <c>_iterencode_list</c> and <c>_iterencode_dict</c>: empty as <c>[]</c> or <c>{}</c>; otherwise items joined by
    /// <c>, </c>, or with an indent by <c>,</c> and a newline indented one level deeper, closing on the outer level.
    /// </summary>
    private static void EncodeContainer(char open, char close, List<(string? Key, object? Value)> items, string? indent, int level, StringBuilder text)
    {
        if (items.Count == 0)
        {
            text.Append(open).Append(close);
            return;
        }

        string newline = NewLine(indent, level + 1);
        string separator = indent is null ? ", " : "," + newline;
        text.Append(open).Append(newline);
        for (int index = 0; index < items.Count; index++)
        {
            text.Append(index == 0 ? string.Empty : separator);
            EncodeItem(items[index], indent, level + 1, text);
        }

        text.Append(NewLine(indent, level)).Append(close);
    }

    /// <summary>One item: a dictionary's <c>"key": </c>, then the value.</summary>
    private static void EncodeItem((string? Key, object? Value) item, string? indent, int level, StringBuilder text)
    {
        if (item.Key is string key)
        {
            text.Append(EncodeString(key)).Append(": ");
        }

        Encode(item.Value, indent, level, text);
    }

    /// <summary>With an indent, a newline and <paramref name="level"/> indents; without one, nothing.</summary>
    private static string NewLine(string? indent, int level) =>
        indent is null ? string.Empty : "\n" + string.Concat(Enumerable.Repeat(indent, level));

    /// <summary>
    /// A scalar: <c>null</c>, <c>true</c>, <c>false</c>, an <c>int</c>, a string; and through <c>default_float_decimal</c>
    /// (<c>csvkit/cli.py</c> lines 464-477) a timedelta's <c>total_seconds()</c> and a decimal's <c>float()</c> (as
    /// <c>floatstr</c> writes a float), a date or datetime's <c>isoformat()</c>.
    /// </summary>
    private static string Scalar(object? value) => value switch
    {
        null => "null",
        bool flag => flag ? "true" : "false",
        int number => number.ToString(CultureInfo.InvariantCulture),
        string text => EncodeString(text),
        _ => DefaultFloatDecimal(value),
    };

    /// <summary><c>default_float_decimal</c>'s conversions of the values <c>json</c> cannot write itself.</summary>
    private static string DefaultFloatDecimal(object value) => value switch
    {
        PythonDecimal number => FloatText(PythonDecimalArithmetic.ToFloat(number)),
        PythonTimeDelta timeDelta => FloatText(PythonTimeDeltaArithmetic.TotalSeconds(timeDelta)),
        PythonDateTime dateTime => EncodeString(dateTime.IsoFormat()),
        _ => EncodeString(((PythonDate)value).IsoFormat()),
    };

    /// <summary><c>floatstr</c>: <c>NaN</c>, <c>Infinity</c>, <c>-Infinity</c>, or <c>repr(float)</c>.</summary>
    private static string FloatText(double value) => value switch
    {
        double.PositiveInfinity => "Infinity",
        double.NegativeInfinity => "-Infinity",
        _ when double.IsNaN(value) => "NaN",
        _ => PythonFloatFormat.Repr(value),
    };

    /// <summary>
    /// <c>py_encode_basestring</c> (<c>ensure_ascii=False</c>): in double quotes, with <c>\\</c>, <c>\"</c>, <c>\b</c>,
    /// <c>\f</c>, <c>\n</c>, <c>\r</c>, <c>\t</c> and any other character below U+0020 as <c>\u00XX</c>.
    /// </summary>
    private static string EncodeString(string value)
    {
        StringBuilder text = new("\"");
        foreach (char character in value)
        {
            text.Append(EncodeCharacter(character));
        }

        return text.Append('"').ToString();
    }

    private static string EncodeCharacter(char character)
    {
        if (Escapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        return character < ' ' ? string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}") : character.ToString();
    }
}

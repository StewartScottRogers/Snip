using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvjson.Values;

namespace Snip.Csvkit.Csvjson.Json;

/// <summary>
/// CPython 3.14's <c>json.dump(obj, fp, ensure_ascii=False, indent=...)</c> (<c>Lib/json/encoder.py</c>,
/// <c>_make_iterencode</c>, which <c>dump</c> uses since it is not one-shot): separators <c>", "</c> and
/// <c>": "</c>, or <c>","</c> and <c>": "</c> with an indent; floats as <c>repr</c> with <c>NaN</c>,
/// <c>Infinity</c> and <c>-Infinity</c>; strings with only <c>"</c>, <c>\</c> and control characters escaped.
/// Text is written as it is produced, so what came before a value <c>dump</c> cannot write stays written.
/// </summary>
/// <param name="output">Where the text goes (<c>fp</c>).</param>
/// <param name="indent">The <c>indent</c>: <see langword="null"/> for none, else the number of spaces (0 or less: newlines only).</param>
internal sealed class PythonJsonEncoder(TextWriter output, BigInteger? indent)
{
    private static readonly Dictionary<char, string> ShortEscapes = new()
    {
        ['\\'] = @"\\",
        ['"'] = "\\\"",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
    };

    private readonly string? indentText = IndentText(indent);

    /// <summary>Writes <paramref name="value"/> (<c>_iterencode(o, 0)</c>).</summary>
    /// <param name="value">The value.</param>
    /// <exception cref="PythonException"><c>TypeError: ... is not JSON serializable</c> for a value <c>default</c> refuses.</exception>
    public void Dump(object? value) => Encode(value, 0);

    /// <summary><c>' ' * indent</c>, refusing what Python cannot allocate.</summary>
    private static string? IndentText(BigInteger? indent)
    {
        if (indent is not BigInteger count)
        {
            return null;
        }

        if (count > long.MaxValue)
        {
            throw new PythonException("OverflowError", "cannot fit 'int' into an index-sized integer");
        }

        return count > Array.MaxLength ? throw new PythonException("MemoryError", string.Empty) : new string(' ', (int)BigInteger.Max(count, 0));
    }

    /// <summary><c>py_encode_basestring</c>: the string in double quotes, escaping <c>"</c>, <c>\</c> and characters below U+0020.</summary>
    private static string EncodeString(string text)
    {
        StringBuilder builder = new(text.Length + 2);
        builder.Append('"');
        foreach (char character in text)
        {
            builder.Append(EscapeCharacter(character));
        }

        return builder.Append('"').ToString();
    }

    /// <summary>One character as <c>py_encode_basestring</c> writes it: an escape from <c>ESCAPE_DCT</c>, or itself.</summary>
    private static string EscapeCharacter(char character)
    {
        if (ShortEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        return character < ' ' ? string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}") : character.ToString();
    }


    /// <summary><c>floatstr</c> with <c>allow_nan=True</c>.</summary>
    private static string FloatText(double number) =>
        double.IsNaN(number) ? "NaN" : double.IsPositiveInfinity(number) ? "Infinity" : double.IsNegativeInfinity(number) ? "-Infinity" : PythonFloat.Repr(number);

    /// <summary>A dict key as <c>_iterencode_dict</c> turns it into text: a string as it is, a float as <c>floatstr</c>, <c>None</c> as <c>null</c>.</summary>
    private static string KeyText(object? key) => key switch
    {
        string text => text,
        double number => FloatText(number),
        _ => "null",
    };

    /// <summary>The text of a value written in one piece (a string, <c>None</c>, a bool, an int or a float), or <see langword="null"/>.</summary>
    private static string? ScalarText(object? value) => value switch
    {
        string text => EncodeString(text),
        null => "null",
        bool flag => flag ? "true" : "false",
        _ => NumberText(value),
    };

    /// <summary>An int as <c>int.__repr__</c>, a float as <c>floatstr</c>, or <see langword="null"/> for anything else.</summary>
    private static string? NumberText(object value) => value switch
    {
        BigInteger number => number.ToString(CultureInfo.InvariantCulture),
        double number => FloatText(number),
        _ => null,
    };

    private void Encode(object? value, int level)
    {
        string? scalar = ScalarText(value);
        if (scalar is not null)
        {
            output.Write(scalar);
            return;
        }

        switch (value)
        {
            case List<object?> list:
                EncodeList(list, level);
                break;
            case PythonDict dict:
                EncodeDict(dict, level);
                break;
            default:
                Encode(Default(value!), level);
                break;
        }
    }

    /// <summary>
    /// csvkit's <c>default_str_decimal</c> (csvkit/cli.py lines 464-469), the <c>default</c> csvjson passes: a date or
    /// datetime as its <c>isoformat()</c>, a <c>Decimal</c> as its <c>str()</c>, and <c>TypeError</c> for the one
    /// other value a row can hold, a timedelta. (agate's <c>to_json</c> passes no <c>default</c>, but its values are
    /// already <c>jsonify</c>-ed, so none reaches here.)
    /// </summary>
    private static string Default(object value) => value switch
    {
        PythonDate date => date.IsoFormat(),
        PythonDateTime dateTime => dateTime.IsoFormat(),
        PythonDecimal number => number.ToString(),
        _ => throw new PythonException("TypeError", $"{PythonValues.ReprTimeDelta((PythonTimeDelta)value)} is not JSON serializable"),
    };

    private (string? NewlineIndent, string Separator) Layout(int level) => indentText is null
        ? (null, ", ")
        : ("\n" + string.Concat(Enumerable.Repeat(indentText, level)), ",\n" + string.Concat(Enumerable.Repeat(indentText, level)));

    private void EncodeList(List<object?> list, int level)
    {
        if (list.Count == 0)
        {
            output.Write("[]");
            return;
        }

        output.Write('[');
        (string? newlineIndent, string separator) = Layout(level + 1);
        for (int index = 0; index < list.Count; index++)
        {
            output.Write(index == 0 ? newlineIndent : separator);
            Encode(list[index], level + 1);
        }

        WriteClose(']', level);
    }

    private void EncodeDict(PythonDict dict, int level)
    {
        if (dict.Count == 0)
        {
            output.Write("{}");
            return;
        }

        output.Write('{');
        (string? newlineIndent, string separator) = Layout(level + 1);
        bool first = true;
        foreach (KeyValuePair<object?, object?> item in dict.Items)
        {
            output.Write(first ? newlineIndent : separator);
            first = false;
            output.Write(EncodeString(KeyText(item.Key)));
            output.Write(": ");
            Encode(item.Value, level + 1);
        }

        WriteClose('}', level);
    }

    private void WriteClose(char close, int level)
    {
        if (indentText is not null)
        {
            output.Write("\n" + string.Concat(Enumerable.Repeat(indentText, level)));
        }

        output.Write(close);
    }
}

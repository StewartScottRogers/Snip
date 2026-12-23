using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Json;

/// <summary>
/// CPython 3.14's <c>json.dump</c> and <c>json.dumps</c> (<c>Lib/json/encoder.py</c>, <c>_make_iterencode</c>): separators
/// <c>", "</c> and <c>": "</c>, or <c>","</c> and <c>": "</c> with an indent; floats as <c>repr</c> with <c>NaN</c>,
/// <c>Infinity</c> and <c>-Infinity</c>; strings with <c>"</c>, <c>\</c> and control characters escaped, and with
/// <c>ensure_ascii</c> everything outside space to tilde. Text is written as it is produced, so what came before a value
/// <c>dump</c> cannot write stays written.
/// </summary>
/// <param name="output">Where the text goes (<c>fp</c>).</param>
/// <param name="indent">The <c>indent</c>: <see langword="null"/> for none, else the number of spaces (0 or less: newlines only).</param>
/// <param name="ensureAscii">The <c>ensure_ascii</c>: whether characters outside ASCII are written as <c>\uXXXX</c>.</param>
/// <param name="defaultValue">The <c>default</c>, which turns a value <c>json</c> cannot write into one it can; <see langword="null"/> for none, which refuses it.</param>
public sealed class PythonJsonEncoder(TextWriter output, BigInteger? indent, bool ensureAscii, Func<object, object?>? defaultValue)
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

    /// <summary><c>json.dumps(value)</c> with its defaults: no indent, <c>ensure_ascii=True</c> and no <c>default</c>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The JSON text.</returns>
    /// <exception cref="PythonException"><c>TypeError: Object of type ... is not JSON serializable</c>.</exception>
    public static string Dumps(object? value)
    {
        using StringWriter text = new();
        new PythonJsonEncoder(text, indent: null, ensureAscii: true, defaultValue: null).Dump(value);
        return text.ToString();
    }

    /// <summary>Writes <paramref name="value"/> (<c>_iterencode(o, 0)</c>).</summary>
    /// <param name="value">The value.</param>
    /// <exception cref="PythonException"><c>TypeError</c> for a value <c>json</c> cannot write and <c>default</c> refuses.</exception>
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

    /// <summary><c>py_encode_basestring</c>, or <c>py_encode_basestring_ascii</c> with <c>ensure_ascii</c>: the string in double quotes, escaped.</summary>
    private string EncodeString(string text)
    {
        StringBuilder builder = new(text.Length + 2);
        builder.Append('"');
        foreach (char character in text)
        {
            builder.Append(EscapeCharacter(character));
        }

        return builder.Append('"').ToString();
    }

    /// <summary>One character as an escape from <c>ESCAPE_DCT</c>, as <c>\uXXXX</c>, or as itself.</summary>
    private string EscapeCharacter(char character)
    {
        if (ShortEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        return character < ' ' || (ensureAscii && character > '~') ? string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}") : character.ToString();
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
    private string? ScalarText(object? value) => value switch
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

    /// <summary><c>_default(o)</c>: the caller's <c>default</c>, or <c>JSONEncoder.default</c>, which refuses every value.</summary>
    private object? Default(object value) => defaultValue is null
        ? throw new PythonException("TypeError", $"Object of type {PythonTypeNames.ClassName(value)} is not JSON serializable")
        : defaultValue(value);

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

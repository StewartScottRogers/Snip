using System.Globalization;
using System.Numerics;
using System.Text;

namespace Snip.Csvkit.In2csv.Json;

/// <summary>
/// CPython 3.14's <c>json.dumps(value)</c> with its defaults (<c>Lib/json/encoder.py</c>): <c>ensure_ascii=True</c>,
/// separators <c>', '</c> and <c>': '</c>, <c>NaN</c> and <c>Infinity</c> allowed, keys in their order.
/// </summary>
internal static class PythonJsonEncoder
{
    /// <summary><c>json.dumps(value)</c> of a decoded JSON value (floats, not decimals).</summary>
    /// <param name="value">The value.</param>
    /// <returns>The JSON text.</returns>
    public static string Dumps(object? value) => value switch
    {
        null => "null",
        bool flag => flag ? "true" : "false",
        BigInteger number => number.ToString(CultureInfo.InvariantCulture),
        double number => FloatText(number),
        string text => EncodeString(text),
        PythonJsonObject dictionary => "{" + string.Join(", ", dictionary.Keys.Select(key => EncodeString(key) + ": " + Dumps(dictionary.Get(key)))) + "}",
        _ => "[" + string.Join(", ", ((IEnumerable<object?>)value).Select(Dumps)) + "]",
    };

    /// <summary><c>floatstr</c> (encoder.py): <c>NaN</c>, <c>Infinity</c>, <c>-Infinity</c>, else <c>float.__repr__</c>.</summary>
    private static string FloatText(double number)
    {
        if (double.IsNaN(number))
        {
            return "NaN";
        }

        if (double.IsInfinity(number))
        {
            return number > 0 ? "Infinity" : "-Infinity";
        }

        return PythonFloatRepr.Repr(number);
    }

    private static readonly Dictionary<char, string> Escapes = new()
    {
        ['\\'] = "\\\\",
        ['"'] = "\\\"",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
    };

    private static string AsciiOrEscaped(char character) =>
        character is >= ' ' and <= '~' ? character.ToString() : string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}");

    /// <summary><c>py_encode_basestring_ascii</c> (encoder.py): every character outside space to tilde escaped.</summary>
    private static string EncodeString(string text)
    {
        StringBuilder builder = new("\"");
        foreach (char character in text)
        {
            builder.Append(Escapes.TryGetValue(character, out string? escape) ? escape : AsciiOrEscaped(character));
        }

        return builder.Append('"').ToString();
    }
}

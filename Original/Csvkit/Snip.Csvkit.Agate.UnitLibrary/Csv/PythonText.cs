using System.Globalization;
using System.Text;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Csv;

/// <summary>CPython's <c>str()</c> of a field the writer is given, and <c>repr()</c> of a string in a message.</summary>
internal static class PythonText
{
    private static readonly HashSet<Type> NumberTypes =
    [
        typeof(bool), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(System.Numerics.BigInteger),
        typeof(PythonDecimal),
    ];

    private static readonly Dictionary<char, string> NamedEscapes = new()
    {
        ['\\'] = @"\\",
        ['\t'] = @"\t",
        ['\n'] = @"\n",
        ['\r'] = @"\r",
    };

    /// <summary>Gets a value indicating whether <paramref name="value"/> is a Python number (<c>PyNumber_Check</c>): a bool, integer, float or <c>Decimal</c>.</summary>
    /// <param name="value">The field.</param>
    /// <returns>True for a number.</returns>
    public static bool IsNumber(object? value) => value is not null && NumberTypes.Contains(value.GetType());

    /// <summary>Converts a field that is neither a string nor None as <c>str(value)</c> does.</summary>
    /// <param name="value">The field.</param>
    /// <returns>Python's text for the field.</returns>
    public static string Str(object value) => value switch
    {
        bool flag => flag ? "True" : "False",
        double number => PythonFloat.Repr(number),
        float number => PythonFloat.Repr(number),
        _ => OtherStr(value),
    };

    /// <summary>
    /// Quotes <paramref name="text"/> as <c>repr(str)</c> does: in single quotes unless it holds a single
    /// quote and no double quote, with backslashes, the chosen quote, tab, newline, carriage return and
    /// other control characters escaped.
    /// </summary>
    /// <param name="text">The text to quote.</param>
    /// <returns>Python's representation of the text.</returns>
    public static string Repr(string text)
    {
        char quote = text.Contains('\'', StringComparison.Ordinal) && !text.Contains('"', StringComparison.Ordinal) ? '"' : '\'';
        StringBuilder builder = new(text.Length + 2);
        builder.Append(quote);
        foreach (char character in text)
        {
            builder.Append(Escape(character, quote));
        }

        return builder.Append(quote).ToString();
    }

    private static string OtherStr(object value) =>
        value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : value.ToString() ?? string.Empty;

    private static string Escape(char character, char quote)
    {
        if (NamedEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        if (character == quote)
        {
            return "\\" + quote;
        }

        return char.IsControl(character) && character < '\u0080'
            ? string.Create(CultureInfo.InvariantCulture, $"\\x{(int)character:x2}")
            : character.ToString();
    }
}

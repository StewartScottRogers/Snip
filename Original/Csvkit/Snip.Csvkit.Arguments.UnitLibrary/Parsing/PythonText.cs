using System.Globalization;
using System.Numerics;
using System.Text;

namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// The pieces of Python's string behaviour argparse's messages rely on: <c>str()</c>,
/// <c>repr()</c>, <c>int()</c>, <c>str.strip()</c> and <c>%</c>-formatting with a mapping.
/// </summary>
internal static class PythonText
{
    private static readonly Dictionary<int, string> SimpleEscapes = new()
    {
        ['\\'] = "\\\\",
        ['\t'] = "\\t",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
    };

    /// <summary>Python's <c>str.isspace</c> for one character.</summary>
    internal static bool IsSpace(char character) =>
        char.IsWhiteSpace(character) || character is >= '\u001c' and <= '\u001f';

    /// <summary>Python's <c>str.strip()</c> with no argument.</summary>
    internal static string Strip(string text)
    {
        int start = 0;
        int end = text.Length;
        while (start < end && IsSpace(text[start]))
        {
            start++;
        }

        while (end > start && IsSpace(text[end - 1]))
        {
            end--;
        }

        return text[start..end];
    }

    /// <summary>
    /// Python's <c>int(text)</c>: surrounding whitespace, an optional sign, and decimal digits
    /// that single underscores may separate.
    /// </summary>
    internal static bool TryParseInt(string text, out BigInteger value)
    {
        string digits = WithoutSign(Strip(text), out bool negative);
        value = BigInteger.Zero;
        if (!IsDigitRun(digits))
        {
            return false;
        }

        value = Accumulate(digits, negative);
        return true;
    }

    private static string WithoutSign(string body, out bool negative)
    {
        negative = body.StartsWith('-');
        return negative || body.StartsWith('+') ? body[1..] : body;
    }

    private static BigInteger Accumulate(string digits, bool negative)
    {
        BigInteger value = BigInteger.Zero;
        foreach (char character in digits.Where(character => character != '_'))
        {
            value = (value * 10) + (int)char.GetNumericValue(character);
        }

        return negative ? -value : value;
    }

    /// <summary>Python's <c>str(value)</c> for the values a parsed argument holds.</summary>
    internal static string Str(object? value) => value switch
    {
        null => "None",
        string text => text,
        _ => StrOfOther(value),
    };

    private static string StrOfOther(object value) => value switch
    {
        bool flag => flag ? "True" : "False",
        IEnumerable<object?> items => "[" + string.Join(", ", items.Select(ReprValue)) + "]",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
    };

    /// <summary>Python's <c>separator.join(map(str, values))</c>.</summary>
    internal static string JoinStr(string separator, IEnumerable<object> values)
    {
        StringBuilder builder = new();
        string before = string.Empty;
        foreach (object value in values)
        {
            builder.Append(before).Append(Str(value));
            before = separator;
        }

        return builder.ToString();
    }

    /// <summary>Python's <c>repr(text)</c> for a string: quoted, with escapes.</summary>
    internal static string Repr(string text)
    {
        char quote = text.Contains('\'') && !text.Contains('"') ? '"' : '\'';
        StringBuilder builder = new();
        builder.Append(quote);
        int index = 0;
        while (index < text.Length)
        {
            if (char.IsSurrogatePair(text, index))
            {
                AppendRepr(builder, new Rune(text[index], text[index + 1]), quote);
                index += 2;
            }
            else
            {
                AppendReprOfChar(builder, text[index], quote);
                index++;
            }
        }

        builder.Append(quote);
        return builder.ToString();
    }

    /// <summary>
    /// Python's <c>template % mapping</c> for <c>%(name)s</c> and <c>%%</c>, the only
    /// conversions argparse's own texts use.
    /// </summary>
    internal static string PercentFormat(string template, Func<string, string> lookUp)
    {
        StringBuilder builder = new();
        int index = 0;
        while (index < template.Length)
        {
            char character = template[index];
            if (character != '%')
            {
                builder.Append(character);
                index++;
                continue;
            }

            index = AppendConversion(builder, template, index + 1, lookUp);
        }

        return builder.ToString();
    }

    private static int AppendConversion(StringBuilder builder, string template, int index, Func<string, string> lookUp)
    {
        if (template.AsSpan(index).StartsWith("%"))
        {
            builder.Append('%');
            return index + 1;
        }

        int close = template.AsSpan(index).StartsWith("(") ? template.IndexOf(')', index) : -1;
        if (close < 0 || !template.AsSpan(close + 1).StartsWith("s"))
        {
            throw new FormatException($"Unsupported format conversion at index {index - 1} of '{template}'.");
        }

        builder.Append(lookUp(template[(index + 1)..close]));
        return close + 2;
    }

    private static string ReprValue(object? value) => value is string text ? Repr(text) : Str(value);

    private static bool IsDigitRun(string body)
    {
        if (body.Length == 0 || body[0] == '_' || body[^1] == '_' || body.Contains("__", StringComparison.Ordinal))
        {
            return false;
        }

        return body.All(character => character == '_' || char.IsDigit(character));
    }

    private static void AppendReprOfChar(StringBuilder builder, char character, char quote)
    {
        if (char.IsSurrogate(character))
        {
            builder.Append(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}");
            return;
        }

        AppendRepr(builder, new Rune(character), quote);
    }

    private static void AppendRepr(StringBuilder builder, Rune rune, char quote)
    {
        int value = rune.Value;
        string? escaped = value == quote ? "\\" + quote : SimpleEscapes.GetValueOrDefault(value);
        builder.Append(escaped ?? (IsPrintable(rune) ? rune.ToString() : NumericEscape(value)));
    }

    private static string NumericEscape(int value) => value switch
    {
        < 0x100 => string.Create(CultureInfo.InvariantCulture, $"\\x{value:x2}"),
        < 0x10000 => string.Create(CultureInfo.InvariantCulture, $"\\u{value:x4}"),
        _ => string.Create(CultureInfo.InvariantCulture, $"\\U{value:x8}"),
    };

    private static bool IsPrintable(Rune rune) => rune.Value == ' ' || Rune.GetUnicodeCategory(rune) is not (
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse
        or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator
        or UnicodeCategory.ParagraphSeparator or UnicodeCategory.SpaceSeparator);
}

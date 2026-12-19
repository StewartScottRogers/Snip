using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.In2csv.Json;

/// <summary>
/// CPython 3.14's <c>json.loads(s, object_pairs_hook=OrderedDict)</c> (<c>Lib/json/__init__.py</c> and
/// <c>Lib/json/decoder.py</c>) over the C scanner CPython runs (<c>Modules/_json.c</c>: <c>scanstring_unicode</c>,
/// <c>_parse_object_unicode</c>, <c>_parse_array_unicode</c>, <c>_match_number_unicode</c>,
/// <c>scan_once_unicode</c>), with its <c>JSONDecodeError</c> messages and positions counted in code points.
/// </summary>
internal sealed class PythonJsonDecoder
{
    /// <summary>The nesting at which the scanner stops with <c>RecursionError</c>, standing for CPython's recursion limit.</summary>
    public const int MaximumDepth = 1000;

    private const int MaximumIntegerDigits = 4300;
    private const string DecodeErrorType = "json.decoder.JSONDecodeError";

    private readonly int[] text;
    private readonly bool floatsAsDecimals;
    private int depth;

    private PythonJsonDecoder(string document, bool floatsAsDecimals)
    {
        text = CodePoints(document);
        this.floatsAsDecimals = floatsAsDecimals;
    }

    /// <summary>
    /// <c>json.loads(document)</c>: a JSON object is a <see cref="PythonJsonObject"/>, an array a list, a string a
    /// <see cref="string"/>, an integer a <see cref="BigInteger"/>, a real number a <see cref="PythonDecimal"/>
    /// (<c>parse_float=Decimal</c>) or a <see cref="double"/>, <c>NaN</c> and <c>Infinity</c> a <see cref="double"/>.
    /// </summary>
    /// <param name="document">The JSON text.</param>
    /// <param name="floatsAsDecimals">Whether real numbers are read as <c>Decimal</c> (agate's <c>from_json</c>) rather than <c>float</c>.</param>
    /// <returns>The value.</returns>
    /// <exception cref="PythonException"><c>json.decoder.JSONDecodeError</c>, <c>RecursionError</c> or <c>ValueError</c> (too many integer digits).</exception>
    public static object? Loads(string document, bool floatsAsDecimals)
    {
        ArgumentNullException.ThrowIfNull(document);
        PythonJsonDecoder decoder = new(document, floatsAsDecimals);
        if (document.StartsWith('\uFEFF'))
        {
            throw decoder.Error("Unexpected UTF-8 BOM (decode using utf-8-sig)", 0);
        }

        return decoder.Decode();
    }

    /// <summary><c>JSONDecoder.decode</c> (decoder.py lines 340-349) and <c>raw_decode</c> (lines 351-364).</summary>
    private object? Decode()
    {
        int index = SkipWhitespace(0);
        object? value;
        try
        {
            value = ScanOnce(index, out index);
        }
        catch (JsonStopIteration stop)
        {
            throw Error("Expecting value", stop.Index);
        }

        index = SkipWhitespace(index);
        return index != text.Length ? throw Error("Extra data", index) : value;
    }

    /// <summary><c>scan_once_unicode</c>: one JSON term at <paramref name="index"/>.</summary>
    private object? ScanOnce(int index, out int next)
    {
        if (index >= text.Length)
        {
            throw new JsonStopIteration(index);
        }

        switch (text[index])
        {
            case '"':
                return ScanString(index + 1, out next);
            case '{':
                return Nested(" while decoding a JSON object from a unicode string", () => ParseObject(index + 1), out next);
            case '[':
                return Nested(" while decoding a JSON array from a unicode string", () => ParseArray(index + 1), out next);
        }

        return ScanLiteral(index, out next);
    }

    private object? ScanLiteral(int index, out int next)
    {
        foreach ((string literal, object? value) in Literals)
        {
            if (Matches(index, literal))
            {
                next = index + literal.Length;
                return value;
            }
        }

        return MatchNumber(index, out next);
    }

    private static readonly (string Literal, object? Value)[] Literals =
    [
        ("null", null), ("true", true), ("false", false),
        ("NaN", double.NaN), ("Infinity", double.PositiveInfinity), ("-Infinity", double.NegativeInfinity),
    ];

    private bool Matches(int index, string literal)
    {
        if (index + literal.Length > text.Length)
        {
            return false;
        }

        for (int offset = 0; offset < literal.Length; offset++)
        {
            if (text[index + offset] != literal[offset])
            {
                return false;
            }
        }

        return true;
    }

    private object? Nested(string where, Func<(object? Value, int End)> parse, out int next)
    {
        if (depth >= MaximumDepth)
        {
            throw new PythonException("RecursionError", "maximum recursion depth exceeded" + where);
        }

        depth++;
        (object? value, int end) = parse();
        depth--;
        next = end;
        return value;
    }

    /// <summary><c>_parse_object_unicode</c> with an <c>object_pairs_hook</c>: the members as an ordered dictionary.</summary>
    private (object? Value, int End) ParseObject(int index)
    {
        PythonJsonObject result = new();
        index = SkipWhitespace(index);
        while (!IsAt(index, '}'))
        {
            string key = ScanKey(index, out index);
            object? value = ScanOnce(SkipWhitespace(index + 1), out index);
            result.Set(key, value);
            index = SkipWhitespace(index);
            if (IsAt(index, '}'))
            {
                break;
            }

            index = AfterComma(index, '}', "object");
        }

        return (result, index + 1);
    }

    /// <summary>A member's key and the whitespace and <c>:</c> after it, leaving <paramref name="next"/> at the colon.</summary>
    private string ScanKey(int index, out int next)
    {
        if (!IsAt(index, '"'))
        {
            throw Error("Expecting property name enclosed in double quotes", index);
        }

        string key = ScanString(index + 1, out index);
        next = SkipWhitespace(index);
        return IsAt(next, ':') ? key : throw Error("Expecting ':' delimiter", next);
    }

    /// <summary><c>_parse_array_unicode</c>: the elements as a list.</summary>
    private (object? Value, int End) ParseArray(int index)
    {
        List<object?> values = [];
        index = SkipWhitespace(index);
        while (!IsAt(index, ']'))
        {
            values.Add(ScanOnce(index, out index));
            index = SkipWhitespace(index);
            if (IsAt(index, ']'))
            {
                break;
            }

            index = AfterComma(index, ']', "array");
        }

        return (values, index + 1);
    }

    /// <summary>The <c>,</c> delimiter between members or elements, the whitespace after it, and the trailing comma check.</summary>
    private int AfterComma(int index, char closing, string container)
    {
        if (!IsAt(index, ','))
        {
            throw Error("Expecting ',' delimiter", index);
        }

        int next = SkipWhitespace(index + 1);
        return IsAt(next, closing) ? throw Error($"Illegal trailing comma before end of {container}", index) : next;
    }

    /// <summary>Whether <paramref name="character"/> is at <paramref name="index"/>, which may be past the end.</summary>
    private bool IsAt(int index, char character) => index < text.Length && text[index] == character;

    /// <summary><c>scanstring_unicode</c>: the string whose opening quote is just before <paramref name="end"/>.</summary>
    private string ScanString(int end, out int next)
    {
        int begin = end - 1;
        StringBuilder builder = new();
        while (true)
        {
            int position = ChunkEnd(end, begin);
            AppendCodePoints(builder, end, position);
            if (text[position] == '"')
            {
                next = position + 1;
                return builder.ToString();
            }

            end = ScanEscape(builder, position + 1, begin);
        }
    }

    /// <summary>The next quote or backslash from <paramref name="position"/>, refusing a control character or the end of the text before it.</summary>
    private int ChunkEnd(int position, int begin)
    {
        while (position < text.Length && text[position] != '"' && text[position] != '\\')
        {
            if (text[position] <= 0x1F)
            {
                throw Error("Invalid control character at", position);
            }

            position++;
        }

        return position < text.Length ? position : throw Error("Unterminated string starting at", begin);
    }

    /// <summary>One escape after its backslash: a named one, or <c>\uXXXX</c>.</summary>
    private int ScanEscape(StringBuilder builder, int position, int begin)
    {
        if (position == text.Length)
        {
            throw Error("Unterminated string starting at", begin);
        }

        if (text[position] == 'u')
        {
            return ScanUnicodeEscape(builder, position);
        }

        builder.Append(NamedEscapes.TryGetValue(text[position], out char unescaped) ? unescaped : throw Error("Invalid \\escape", position - 1));
        return position + 1;
    }

    private static readonly Dictionary<int, char> NamedEscapes = new()
    {
        ['"'] = '"',
        ['\\'] = '\\',
        ['/'] = '/',
        ['b'] = '\b',
        ['f'] = '\f',
        ['n'] = '\n',
        ['r'] = '\r',
        ['t'] = '\t',
    };

    /// <summary><c>\uXXXX</c> at the <c>u</c> in <paramref name="position"/>, with a following <c>\uXXXX</c> low surrogate joined to a high one.</summary>
    private int ScanUnicodeEscape(StringBuilder builder, int position)
    {
        int end = position + 5;
        if (end >= text.Length)
        {
            throw Error("Invalid \\uXXXX escape", position);
        }

        int code = HexValue(position + 1, end);
        int low = IsHighSurrogate(code) && FollowsWithEscapeU(end) ? HexValue(end + 2, end + 6) : 0;
        if (low is >= 0xDC00 and <= 0xDFFF)
        {
            builder.Append(char.ConvertFromUtf32(0x10000 + ((code - 0xD800) << 10) + (low - 0xDC00)));
            return end + 6;
        }

        builder.Append((char)code);
        return end;
    }

    private static bool IsHighSurrogate(int code) => code is >= 0xD800 and <= 0xDBFF;

    /// <summary>The C scanner's look for a second escape: <c>end + 6 &lt; len</c>, then <c>\</c> and <c>u</c>.</summary>
    private bool FollowsWithEscapeU(int end) => end + 6 < text.Length && text[end] == '\\' && text[end + 1] == 'u';

    /// <summary>Four hexadecimal digits from <paramref name="start"/> to <paramref name="end"/>; a bad one is reported at <c>end - 5</c>.</summary>
    private int HexValue(int start, int end)
    {
        int value = 0;
        for (int index = start; index < end; index++)
        {
            int digit = text[index] < 0x80 ? HexDigits.IndexOf((char)text[index], StringComparison.Ordinal) : -1;
            if (digit < 0)
            {
                throw Error("Invalid \\uXXXX escape", end - 5);
            }

            value = (value << 4) | (digit < 16 ? digit : digit - 6);
        }

        return value;
    }

    private const string HexDigits = "0123456789abcdefABCDEF";

    /// <summary><c>_match_number_unicode</c>: an integer, or a real number when it has a fraction or an exponent.</summary>
    private object MatchNumber(int start, out int next)
    {
        int index = start;
        if (text[index] == '-' && ++index >= text.Length)
        {
            throw new JsonStopIteration(start);
        }

        index = IntegerDigitsEnd(index, start);
        int fractionEnd = FractionEnd(index);
        int exponentEnd = ExponentEnd(fractionEnd);
        next = exponentEnd;
        string number = FromCodePoints(start, exponentEnd);
        return exponentEnd != index ? RealNumber(number) : IntegerNumber(number);
    }

    private int IntegerDigitsEnd(int index, int start)
    {
        if (text[index] is >= '1' and <= '9')
        {
            return DigitsEnd(index + 1);
        }

        return text[index] == '0' ? index + 1 : throw new JsonStopIteration(start);
    }

    /// <summary>A <c>.</c> followed by a digit, then every digit; otherwise <paramref name="index"/> itself.</summary>
    private int FractionEnd(int index) =>
        index < text.Length - 1 && text[index] == '.' && IsDigit(text[index + 1]) ? DigitsEnd(index + 2) : index;

    /// <summary>The exponent's end, or <paramref name="index"/> itself when no digit follows the <c>e</c> (the C scanner backtracks).</summary>
    private int ExponentEnd(int index)
    {
        if (index >= text.Length - 1 || (text[index] | 0x20) != 'e')
        {
            return index;
        }

        int position = DigitsEnd(AfterExponentSign(index + 1));
        return IsDigit(text[position - 1]) ? position : index;
    }

    /// <summary>Past a <c>-</c> or <c>+</c> at <paramref name="position"/>, unless it is the last character.</summary>
    private int AfterExponentSign(int position)
    {
        bool signed = position < text.Length - 1 && (IsAt(position, '-') || IsAt(position, '+'));
        return signed ? position + 1 : position;
    }

    private int DigitsEnd(int index)
    {
        while (index < text.Length && IsDigit(text[index]))
        {
            index++;
        }

        return index;
    }

    private static bool IsDigit(int character) => character is >= '0' and <= '9';

    private object RealNumber(string number) =>
        floatsAsDecimals ? PythonDecimal.Parse(number) : double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);

    /// <summary><c>int(number)</c>, refused past CPython's 4300-digit limit for converting a string to an integer.</summary>
    private static BigInteger IntegerNumber(string number)
    {
        int digits = number.TrimStart('-').Length;
        return digits > MaximumIntegerDigits
            ? throw new PythonException("ValueError", string.Create(CultureInfo.InvariantCulture, $"Exceeds the limit ({MaximumIntegerDigits} digits) for integer string conversion: value has {digits} digits; use sys.set_int_max_str_digits() to increase the limit"))
            : BigInteger.Parse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }

    private int SkipWhitespace(int index)
    {
        while (index < text.Length && text[index] is ' ' or '\t' or '\n' or '\r')
        {
            index++;
        }

        return index;
    }

    private void AppendCodePoints(StringBuilder builder, int start, int end)
    {
        for (int index = start; index < end; index++)
        {
            AppendCodePoint(builder, text[index]);
        }
    }

    private string FromCodePoints(int start, int end)
    {
        StringBuilder builder = new();
        AppendCodePoints(builder, start, end);
        return builder.ToString();
    }

    private static void AppendCodePoint(StringBuilder builder, int codePoint)
    {
        if (codePoint > 0xFFFF)
        {
            builder.Append(char.ConvertFromUtf32(codePoint));
            return;
        }

        builder.Append((char)codePoint);
    }

    /// <summary>The document's code points, as Python's <c>str</c> indexes them; a lone surrogate stays one code point.</summary>
    private static int[] CodePoints(string document)
    {
        List<int> codePoints = new(document.Length);
        for (int index = 0; index < document.Length; index++)
        {
            if (char.IsHighSurrogate(document[index]) && index + 1 < document.Length && char.IsLowSurrogate(document[index + 1]))
            {
                codePoints.Add(char.ConvertToUtf32(document[index], document[index + 1]));
                index++;
                continue;
            }

            codePoints.Add(document[index]);
        }

        return [.. codePoints];
    }

    /// <summary><c>JSONDecodeError(msg, doc, pos)</c> (decoder.py lines 31-40): the message with its line, column and character.</summary>
    private PythonException Error(string message, int position)
    {
        int line = 1;
        int lastNewline = -1;
        for (int index = 0; index < position; index++)
        {
            if (text[index] == '\n')
            {
                line++;
                lastNewline = index;
            }
        }

        return new PythonException(DecodeErrorType, string.Create(CultureInfo.InvariantCulture, $"{message}: line {line} column {position - lastNewline} (char {position})"));
    }

    /// <summary>The scanner's <c>StopIteration(idx)</c>: no JSON term starts at <see cref="Index"/>.</summary>
    private sealed class JsonStopIteration(int index) : Exception
    {
        public int Index { get; } = index;
    }
}

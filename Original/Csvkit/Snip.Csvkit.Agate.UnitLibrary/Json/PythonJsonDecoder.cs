using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Json;

/// <summary>
/// CPython 3.14's <c>json.loads</c>, which csvjson's <c>--geometry</c> and in2csv's JSON and GeoJSON input go through:
/// <c>loads</c> and <c>JSONDecoder.decode</c> (<c>Lib/json/__init__.py</c>, <c>Lib/json/decoder.py</c>) over the C scanner
/// (<c>Modules/_json.c</c>: <c>scan_once_unicode</c>, <c>scanstring_unicode</c>, <c>_parse_object_unicode</c>,
/// <c>_parse_array_unicode</c>, <c>_match_number_unicode</c>), with its messages and code point positions.
/// </summary>
public sealed class PythonJsonDecoder
{
    /// <summary>The nesting past which the scanner raises <c>RecursionError</c>, standing for CPython's stack limit.</summary>
    public const int MaximumDepth = 1000;

    private const int MaximumIntegerDigits = 4300;

    private const string HexDigits = "0123456789abcdefABCDEF";

    private static readonly Dictionary<int, char> SimpleEscapes = new()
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

    private static readonly (string Word, object? Value)[] Words =
    [
        ("null", null), ("true", true), ("false", false),
        ("NaN", double.NaN), ("Infinity", double.PositiveInfinity), ("-Infinity", double.NegativeInfinity),
    ];

    private readonly List<int> text;
    private readonly bool floatsAsDecimals;
    private int depth;

    private PythonJsonDecoder(string document, bool floatsAsDecimals)
    {
        text = CodePoints.Of(document);
        this.floatsAsDecimals = floatsAsDecimals;
    }

    /// <summary>
    /// <c>json.loads(value)</c>: an object is a <see cref="PythonDict"/> with string keys, an array a list of values, a
    /// string a <see cref="string"/>, an integer a <see cref="BigInteger"/>, a real number a <see cref="double"/> or a
    /// <see cref="PythonDecimal"/>, <c>NaN</c> and the infinities a <see cref="double"/>.
    /// </summary>
    /// <param name="value">The text, or another value, which <c>loads</c> refuses.</param>
    /// <param name="floatsAsDecimals">Whether real numbers are read as <c>Decimal</c> (<c>parse_float=Decimal</c>, as agate's <c>from_json</c> asks) rather than <c>float</c>.</param>
    /// <returns>The value.</returns>
    /// <exception cref="PythonException">
    /// <c>json.decoder.JSONDecodeError</c> for text that is not JSON, <c>ValueError</c> for an integer over 4300
    /// digits, <c>RecursionError</c> for nesting past <see cref="MaximumDepth"/>, <c>TypeError</c> for a value that is
    /// not a string.
    /// </exception>
    public static object? Loads(object? value, bool floatsAsDecimals)
    {
        if (value is not string document)
        {
            throw new PythonException("TypeError", $"the JSON object must be str, bytes or bytearray, not {PythonTypeNames.ClassName(value)}");
        }

        PythonJsonDecoder decoder = new(document, floatsAsDecimals);
        return document.StartsWith('\uFEFF') ? throw decoder.Fail("Unexpected UTF-8 BOM (decode using utf-8-sig)", 0) : decoder.Decode();
    }

    private static bool IsWhitespace(int codePoint) => codePoint is ' ' or '\t' or '\n' or '\r';

    private static bool IsDigit(int codePoint) => codePoint is >= '0' and <= '9';

    /// <summary><c>JSONDecoder.decode</c>: whitespace, one value, whitespace, then nothing.</summary>
    private object? Decode()
    {
        int start = SkipWhitespace(0);
        int end;
        object? value;
        try
        {
            value = ScanOnce(start, out end);
        }
        catch (StopIterationException stop)
        {
            throw Fail("Expecting value", stop.Position);
        }

        end = SkipWhitespace(end);
        return end != text.Count ? throw Fail("Extra data", end) : value;
    }

    /// <summary><c>JSONDecodeError(msg, doc, pos)</c>: the message with its line, column and character.</summary>
    private PythonException Fail(string message, int position)
    {
        int lineNumber = text.Take(position).Count(codePoint => codePoint == '\n') + 1;
        int lastNewline = position == 0 ? -1 : text.LastIndexOf('\n', position - 1);
        return new PythonException(
            "json.decoder.JSONDecodeError",
            string.Create(CultureInfo.InvariantCulture, $"{message}: line {lineNumber} column {position - lastNewline} (char {position})"));
    }

    private int SkipWhitespace(int index)
    {
        while (index < text.Count && IsWhitespace(text[index]))
        {
            index++;
        }

        return index;
    }

    private bool Matches(int index, string word)
    {
        if (index + word.Length > text.Count)
        {
            return false;
        }

        for (int offset = 0; offset < word.Length; offset++)
        {
            if (text[index + offset] != word[offset])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary><c>scan_once_unicode</c>: one value of any kind starting at <paramref name="index"/>.</summary>
    private object? ScanOnce(int index, out int end)
    {
        if (index >= text.Count)
        {
            throw new StopIterationException(index);
        }

        return text[index] switch
        {
            '"' => ScanString(index + 1, out end),
            '{' or '[' => ScanContainer(index, out end),
            _ => ScanWordOrNumber(index, out end),
        };
    }

    /// <summary>
    /// An object or array inside <c>_Py_EnterRecursiveCall</c>: past <see cref="MaximumDepth"/> levels CPython raises
    /// <c>RecursionError</c> rather than run out of stack.
    /// </summary>
    private object ScanContainer(int index, out int end)
    {
        bool isObject = text[index] == '{';
        if (++depth > MaximumDepth)
        {
            throw new PythonException(
                "RecursionError",
                $"maximum recursion depth exceeded while decoding a JSON {(isObject ? "object" : "array")} from a unicode string");
        }

        object result = isObject ? ParseObject(index + 1, out end) : ParseArray(index + 1, out end);
        depth--;
        return result;
    }

    private object? ScanWordOrNumber(int index, out int end)
    {
        foreach ((string word, object? value) in Words)
        {
            if (Matches(index, word))
            {
                end = index + word.Length;
                return value;
            }
        }

        return MatchNumber(index, out end);
    }

    /// <summary><c>_match_number_unicode</c>: an integer, or a float when a fraction or an exponent follows.</summary>
    private object MatchNumber(int start, out int end)
    {
        int index = At(start, '-') ? start + 1 : start;
        if (index >= text.Count)
        {
            throw new StopIterationException(start);
        }

        int afterInteger = ScanIntegerPart(start, index);
        int afterFraction = ScanFraction(afterInteger);
        end = ScanExponent(afterFraction);
        string number = string.Concat(text.GetRange(start, end - start).Select(CodePoints.ToText));
        return end != afterInteger ? RealNumber(number) : ParseInteger(number);
    }

    private object RealNumber(string number) =>
        floatsAsDecimals ? PythonDecimal.Parse(number) : double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);

    private int ScanIntegerPart(int start, int index)
    {
        if (text[index] is >= '1' and <= '9')
        {
            return ScanDigits(index + 1);
        }

        return text[index] == '0' ? index + 1 : throw new StopIterationException(start);
    }

    /// <summary>A point and its digits, read only when a digit follows the point (<c>idx &lt; end_idx</c>).</summary>
    private int ScanFraction(int index) =>
        At(index, '.') && IsDigitAt(index + 1) ? ScanDigits(index + 2) : index;

    private int ScanDigits(int index)
    {
        while (IsDigitAt(index))
        {
            index++;
        }

        return index;
    }

    private bool IsDigitAt(int index) => index < text.Count && IsDigit(text[index]);

    /// <summary>An exponent <c>e</c> or <c>E</c>, its sign and digits, or the same index back when no digit follows.</summary>
    private int ScanExponent(int start)
    {
        if (start >= text.Count - 1 || !(At(start, 'e') || At(start, 'E')))
        {
            return start;
        }

        int index = ScanExponentSign(start + 1);
        int end = ScanDigits(index);
        return end > index ? end : start;
    }

    /// <summary>Steps over an exponent sign, read only when a character follows it (<c>idx &lt; end_idx</c>).</summary>
    private int ScanExponentSign(int index) =>
        index < text.Count - 1 && (At(index, '-') || At(index, '+')) ? index + 1 : index;

    private bool At(int index, char character) => index < text.Count && text[index] == character;

    private static BigInteger ParseInteger(string number)
    {
        int digits = number.TrimStart('-').Length;
        if (digits > MaximumIntegerDigits)
        {
            throw new PythonException(
                "ValueError",
                string.Create(CultureInfo.InvariantCulture, $"Exceeds the limit ({MaximumIntegerDigits} digits) for integer string conversion: value has {digits} digits; use sys.set_int_max_str_digits() to increase the limit"));
        }

        return BigInteger.Parse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }

    /// <summary><c>scanstring_unicode</c> (strict): the string whose opening quote is just before <paramref name="start"/>.</summary>
    private string ScanString(int start, out int end)
    {
        int begin = start - 1;
        StringBuilder builder = new();
        int next = ScanPlainCharacters(start, builder);
        while (!At(next, '"'))
        {
            if (next + 1 >= text.Count)
            {
                throw Fail("Unterminated string starting at", begin);
            }

            next = ScanPlainCharacters(ScanEscape(next + 1, builder), builder);
        }

        end = next + 1;
        return builder.ToString();
    }

    /// <summary>
    /// Copies characters up to the next quote or backslash, refusing a raw control character; returns the index of
    /// that quote or backslash, or the end of the text.
    /// </summary>
    private int ScanPlainCharacters(int index, StringBuilder builder)
    {
        while (index < text.Count && !At(index, '"') && !At(index, '\\'))
        {
            CodePoints.Append(builder, text[index] > 0x1F ? text[index] : throw Fail("Invalid control character at", index));
            index++;
        }

        return index;
    }

    /// <summary>One escape after the backslash at <paramref name="index"/> - 1; returns the index after it.</summary>
    private int ScanEscape(int index, StringBuilder builder)
    {
        if (text[index] == 'u')
        {
            return ScanUnicodeEscape(index, builder);
        }

        int character = SimpleEscapes.TryGetValue(text[index], out char unescaped) ? unescaped : throw Fail("Invalid \\escape", index - 1);
        CodePoints.Append(builder, character);
        return index + 1;
    }

    /// <summary>A <c>\uXXXX</c> escape whose <c>u</c> is at <paramref name="index"/>, joined with a second when they make a surrogate pair.</summary>
    private int ScanUnicodeEscape(int index, StringBuilder builder)
    {
        int end = index + 5;
        if (end >= text.Count)
        {
            throw Fail("Invalid \\uXXXX escape", index);
        }

        int codePoint = ReadHex(index + 1);
        if (StartsSecondEscape(codePoint, end) && ReadHex(end + 2) is int low && char.IsLowSurrogate((char)low))
        {
            codePoint = char.ConvertToUtf32((char)codePoint, (char)low);
            end += 6;
        }

        CodePoints.Append(builder, codePoint);
        return end;
    }

    /// <summary>Whether a high surrogate is followed by a whole second <c>\uXXXX</c> escape, which is then read.</summary>
    private bool StartsSecondEscape(int codePoint, int end) =>
        char.IsHighSurrogate((char)codePoint) && end + 6 < text.Count && At(end, '\\') && At(end + 1, 'u');

    private int ReadHex(int start)
    {
        int value = 0;
        for (int index = start; index < start + 4; index++)
        {
            int digit = HexValue(text[index]);
            value = digit < 0 ? throw Fail("Invalid \\uXXXX escape", start - 1) : (value << 4) | digit;
        }

        return value;
    }

    private static int HexValue(int codePoint)
    {
        int position = codePoint < 0x80 ? HexDigits.IndexOf((char)codePoint, StringComparison.Ordinal) : -1;
        return position < 16 ? position : position - 6;
    }

    /// <summary><c>_parse_object_unicode</c>: the object whose <c>{</c> is just before <paramref name="start"/>.</summary>
    private PythonDict ParseObject(int start, out int end)
    {
        PythonDict result = new();
        int index = SkipWhitespace(start);
        bool closed = At(index, '}');
        while (!closed)
        {
            string key = ScanKey(index, out index);
            result.Set(key, ScanOnce(SkipWhitespace(index + 1), out index));
            index = SkipWhitespace(index);
            closed = AtCloseOrNextItem(ref index, '}', "object");
        }

        end = index + 1;
        return result;
    }

    /// <summary>A key and the whitespace after it; returns with <paramref name="end"/> at the colon.</summary>
    private string ScanKey(int index, out int end)
    {
        if (!At(index, '"'))
        {
            throw Fail("Expecting property name enclosed in double quotes", index);
        }

        string key = ScanString(index + 1, out end);
        end = SkipWhitespace(end);
        return At(end, ':') ? key : throw Fail("Expecting ':' delimiter", end);
    }

    /// <summary><c>_parse_array_unicode</c>: the array whose <c>[</c> is just before <paramref name="start"/>.</summary>
    private List<object?> ParseArray(int start, out int end)
    {
        List<object?> result = [];
        int index = SkipWhitespace(start);
        bool closed = At(index, ']');
        while (!closed)
        {
            result.Add(ScanOnce(index, out index));
            index = SkipWhitespace(index);
            closed = AtCloseOrNextItem(ref index, ']', "array");
        }

        end = index + 1;
        return result;
    }

    /// <summary>
    /// After an item: <see langword="true"/> at the closing bracket; otherwise steps over the comma and the
    /// whitespace after it, refusing a missing comma and a comma just before the closing bracket.
    /// </summary>
    private bool AtCloseOrNextItem(ref int index, char close, string container)
    {
        if (At(index, close))
        {
            return true;
        }

        int comma = At(index, ',') ? index : throw Fail("Expecting ',' delimiter", index);
        index = SkipWhitespace(index + 1);
        return At(index, close) ? throw Fail($"Illegal trailing comma before end of {container}", comma) : false;
    }

    /// <summary>The scanner's <c>StopIteration(idx)</c>: no value starts at the position.</summary>
    private sealed class StopIterationException(int position) : Exception
    {
        public int Position { get; } = position;
    }
}

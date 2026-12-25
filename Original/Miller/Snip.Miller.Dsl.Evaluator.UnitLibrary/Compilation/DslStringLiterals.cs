using System.Globalization;
using System.Text;
using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>
/// Turns a string literal's source text into its value as mlr 6.24.0 does
/// (<c>BuildStringLiteralNode</c>, <c>lib.UnbackslashStringLiteral</c>, <c>lib.InterpolateCaptures</c>):
/// quotes stripped, backslash escapes replaced, and <c>"\1"</c> through <c>"\9"</c> (and <c>"\0"</c>)
/// filled from the last regex match's captures at run time.
/// </summary>
internal static class DslStringLiterals
{
    private static readonly Dictionary<char, char> NamedEscapes = new()
    {
        ['a'] = '\a',
        ['b'] = '\b',
        ['f'] = '\f',
        ['n'] = '\n',
        ['r'] = '\r',
        ['t'] = '\t',
        ['v'] = '\v',
        ['\\'] = '\\',
        ['\''] = '\'',
        ['"'] = '"',
        ['?'] = '?',
    };

    /// <summary>Compiles a string literal.</summary>
    /// <param name="tokenText">The literal as written, quotes included.</param>
    /// <returns>An evaluable giving the string, with captures filled in when it names any.</returns>
    public static DslEvaluable Compile(string tokenText)
    {
        string literal = Unbackslash(StripQuotes(tokenText));
        if (!HasCaptureReference(literal))
        {
            MillerValue value = MillerValue.FromString(literal);
            return _ => value;
        }

        return state => MillerValue.FromString(InterpolateCaptures(literal, state.GetCaptures()));
    }

    /// <summary>Strips the double quotes around a string literal's token, which the parser always keeps.</summary>
    /// <param name="text">The token.</param>
    /// <returns>The text between the quotes.</returns>
    public static string StripQuotes(string text) => text[1..^1];

    /// <summary>Replaces backslash escapes as Go's <c>UnbackslashStringLiteral</c> does, byte by byte.</summary>
    /// <param name="input">The text between the quotes.</param>
    /// <returns>The text with escapes replaced; an unknown escape, and <c>\0</c>-<c>\9</c> alone, stay as written.</returns>
    public static string Unbackslash(string input) => MillerTextEncoding.Instance.GetString(UnbackslashBytes(input));

    /// <summary>Replaces backslash escapes as <see cref="Unbackslash"/> does, keeping the bytes the escapes give as they are.</summary>
    /// <param name="input">The text between the quotes.</param>
    /// <returns>The UTF-8 bytes with escapes replaced.</returns>
    public static byte[] UnbackslashBytes(string input)
    {
        byte[] source = MillerTextEncoding.Instance.GetBytes(input);
        List<byte> output = new(source.Length);
        int position = 0;
        while (position < source.Length)
        {
            position += AppendEscapeOrByte(source, position, output);
        }

        return [.. output];
    }

    /// <summary>Fills <c>\0</c>-<c>\9</c> with the captures, as Go's <c>InterpolateCaptures</c>.</summary>
    /// <param name="literal">The string with capture references.</param>
    /// <param name="captures">The ten captures, or <see langword="null"/> when no match was tried (the string stays as it is).</param>
    /// <returns>The filled string.</returns>
    public static string InterpolateCaptures(string literal, IReadOnlyList<string>? captures)
    {
        if (captures is null)
        {
            return literal;
        }

        StringBuilder text = new();
        for (int position = 0; position < literal.Length; position++)
        {
            if (IsCaptureReferenceAt(literal, position))
            {
                int index = literal[position + 1] - '0';
                text.Append(captures[index]);
                position++;
                continue;
            }

            text.Append(literal[position]);
        }

        return text.ToString();
    }

    private static bool HasCaptureReference(string literal)
    {
        for (int position = 0; position < literal.Length; position++)
        {
            if (IsCaptureReferenceAt(literal, position))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsCaptureReferenceAt(string literal, int position) =>
        literal[position] == '\\' && position + 1 < literal.Length && char.IsAsciiDigit(literal[position + 1]);

    private static int AppendEscapeOrByte(byte[] source, int position, List<byte> output)
    {
        if (source[position] != '\\' || position == source.Length - 1)
        {
            output.Add(source[position]);
            return 1;
        }

        char next = (char)source[position + 1];
        if (NamedEscapes.TryGetValue(next, out char replacement))
        {
            output.Add((byte)replacement);
            return 2;
        }

        return AppendNumericEscape(source, position, output);
    }

    private static int AppendNumericEscape(byte[] source, int position, List<byte> output)
    {
        string rest = Encoding.Latin1.GetString(source, position, Math.Min(10, source.Length - position));
        int consumed = TryAppendByteEscape(rest, output) + TryAppendUnicodeEscape(rest, output);
        if (consumed > 0)
        {
            return consumed;
        }

        output.Add(source[position]);
        output.Add(source[position + 1]);
        return 2;
    }

    private static int TryAppendByteEscape(string rest, List<byte> output)
    {
        bool isHex = rest[1] is 'x' or 'X';
        bool parsed = isHex ? TryParseDigits(rest, 2, 2, 16, out long value) : TryParseDigits(rest, 1, 3, 8, out value);
        if (!parsed)
        {
            return 0;
        }

        output.Add((byte)value);
        return 4;
    }

    private static int TryAppendUnicodeEscape(string rest, List<byte> output)
    {
        int length = rest[1] switch
        {
            'u' => 4,
            'U' => 8,
            _ => 0,
        };
        if (length == 0 || !TryParseDigits(rest, 2, length, 16, out long codePoint) || !IsValidRune(codePoint))
        {
            return 0;
        }

        output.AddRange(MillerTextEncoding.Instance.GetBytes(char.ConvertFromUtf32((int)codePoint)));
        return 2 + length;
    }

    private static bool IsValidRune(long codePoint) => codePoint <= 0x10FFFF && codePoint is < 0xD800 or > 0xDFFF;

    private static bool TryParseDigits(string text, int start, int count, int radix, out long value)
    {
        value = 0;
        if (text.Length < start + count)
        {
            return false;
        }

        foreach (char digit in text.AsSpan(start, count))
        {
            int digitValue = int.TryParse(digit.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int parsed) ? parsed : radix;
            if (digitValue >= radix)
            {
                return false;
            }

            value = (value * radix) + digitValue;
        }

        return true;
    }
}

namespace Snip.RustRegex;

/// <summary>The regex crate's escapes that read the same inside and outside a character class.</summary>
public static class RustEscapes
{
    /// <summary>The regex crate's reason for a pattern ending inside an escape.</summary>
    public const string IncompleteEscape = "incomplete escape sequence, reached end of pattern prematurely";

    /// <summary>The letters after a backslash that start a code point escape, read by <see cref="ReadCodePoint"/>.</summary>
    public const string CodePointLetters = "xuU";

    /// <summary>The letters after a backslash that start a Unicode property escape, read by <see cref="ReadProperty"/>.</summary>
    public const string PropertyLetters = "pP";

    /// <summary>The letters after a backslash that name a Perl class such as <c>\d</c>, the same in .NET.</summary>
    public const string PerlClassLetters = "dDsSwW";

    private const string InvalidHexDigit = "invalid hexadecimal digit";

    /// <summary>The letters of the control character escapes, each at the index of its character in <see cref="ControlCharacters"/>.</summary>
    private const string ControlLetters = "aftnrv";

    private const string ControlCharacters = "\a\f\t\n\r\v";

    /// <summary>
    /// The character a one-letter escape stands for: <c>\a</c>, <c>\f</c>, <c>\t</c>, <c>\n</c>,
    /// <c>\r</c>, <c>\v</c>, or an escaped ASCII character that is not a letter or digit; else <see langword="null"/>.
    /// </summary>
    public static int? CharacterValue(char letter)
    {
        int control = ControlLetters.IndexOf(letter, StringComparison.Ordinal);
        if (control >= 0)
        {
            return ControlCharacters[control];
        }

        return char.IsAscii(letter) && !char.IsAsciiLetterOrDigit(letter) ? letter : null;
    }

    /// <summary>The regex crate's error for an escape it does not know at <paramref name="index"/>: a backreference for a digit.</summary>
    public static RegexSyntaxException Refusal(string pattern, int index) =>
        RegexSyntaxException.At(char.IsAsciiDigit(pattern[index + 1]) ? "backreferences are not supported" : "unrecognized escape sequence", index, 2);

    /// <summary>The pattern ends on the backslash at <paramref name="index"/>.</summary>
    public static RegexSyntaxException EndingBackslash(int index) => RegexSyntaxException.At(IncompleteEscape, index, 1);

    /// <summary>
    /// Reads the <c>\x</c>, <c>\u</c> or <c>\U</c> escape at <paramref name="index"/>, fixed width or braced,
    /// and moves <paramref name="index"/> past it.
    /// </summary>
    /// <returns>The Unicode scalar value it names.</returns>
    public static int ReadCodePoint(string pattern, ref int index)
    {
        int position = index + 2;
        if (position == pattern.Length)
        {
            throw RegexSyntaxException.At(IncompleteEscape, position, 1);
        }

        if (pattern[position] == '{')
        {
            return ReadBraced(pattern, position, ref index);
        }

        int width = pattern[index + 1] switch { 'x' => 2, 'u' => 4, _ => 8 };
        long value = 0;
        for (int digit = position; digit < position + width; digit++)
        {
            value = (value * 16) + HexValue(pattern, digit);
        }

        index = position + width;
        return ScalarValue(value, position, width);
    }

    /// <summary>
    /// Reads the <c>\p</c> or <c>\P</c> escape at <paramref name="index"/> as .NET writes it: a one-letter
    /// class gains braces, a braced one is copied, one cut short is copied for .NET to refuse.
    /// </summary>
    public static TranslationBuffer ReadProperty(string pattern, ref int index)
    {
        TranslationBuffer text = new();
        int start = index;
        if (start + 2 < pattern.Length && pattern[start + 2] != '{')
        {
            text.AppendSource(pattern, start, 2);
            text.Append("{" + pattern[start + 2] + "}", start + 2);
            index = start + 3;
            return text;
        }

        int close = pattern.IndexOf('}', start);
        index = close < 0 ? pattern.Length : close + 1;
        text.AppendSource(pattern, start, index - start);
        return text;
    }

    /// <summary>The code point as .NET reads it: one <c>\uXXXX</c>, or two for a surrogate pair.</summary>
    public static string Format(int codePoint) =>
        string.Concat(char.ConvertFromUtf32(codePoint).Select(unit => $"\\u{(int)unit:X4}"));

    /// <summary>The code point as one <c>\UXXXXXXXX</c>, which .NET does not know.</summary>
    /// <param name="codePoint">A character past U+FFFF.</param>
    internal static string FormatWhole(int codePoint) => $"\\U{codePoint:X8}";

    private static int ReadBraced(string pattern, int brace, ref int index)
    {
        int end = brace + 1;
        while (end < pattern.Length && pattern[end] != '}')
        {
            HexValue(pattern, end);
            end++;
        }

        if (end == pattern.Length)
        {
            throw RegexSyntaxException.At(IncompleteEscape, brace, end - brace);
        }

        int digits = end - brace - 1;
        if (digits == 0)
        {
            throw RegexSyntaxException.At("hexadecimal literal empty", brace, 2);
        }

        index = end + 1;
        long value = digits > 8 ? long.MaxValue : Convert.ToInt64(pattern.Substring(brace + 1, digits), 16);
        return ScalarValue(value, brace + 1, digits);
    }

    private static int HexValue(string pattern, int position)
    {
        if (position == pattern.Length)
        {
            throw RegexSyntaxException.At(IncompleteEscape, position, 1);
        }

        char digit = pattern[position];
        return char.IsAsciiHexDigit(digit)
            ? Convert.ToInt32(digit.ToString(), 16)
            : throw RegexSyntaxException.At(InvalidHexDigit, position, 1);
    }

    private static int ScalarValue(long value, int start, int length) =>
        value <= 0x10FFFF && value is not (>= 0xD800 and <= 0xDFFF)
            ? (int)value
            : throw RegexSyntaxException.At("hexadecimal literal is not a Unicode scalar value", start, length);
}

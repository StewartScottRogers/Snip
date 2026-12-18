using System.Text;

namespace Snip.Gdu.Scanner.Filters.GoRegex;

/// <summary>Go's <c>parseEscape</c>: a backslash escape that stands for one code point, such as <c>\n</c>, <c>\x41</c>, <c>\x{263a}</c>, <c>\012</c> or <c>\.</c>.</summary>
internal static class GoRegexEscape
{
    private const int NoRune = -1;

    /// <summary>Reads the code point at the start of the text, as Go's <c>nextRune</c> does; a lone surrogate reads as U+FFFD.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">Where to read.</param>
    /// <returns>The code point and how many UTF-16 units it took, or U+FFFD and 0 past the end.</returns>
    public static (int Rune, int Length) NextRune(string text, int index)
    {
        if (index >= text.Length)
        {
            return (Rune.ReplacementChar.Value, 0);
        }

        Rune.DecodeFromUtf16(text.AsSpan(index), out Rune rune, out int length);
        return (rune.Value, length);
    }

    /// <summary>Parses the escape that starts at a backslash.</summary>
    /// <param name="text">The whole pattern.</param>
    /// <param name="position">The backslash's index; on return, the index after the escape.</param>
    /// <returns>The code point.</returns>
    /// <exception cref="GoRegexSyntaxException">The escape is one RE2 refuses, a backreference among them.</exception>
    public static int Parse(string text, ref int position)
    {
        int start = position;
        int index = start + 1;
        if (index >= text.Length)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.TrailingBackslash, string.Empty);
        }

        (int letter, int length) = NextRune(text, index);
        index += length;
        int rune = Decode(text, letter, ref index);
        if (rune == NoRune)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidEscape, text[start..index]);
        }

        position = index;
        return rune;
    }

    private static int Decode(string text, int letter, ref int index)
    {
        if (letter < 0x80 && !char.IsAsciiLetterOrDigit((char)letter))
        {
            return letter;
        }

        if (IsOctal(letter))
        {
            return Octal(text, letter, ref index);
        }

        return letter == 'x' ? Hexadecimal(text, ref index) : ControlEscape(letter);
    }

    private static bool IsOctal(int character) => character >= '0' && character <= '7';

    private static bool IsOctalAt(string text, int index) => index < text.Length && IsOctal(text[index]);

    private static int Octal(string text, int first, ref int index)
    {
        if (first != '0' && !IsOctalAt(text, index))
        {
            return NoRune;
        }

        int rune = first - '0';
        for (int digits = 1; digits < 3 && IsOctalAt(text, index); digits++)
        {
            rune = (rune * 8) + text[index] - '0';
            index++;
        }

        return rune;
    }

    private static int Hexadecimal(string text, ref int index)
    {
        if (index >= text.Length)
        {
            return NoRune;
        }

        (int first, int length) = NextRune(text, index);
        index += length;
        if (first == '{')
        {
            return BracedHexadecimal(text, ref index);
        }

        (int second, int secondLength) = NextRune(text, index);
        index += secondLength;
        int high = HexDigit(first);
        int low = HexDigit(second);
        return high < 0 || low < 0 ? NoRune : (high * 16) + low;
    }

    private static int BracedHexadecimal(string text, ref int index)
    {
        int rune = 0;
        int digits = 0;
        while (index < text.Length)
        {
            (int character, int length) = NextRune(text, index);
            index += length;
            if (character == '}')
            {
                return digits == 0 ? NoRune : rune;
            }

            int digit = HexDigit(character);
            rune = (rune * 16) + digit;
            if (digit < 0 || rune > GoRegexRuneSet.MaxRune)
            {
                return NoRune;
            }

            digits++;
        }

        return NoRune;
    }

    private static int HexDigit(int character) =>
        character < 0x80 ? "0123456789abcdef".IndexOf(char.ToLowerInvariant((char)character), StringComparison.Ordinal) : -1;

    // Go's C escapes: \a \f \n \r \t \v (no \b, which is a word boundary).
    private static int ControlEscape(int letter)
    {
        int index = letter < 0x80 ? "afnrtv".IndexOf((char)letter, StringComparison.Ordinal) : -1;
        return index < 0 ? NoRune : "\a\f\n\r\t\v"[index];
    }
}

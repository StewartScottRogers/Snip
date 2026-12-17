using System.Globalization;

namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Reads numbers and words from text the way Go's <c>fmt.Sscanf</c> verbs <c>%d</c>, <c>%f</c> and
/// <c>%s</c> do, which Miller's duration parsers use: leading blanks skipped, an optional sign, digits.
/// </summary>
internal static class GoScanner
{
    /// <summary>Reads a <c>%d</c> or a <c>%f</c> number.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">Where to start; moved past the number when one is read.</param>
    /// <param name="integerOnly">Read <c>%d</c>: digits only, no fraction or exponent.</param>
    /// <returns>The number, or <see langword="null"/> when there is none.</returns>
    public static double? ReadNumber(string text, ref int position, bool integerOnly)
    {
        int start = SkipBlanks(text, position);
        int digitsStart = SkipSign(text, start);
        int end = SkipDigits(text, digitsStart);
        if (end == digitsStart)
        {
            return null;
        }

        end = integerOnly ? end : SkipExponent(text, SkipFraction(text, end));
        position = end;
        return double.Parse(text.AsSpan(start, end - start), NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a <c>%s</c> word: blanks skipped, then everything up to the next blank.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">Where to start; moved past the word.</param>
    /// <returns>The word, empty when the text has none.</returns>
    public static string ReadWord(string text, ref int position)
    {
        int start = SkipBlanks(text, position);
        int end = start;
        while (end < text.Length && !char.IsWhiteSpace(text[end]))
        {
            end++;
        }

        position = end;
        return text[start..end];
    }

    /// <summary>Reads one literal character of a <c>Sscanf</c> format.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">Where to start; moved past the character when it matches.</param>
    /// <param name="expected">The character.</param>
    /// <returns><see langword="true"/> when the text has it there.</returns>
    public static bool ReadLiteral(string text, ref int position, char expected)
    {
        if (position >= text.Length || text[position] != expected)
        {
            return false;
        }

        position++;
        return true;
    }

    private static int SkipBlanks(string text, int position)
    {
        while (position < text.Length && text[position] is ' ' or '\t')
        {
            position++;
        }

        return position;
    }

    private static int SkipSign(string text, int position) =>
        position < text.Length && text[position] is '+' or '-' ? position + 1 : position;

    private static int SkipDigits(string text, int position)
    {
        while (position < text.Length && char.IsAsciiDigit(text[position]))
        {
            position++;
        }

        return position;
    }

    private static int SkipFraction(string text, int position) =>
        position < text.Length && text[position] == '.' ? SkipDigits(text, position + 1) : position;

    private static int SkipExponent(string text, int position)
    {
        if (position >= text.Length || text[position] is not ('e' or 'E'))
        {
            return position;
        }

        int exponent = SkipSign(text, position + 1);
        int exponentEnd = SkipDigits(text, exponent);
        return exponentEnd > exponent ? exponentEnd : position;
    }
}

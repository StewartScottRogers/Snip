using System.Globalization;
using System.Text;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// CPython 3.14's <c>str.strip()</c>, <c>str.strip(chars)</c> and <c>str.lower()</c>
/// (<c>Objects/unicodeobject.c</c>), which agate's data types apply to every value they cast.
/// </summary>
internal static class PythonStrings
{
    private const char CapitalIWithDotAbove = '\u0130';
    private const char CapitalSigma = '\u03A3';
    private const char FinalSigma = '\u03C2';

    /// <summary>
    /// Tells whether <paramref name="character"/> is whitespace to <c>str.isspace()</c>: .NET's
    /// whitespace plus the four separators U+001C to U+001F, whose bidirectional class is B or S.
    /// </summary>
    /// <param name="character">The character to test.</param>
    /// <returns><see langword="true"/> when <c>str.strip()</c> removes it.</returns>
    public static bool IsWhiteSpace(char character) =>
        char.IsWhiteSpace(character) || (character >= '\u001C' && character <= '\u001F');

    /// <summary>Ports <c>str.strip()</c>: removes leading and trailing whitespace.</summary>
    /// <param name="text">The text to strip.</param>
    /// <returns>The stripped text.</returns>
    public static string Strip(string text)
    {
        int start = 0;
        int end = text.Length;
        while (start < end && IsWhiteSpace(text[start]))
        {
            start++;
        }

        while (end > start && IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        return text[start..end];
    }

    /// <summary>
    /// Ports <c>str.strip(chars)</c>: removes leading and trailing code points that are in
    /// <paramref name="characters"/>, read as a set of code points.
    /// </summary>
    /// <param name="text">The text to strip.</param>
    /// <param name="characters">The code points to remove.</param>
    /// <returns>The stripped text.</returns>
    public static string Strip(string text, string characters)
    {
        HashSet<Rune> set = [.. characters.EnumerateRunes()];
        int start = 0;
        int end = text.Length;
        while (start < end && LeadingLength(text.AsSpan(start, end - start), set) is int firstLength and > 0)
        {
            start += firstLength;
        }

        while (end > start && TrailingLength(text.AsSpan(start, end - start), set) is int lastLength and > 0)
        {
            end -= lastLength;
        }

        return text[start..end];
    }

    /// <summary>The UTF-16 length of the first code point when it is in <paramref name="set"/>, otherwise 0.</summary>
    private static int LeadingLength(ReadOnlySpan<char> text, HashSet<Rune> set) =>
        Rune.DecodeFromUtf16(text, out Rune rune, out int length) == System.Buffers.OperationStatus.Done && set.Contains(rune) ? length : 0;

    /// <summary>The UTF-16 length of the last code point when it is in <paramref name="set"/>, otherwise 0.</summary>
    private static int TrailingLength(ReadOnlySpan<char> text, HashSet<Rune> set) =>
        Rune.DecodeLastFromUtf16(text, out Rune rune, out int length) == System.Buffers.OperationStatus.Done && set.Contains(rune) ? length : 0;

    /// <summary>
    /// Ports <c>str.lower()</c>: the invariant lower case, with Python's full mappings for
    /// U+0130 (to <c>i</c> and U+0307) and for a capital sigma that ends a word (to U+03C2).
    /// </summary>
    /// <param name="text">The text to lower.</param>
    /// <returns>The lowered text.</returns>
    public static string Lower(string text)
    {
        string lowered = text.ToLowerInvariant();
        if (text.IndexOf(CapitalIWithDotAbove) < 0 && text.IndexOf(CapitalSigma) < 0)
        {
            return lowered;
        }

        StringBuilder builder = new(text.Length + 1);
        for (int index = 0; index < text.Length; index++)
        {
            builder.Append(LowerSpecial(text, index, lowered[index]));
        }

        return builder.ToString();
    }

    private static string LowerSpecial(string text, int index, char lowered) => text[index] switch
    {
        CapitalIWithDotAbove => "i\u0307",
        CapitalSigma when IsFinalSigma(text, index) => FinalSigma.ToString(),
        _ => lowered.ToString(),
    };

    /// <summary>
    /// Ports <c>handle_capital_sigma</c>: a capital sigma lowers to a final sigma when a cased letter
    /// comes before it and none comes after it.
    /// </summary>
    private static bool IsFinalSigma(string text, int index) =>
        index > 0 && IsCased(text[index - 1]) && !(index + 1 < text.Length && IsCased(text[index + 1]));

    private static bool IsCased(char character)
    {
        UnicodeCategory category = char.GetUnicodeCategory(character);
        return category is UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter;
    }
}

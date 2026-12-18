namespace Snip.Miller.Verbs.Reshape;

/// <summary>Compares strings by their UTF-8 bytes, as Go compares strings: code point by code point.</summary>
internal static class Utf8Ordinal
{
    /// <summary>Compares two strings by code point.</summary>
    /// <param name="first">The first string.</param>
    /// <param name="second">The second string.</param>
    /// <returns>Less than zero, zero or more than zero, as <paramref name="first"/> sorts before, with or after <paramref name="second"/>.</returns>
    public static int Compare(string first, string second)
    {
        int index = 0;
        while (index < first.Length && index < second.Length)
        {
            int order = CodePointAt(first, index).CompareTo(CodePointAt(second, index));
            if (order != 0)
            {
                return order;
            }

            index += char.IsSurrogatePair(first, index) ? 2 : 1;
        }

        return (first.Length - index).CompareTo(second.Length - index);
    }

    private static int CodePointAt(string text, int index) =>
        char.IsSurrogatePair(text, index) ? char.ConvertToUtf32(text[index], text[index + 1]) : text[index];
}

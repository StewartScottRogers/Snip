namespace Snip.Miller.Verbs.Basic;

/// <summary>Compares strings as Go's <c>&lt;</c> does: by their UTF-8 bytes, which is code-point order.</summary>
internal static class GoStringOrder
{
    /// <summary>Compares two strings in code-point order.</summary>
    /// <returns>Negative, zero or positive, as <paramref name="left"/> sorts before, with or after <paramref name="right"/>.</returns>
    public static int Compare(string left, string right)
    {
        int length = Math.Min(left.Length, right.Length);
        for (int i = 0; i < length; i++)
        {
            if (left[i] != right[i])
            {
                return CodePointRank(left[i]) - CodePointRank(right[i]);
            }
        }

        return left.Length - right.Length;
    }

    /// <summary>Ranks a UTF-16 unit so that surrogates (code points past U+FFFF) sort after U+E000 to U+FFFF.</summary>
    private static int CodePointRank(char unit) => unit switch
    {
        >= '\uE000' => unit - 0x800,
        >= '\uD800' => unit + 0x2000,
        _ => unit,
    };
}

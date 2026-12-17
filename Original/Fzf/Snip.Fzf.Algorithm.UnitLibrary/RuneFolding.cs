namespace Snip.Fzf.Algorithm;

/// <summary>The three ways fzf's algorithms fold a text character before comparing it with a query character.</summary>
internal static class RuneFolding
{
    /// <summary>Folds as fzf's v1, exact and score calculation do: ASCII upper case, then any non-ASCII rune, to lower case; then normalises.</summary>
    /// <param name="rune">The text rune.</param>
    /// <param name="settings">Case sensitivity and normalisation.</param>
    /// <returns>The folded rune.</returns>
    public static int FoldForScan(int rune, MatchSettings settings)
    {
        int folded = rune;
        if (!settings.CaseSensitive)
        {
            folded = folded is >= 'A' and <= 'Z' ? folded + 32 : LowerNonAscii(folded);
        }

        return settings.Normalize ? LatinNormalization.NormalizeRune(folded) : folded;
    }

    /// <summary>Folds as fzf's v2 does: only an upper-case rune is lowered, and only a non-ASCII rune is normalised.</summary>
    /// <param name="rune">The text rune.</param>
    /// <param name="charClass">The rune's class.</param>
    /// <param name="settings">Case sensitivity and normalisation.</param>
    /// <returns>The folded rune.</returns>
    public static int FoldForMatrix(int rune, CharClass charClass, MatchSettings settings)
    {
        bool lower = !settings.CaseSensitive && charClass == CharClass.Upper;
        if (rune <= 0x7F)
        {
            return lower ? rune + 32 : rune;
        }

        int folded = lower ? GoUnicode.ToLower(rune) : rune;
        return settings.Normalize ? LatinNormalization.NormalizeRune(folded) : folded;
    }

    /// <summary>Folds as fzf's prefix and suffix matches do: any rune to lower case, then normalises.</summary>
    /// <param name="rune">The text rune.</param>
    /// <param name="settings">Case sensitivity and normalisation.</param>
    /// <returns>The folded rune.</returns>
    public static int FoldForAnchor(int rune, MatchSettings settings)
    {
        int folded = settings.CaseSensitive ? rune : GoUnicode.ToLower(rune);
        return settings.Normalize ? LatinNormalization.NormalizeRune(folded) : folded;
    }

    private static int LowerNonAscii(int rune) => rune > 0x7F ? GoUnicode.ToLower(rune) : rune;
}

namespace Snip.Fzf.Query;

/// <summary>
/// Canonical decomposition and composition (NFD and NFC) of Unicode 15.0.0, as golang.org/x/text's <c>norm</c> package gives them in
/// fzf 0.76.0. .NET's <c>string.Normalize</c> returns its input under <c>InvariantGlobalization</c>, which snip runs with (ADR-0448).
/// </summary>
internal static class UnicodeNormalization
{
    // norm puts a U+034F between the marks of a run longer than this (UAX #15's Stream-Safe Text Format).
    private const int LongestMarkRun = 30;

    private const int HangulSyllableBase = 0xAC00;
    private const int HangulSyllableCount = 11172;
    private const int LeadingJamoBase = 0x1100;
    private const int LeadingJamoCount = 19;
    private const int VowelJamoBase = 0x1161;
    private const int VowelJamoCount = 21;
    private const int TrailingJamoBase = 0x11A7;
    private const int TrailingJamoCount = 28;

    // Built when the first query with a character outside ASCII is typed.
    private static readonly Lazy<Dictionary<int, (int First, int Second)>> Decompositions = new(ReadDecompositions);
    private static readonly Lazy<Dictionary<(int First, int Second), int>> Compositions = new(ReadCompositions);
    private static readonly Lazy<HashSet<int>> ComposingSeconds = new(() => [.. Compositions.Value.Keys.Select(pair => pair.Second)]);

    /// <summary>Decomposes a text fully and puts the marks of each letter in canonical order (NFD).</summary>
    /// <param name="runes">The text's code points.</param>
    /// <returns>The decomposed text, or <see langword="null"/> when it has more than 30 marks in a row, which <c>norm</c> would break up.</returns>
    public static List<int>? Decompose(IReadOnlyList<int> runes)
    {
        List<int> decomposed = new(runes.Count);
        foreach (int rune in runes)
        {
            AddDecomposition(rune, decomposed);
        }

        if (HasLongMarkRun(decomposed))
        {
            return null;
        }

        OrderMarks(decomposed);
        return decomposed;
    }

    /// <summary>Composes a text that <see cref="Decompose"/> gave (NFC).</summary>
    /// <param name="decomposed">The decomposed text's code points.</param>
    /// <returns>The composed text.</returns>
    public static List<int> Compose(IReadOnlyList<int> decomposed)
    {
        List<int> composed = new(decomposed.Count);
        int starter = -1;
        int lastClass = 0;
        foreach (int rune in decomposed)
        {
            int combiningClass = CombiningClass(rune);
            bool reachesStarter = starter == composed.Count - 1 || lastClass < combiningClass;
            if (reachesStarter && TryJoin(composed, starter, rune))
            {
                continue;
            }

            if (combiningClass == 0)
            {
                starter = composed.Count;
            }

            lastClass = combiningClass;
            composed.Add(rune);
        }

        return composed;
    }

    /// <summary>The canonical combining class of a character: 0 for a letter, another number for a mark.</summary>
    /// <param name="rune">The code point.</param>
    /// <returns>The class.</returns>
    public static int CombiningClass(int rune)
    {
        ReadOnlySpan<int> runs = UnicodeNormalizationData.CombiningClassRuns;

        // No class is 0xFF, so the search always ends between two runs: at the complement of the one after the character.
        int run = ~runs.BinarySearch((rune << 8) | 0xFF) - 1;
        return run < 0 ? 0 : runs[run] & 0xFF;
    }

    // Only the first part of a pair can decompose further.
    private static void AddDecomposition(int rune, List<int> decomposed)
    {
        if (IsWithin(rune, HangulSyllableBase, HangulSyllableCount))
        {
            AddHangulDecomposition(rune - HangulSyllableBase, decomposed);
            return;
        }

        if (!Decompositions.Value.TryGetValue(rune, out (int First, int Second) parts))
        {
            decomposed.Add(rune);
            return;
        }

        AddDecomposition(parts.First, decomposed);
        if (parts.Second != 0)
        {
            decomposed.Add(parts.Second);
        }
    }

    private static void AddHangulDecomposition(int syllable, List<int> decomposed)
    {
        (int block, int trailing) = Math.DivRem(syllable, TrailingJamoCount);
        (int leading, int vowel) = Math.DivRem(block, VowelJamoCount);
        decomposed.Add(LeadingJamoBase + leading);
        decomposed.Add(VowelJamoBase + vowel);
        if (trailing != 0)
        {
            decomposed.Add(TrailingJamoBase + trailing);
        }
    }

    private static bool HasLongMarkRun(List<int> decomposed)
    {
        int length = 0;
        foreach (int rune in decomposed)
        {
            length = JoinsTheLetterBefore(rune) ? length + 1 : 0;
            if (length > LongestMarkRun)
            {
                return true;
            }
        }

        return false;
    }

    private static bool JoinsTheLetterBefore(int rune) =>
        CombiningClass(rune) != 0 || ComposingSeconds.Value.Contains(rune) || IsWithin(rune, VowelJamoBase, TrailingJamoBase + TrailingJamoCount - VowelJamoBase);

    // Sorts each run of marks by class and keeps the order of equal ones. A run holds at most 30.
    private static void OrderMarks(List<int> decomposed)
    {
        for (int index = 1; index < decomposed.Count; index++)
        {
            int mark = decomposed[index];
            int combiningClass = CombiningClass(mark);
            int place = index;
            while (combiningClass != 0 && place > 0 && CombiningClass(decomposed[place - 1]) > combiningClass)
            {
                decomposed[place] = decomposed[place - 1];
                place--;
            }

            decomposed[place] = mark;
        }
    }

    // Puts the character made of the last letter and the next character in the letter's place, when there are both.
    private static bool TryJoin(List<int> composed, int starter, int rune)
    {
        if (starter < 0 || ComposePair(composed[starter], rune) is not int composite)
        {
            return false;
        }

        composed[starter] = composite;
        return true;
    }

    private static int? ComposePair(int first, int second)
    {
        if (IsWithin(first, LeadingJamoBase, LeadingJamoCount) && IsWithin(second, VowelJamoBase, VowelJamoCount))
        {
            int block = ((first - LeadingJamoBase) * VowelJamoCount) + second - VowelJamoBase;
            return HangulSyllableBase + (block * TrailingJamoCount);
        }

        if (IsSyllableWithoutTrailingJamo(first) && IsWithin(second, TrailingJamoBase + 1, TrailingJamoCount - 1))
        {
            return first + second - TrailingJamoBase;
        }

        return Compositions.Value.TryGetValue((first, second), out int composite) ? composite : null;
    }

    private static bool IsSyllableWithoutTrailingJamo(int rune) =>
        IsWithin(rune, HangulSyllableBase, HangulSyllableCount) && (rune - HangulSyllableBase) % TrailingJamoCount == 0;

    private static bool IsWithin(int rune, int start, int count) => rune >= start && rune < start + count;

    private static Dictionary<int, (int First, int Second)> ReadDecompositions()
    {
        Dictionary<int, (int First, int Second)> decompositions = [];
        ReadOnlySpan<int> singletons = UnicodeNormalizationData.Singletons;
        for (int index = 0; index < singletons.Length; index += 2)
        {
            decompositions.Add(singletons[index], (singletons[index + 1], 0));
        }

        AddPairs(UnicodeNormalizationData.ComposingPairs, decompositions);
        AddPairs(UnicodeNormalizationData.DecomposingPairs, decompositions);
        return decompositions;
    }

    private static void AddPairs(ReadOnlySpan<int> pairs, Dictionary<int, (int First, int Second)> decompositions)
    {
        for (int index = 0; index < pairs.Length; index += 3)
        {
            decompositions.Add(pairs[index], (pairs[index + 1], pairs[index + 2]));
        }
    }

    private static Dictionary<(int First, int Second), int> ReadCompositions()
    {
        Dictionary<(int First, int Second), int> compositions = [];
        ReadOnlySpan<int> pairs = UnicodeNormalizationData.ComposingPairs;
        for (int index = 0; index < pairs.Length; index += 3)
        {
            compositions.Add((pairs[index + 1], pairs[index + 2]), pairs[index]);
        }

        return compositions;
    }
}

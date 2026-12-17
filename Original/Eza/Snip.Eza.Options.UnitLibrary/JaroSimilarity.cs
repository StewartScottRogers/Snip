namespace Snip.Eza.Options;

/// <summary>The Jaro similarity of two strings, as the strsim crate clap uses for suggestions computes it.</summary>
internal static class JaroSimilarity
{
    /// <summary>Computes the similarity, from 0 (nothing alike) to 1 (equal).</summary>
    /// <param name="first">The first string.</param>
    /// <param name="second">The second string.</param>
    /// <returns>The similarity.</returns>
    public static double Compute(string first, string second)
    {
        if (first.Length == 0 || second.Length == 0)
        {
            return first.Length == second.Length ? 1.0 : 0.0;
        }

        int searchRange = Math.Max(0, (Math.Max(first.Length, second.Length) / 2) - 1);
        bool[] firstMatched = new bool[first.Length];
        bool[] secondMatched = new bool[second.Length];
        int matches = CountMatches(first, second, searchRange, firstMatched, secondMatched);
        if (matches == 0)
        {
            return 0.0;
        }

        int transpositions = CountTranspositions(first, second, firstMatched, secondMatched) / 2;
        double m = matches;
        return ((m / first.Length) + (m / second.Length) + ((m - transpositions) / m)) / 3.0;
    }

    private static int CountMatches(string first, string second, int searchRange, bool[] firstMatched, bool[] secondMatched)
    {
        int matches = 0;
        for (int i = 0; i < first.Length; i++)
        {
            int start = Math.Max(0, i - searchRange);
            int end = Math.Min(second.Length, i + searchRange + 1);
            for (int j = start; j < end; j++)
            {
                if (!secondMatched[j] && first[i] == second[j])
                {
                    firstMatched[i] = true;
                    secondMatched[j] = true;
                    matches++;
                    break;
                }
            }
        }

        return matches;
    }

    private static int CountTranspositions(string first, string second, bool[] firstMatched, bool[] secondMatched)
    {
        int transpositions = 0;
        int j = 0;
        for (int i = 0; i < first.Length; i++)
        {
            if (!firstMatched[i])
            {
                continue;
            }

            while (!secondMatched[j])
            {
                j++;
            }

            if (first[i] != second[j])
            {
                transpositions++;
            }

            j++;
        }

        return transpositions;
    }
}

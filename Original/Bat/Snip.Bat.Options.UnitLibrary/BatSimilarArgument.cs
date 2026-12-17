namespace Snip.Bat.Options;

/// <summary>clap's "a similar argument exists" suggestion: the visible long name most like an unknown one by Jaro similarity above 0.7.</summary>
internal static class BatSimilarArgument
{
    /// <summary>Finds the suggestion for an unknown long name.</summary>
    /// <param name="definition">The command.</param>
    /// <param name="name">The unknown long name without "--".</param>
    /// <returns>The suggested name and its argument, or null when none is similar enough.</returns>
    public static (string Name, BatArgumentSpec Spec)? Suggest(BatCommandDefinition definition, string name)
    {
        List<(string Name, BatArgumentSpec Spec, double Confidence)> similar = [.. definition.Arguments
            .Where(argument => !argument.Hidden)
            .SelectMany(spec => spec.Aliases.Prepend(spec.Long).Select(candidate => (candidate, spec, Jaro(name, candidate))))
            .Where(candidate => candidate.Item3 > 0.7)];
        if (similar.Count == 0)
        {
            return null;
        }

        double best = similar.Max(candidate => candidate.Confidence);
        (string Name, BatArgumentSpec Spec, double _) chosen = similar.Last(candidate => candidate.Confidence == best);
        return (chosen.Name, chosen.Spec);
    }

    /// <summary>Computes the Jaro similarity of two strings, as the strsim crate does.</summary>
    /// <param name="first">The first string.</param>
    /// <param name="second">The second string.</param>
    /// <returns>A similarity from 0 to 1.</returns>
    public static double Jaro(string first, string second)
    {
        if (first.Length == 0 || second.Length == 0)
        {
            return first.Length == second.Length ? 1.0 : 0.0;
        }

        int searchRange = Math.Max(0, (Math.Max(first.Length, second.Length) / 2) - 1);
        bool[] firstFlags = new bool[first.Length];
        bool[] secondFlags = new bool[second.Length];
        int matches = CountMatches(first, second, searchRange, firstFlags, secondFlags);
        if (matches == 0)
        {
            return 0.0;
        }

        int transpositions = CountTranspositions(first, second, firstFlags, secondFlags) / 2;
        return (((double)matches / first.Length) + ((double)matches / second.Length) + ((double)(matches - transpositions) / matches)) / 3.0;
    }

    private static int CountMatches(string first, string second, int searchRange, bool[] firstFlags, bool[] secondFlags)
    {
        int matches = 0;
        for (int i = 0; i < first.Length; i++)
        {
            int minimum = Math.Max(0, i - searchRange);
            int maximum = Math.Min(second.Length, i + searchRange + 1);
            for (int j = minimum; j < maximum; j++)
            {
                if (first[i] == second[j] && !secondFlags[j])
                {
                    firstFlags[i] = true;
                    secondFlags[j] = true;
                    matches++;
                    break;
                }
            }
        }

        return matches;
    }

    private static int CountTranspositions(string first, string second, bool[] firstFlags, bool[] secondFlags)
    {
        int transpositions = 0;
        int j = 0;
        for (int i = 0; i < first.Length; i++)
        {
            if (!firstFlags[i])
            {
                continue;
            }

            while (!secondFlags[j])
            {
                j++;
            }

            transpositions += first[i] == second[j] ? 0 : 1;
            j++;
        }

        return transpositions;
    }
}

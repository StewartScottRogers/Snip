namespace Snip.Fd.Options;

/// <summary>Finds the long name clap suggests for an unknown one: the most similar above a Jaro similarity of 0.7.</summary>
internal static class SimilarOptionFinder
{
    private const double Threshold = 0.7;

    /// <summary>Finds the suggestion.</summary>
    /// <param name="name">The unknown long name without <c>--</c>.</param>
    /// <param name="unix">Whether fd was built for Unix.</param>
    /// <returns>The suggested name with its usage token (<see langword="null"/> when hidden), or <see langword="null"/>.</returns>
    public static KeyValuePair<string, string?>? Find(string name, bool unix)
    {
        KeyValuePair<string, string?>? best = null;
        double bestSimilarity = Threshold;
        foreach (KeyValuePair<string, string?> candidate in FdOptionCatalogue.LongNamesFor(unix))
        {
            double similarity = JaroSimilarity.Compute(name, candidate.Key);
            // clap sorts ascending, stably, and takes the last: a later candidate wins a tie.
            if (similarity > Threshold && similarity >= bestSimilarity)
            {
                best = candidate;
                bestSimilarity = similarity;
            }
        }

        return best;
    }
}

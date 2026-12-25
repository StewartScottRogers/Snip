namespace Snip.Fd.Options;

/// <summary>Parses the value of an option that takes <c>auto</c>, <c>always</c> or <c>never</c>, case-sensitive, as clap does for fd.</summary>
internal static class WhenValueParser
{
    /// <summary>fd's possible values line, as clap prints it under an error about such a value.</summary>
    public const string PossibleValuesLine = "  [possible values: auto, always, never]";

    private const double SimilarityThreshold = 0.7;

    private static readonly (string Text, FdWhen When)[] AcceptedValues =
        [("auto", FdWhen.Auto), ("always", FdWhen.Always), ("never", FdWhen.Never)];

    /// <summary>Parses one value.</summary>
    /// <param name="value">The value given.</param>
    /// <param name="usageToken">The option's usage token, which an error names.</param>
    /// <returns>What the value names.</returns>
    /// <exception cref="FdCommandLineException">
    /// The value is empty: clap's value required error, exit 2. Or it is none of the three: clap's invalid value
    /// error, with a tip naming the most similar value, exit 2.
    /// </exception>
    public static FdWhen Parse(string value, string usageToken)
    {
        if (value.Length == 0)
        {
            throw FdUsageErrors.Plain($"a value is required for '{usageToken}' but none was supplied\n{PossibleValuesLine}");
        }

        foreach ((string text, FdWhen when) in AcceptedValues)
        {
            if (value == text)
            {
                return when;
            }
        }

        throw FdUsageErrors.Plain($"invalid value '{value}' for '{usageToken}'\n{PossibleValuesLine}{SimilarValueTip(value)}");
    }

    private static string SimilarValueTip(string value)
    {
        string? best = null;
        double bestSimilarity = SimilarityThreshold;
        foreach ((string candidate, _) in AcceptedValues)
        {
            double similarity = JaroSimilarity.Compute(value, candidate);
            // clap sorts ascending, stably, and takes the last: a later candidate wins a tie.
            if (similarity > SimilarityThreshold && similarity >= bestSimilarity)
            {
                best = candidate;
                bestSimilarity = similarity;
            }
        }

        return best is null ? string.Empty : $"\n\n  tip: a similar value exists: '{best}'";
    }
}

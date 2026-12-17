using Snip.Output;

namespace Snip.Fd.Options;

/// <summary>Parses a <c>-c</c>/<c>--color</c> value as clap does for fd: <c>auto</c>, <c>always</c> or <c>never</c>, case-sensitive.</summary>
internal static class ColorValueParser
{
    /// <summary>The usage token of <c>-c</c>/<c>--color</c>.</summary>
    public const string ColorUsage = "--color <when>";

    /// <summary>fd's possible values line, as clap prints it under a <c>--color</c> error.</summary>
    public const string PossibleValuesLine = "  [possible values: auto, always, never]";

    private const double SimilarityThreshold = 0.7;

    /// <summary>Parses one value.</summary>
    /// <param name="value">The value given.</param>
    /// <returns>The colour choice.</returns>
    /// <exception cref="FdCommandLineException">
    /// The value is empty: clap's value required error, exit 2. Or it is none of the three: clap's invalid value
    /// error, with a tip naming the most similar value, exit 2.
    /// </exception>
    public static ColorChoice Parse(string value)
    {
        if (value.Length == 0)
        {
            throw FdUsageErrors.Plain($"a value is required for '{ColorUsage}' but none was supplied\n{PossibleValuesLine}");
        }

        return ColorChoiceOption.TryParse(value, out ColorChoice choice)
            ? choice
            : throw FdUsageErrors.Plain($"invalid value '{value}' for '{ColorUsage}'\n{PossibleValuesLine}{SimilarValueTip(value)}");
    }

    private static string SimilarValueTip(string value)
    {
        string? best = null;
        double bestSimilarity = SimilarityThreshold;
        foreach (string candidate in ColorChoiceOption.AcceptedValues)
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

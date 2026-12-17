namespace Snip.Eza.Options;

/// <summary>Checks an option's value as eza 0.23.5 does, throwing eza's error for a value it refuses.</summary>
internal static class EzaValueChecks
{
    private const double SuggestionThreshold = 0.7;
    private static readonly string[] TimeStyles = ["default", "iso", "long-iso", "full-iso", "relative"];

    /// <summary>Checks one value of the option.</summary>
    /// <param name="spec">The option.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="EzaCommandLineException">eza refuses the value.</exception>
    public static void Check(EzaOptionSpec spec, string value)
    {
        switch (spec.Check)
        {
            case EzaValueCheck.Choice:
                CheckChoice(spec, value);
                break;
            case EzaValueCheck.Unsigned:
                CheckUnsigned(spec, value);
                break;
            case EzaValueCheck.TimeStyle:
                CheckTimeStyle(value);
                break;
        }
    }

    /// <summary>The similar shown value clap suggests for a value it refuses: the most similar above 0.7, the later on a tie.</summary>
    /// <param name="value">The refused value.</param>
    /// <param name="candidates">The values to suggest from, in order.</param>
    /// <returns>The suggestion, or <see langword="null"/>.</returns>
    public static string? Suggest(string value, IEnumerable<string> candidates)
    {
        string? best = null;
        double bestSimilarity = SuggestionThreshold;
        foreach (string candidate in candidates)
        {
            double similarity = JaroSimilarity.Compute(value, candidate);
            if (similarity > SuggestionThreshold && similarity >= bestSimilarity)
            {
                best = candidate;
                bestSimilarity = similarity;
            }
        }

        return best;
    }

    private static void CheckChoice(EzaOptionSpec spec, string value)
    {
        if (value.Length == 0)
        {
            throw EzaUsageErrors.MissingValue(spec);
        }

        if (!spec.AcceptedValues.Contains(value))
        {
            throw EzaUsageErrors.InvalidChoice(value, spec, Suggest(value, spec.ShownValues));
        }
    }

    private static void CheckUnsigned(EzaOptionSpec spec, string value)
    {
        string? reason = UnsignedParseError(value);
        if (reason is not null)
        {
            throw EzaUsageErrors.InvalidNumber(value, spec, reason);
        }
    }

    /// <summary>Why Rust's <c>u64::from_str</c> refuses the text, or <see langword="null"/> when it reads it.</summary>
    /// <param name="value">The text.</param>
    /// <returns>Rust's reason, or <see langword="null"/>.</returns>
    internal static string? UnsignedParseError(string value)
    {
        if (value.Length == 0)
        {
            return "cannot parse integer from empty string";
        }

        return DigitsParseError(value.StartsWith('+') && value.Length > 1 ? value[1..] : value);
    }

    private static string? DigitsParseError(string digits)
    {
        ulong number = 0;
        foreach (char digit in digits)
        {
            if (!char.IsAsciiDigit(digit))
            {
                return "invalid digit found in string";
            }

            if (number > (ulong.MaxValue - (ulong)(digit - '0')) / 10)
            {
                return "number too large to fit in target type";
            }

            number = (number * 10) + (ulong)(digit - '0');
        }

        return null;
    }

    private static void CheckTimeStyle(string value)
    {
        bool custom = value.Length > 1 && value.StartsWith('+');
        if (!custom && !TimeStyles.Contains(value))
        {
            throw EzaUsageErrors.InvalidTimeStyle(value);
        }
    }
}

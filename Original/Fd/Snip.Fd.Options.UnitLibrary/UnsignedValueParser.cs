namespace Snip.Fd.Options;

/// <summary>Parses an unsigned number as Rust's <c>usize::from_str</c> does on a 64-bit target, with its error messages.</summary>
internal static class UnsignedValueParser
{
    /// <summary>Parses <paramref name="value"/>: an optional <c>+</c>, then decimal digits only.</summary>
    /// <param name="value">The value given.</param>
    /// <param name="usageToken">The option's usage token, for the error.</param>
    /// <returns>The number.</returns>
    /// <exception cref="FdCommandLineException">The value is not a number that fits: clap's invalid value error, exit 2.</exception>
    public static ulong Parse(string value, string usageToken)
    {
        string? problem = TryParse(value, out ulong number);
        return problem is null
            ? number
            : throw FdUsageErrors.Plain($"invalid value '{value}' for '{usageToken}': {problem}");
    }

    /// <summary>Parses <paramref name="value"/> as Rust's <c>NonZeroUsize::from_str</c> does: as <see cref="Parse"/>, refusing zero.</summary>
    /// <param name="value">The value given.</param>
    /// <param name="usageToken">The option's usage token, for the error.</param>
    /// <returns>The number, at least 1.</returns>
    /// <exception cref="FdCommandLineException">The value is not a number that fits, or is zero: clap's invalid value error, exit 2.</exception>
    public static ulong ParseNonZero(string value, string usageToken)
    {
        ulong number = Parse(value, usageToken);
        return number != 0
            ? number
            : throw FdUsageErrors.Plain($"invalid value '{value}' for '{usageToken}': number would be zero for non-zero type");
    }

    /// <summary>Parses <paramref name="value"/>, returning Rust's message for what is wrong with it.</summary>
    /// <param name="value">The value given.</param>
    /// <param name="number">The number when the value parses.</param>
    /// <returns><see langword="null"/> when it parses; otherwise Rust's message.</returns>
    internal static string? TryParse(string value, out ulong number)
    {
        number = 0;
        if (value.Length == 0)
        {
            return "cannot parse integer from empty string";
        }

        string digits = value.Length > 1 && value[0] == '+' ? value[1..] : value;
        return AccumulateDigits(digits, out number);
    }

    private static string? AccumulateDigits(string digits, out ulong number)
    {
        number = 0;
        foreach (char character in digits)
        {
            if (!char.IsAsciiDigit(character))
            {
                return "invalid digit found in string";
            }

            if (number > (ulong.MaxValue - (ulong)(character - '0')) / 10)
            {
                return "number too large to fit in target type";
            }

            number = (number * 10) + (ulong)(character - '0');
        }

        return null;
    }
}

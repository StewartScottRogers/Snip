namespace Snip.Bat.Paging.Ranges;

/// <summary>
/// Parses a decimal line number the way Rust's <c>str::parse::&lt;usize&gt;</c> does on a 64-bit target, which bat
/// 0.27.0 calls for every number in a line range, and gives Rust's own error text when it fails.
/// </summary>
internal static class RustUnsignedInteger
{
    /// <summary>Rust's message for an empty string.</summary>
    internal const string EmptyMessage = "cannot parse integer from empty string";

    /// <summary>Rust's message for a character that is not a decimal digit.</summary>
    internal const string InvalidDigitMessage = "invalid digit found in string";

    /// <summary>Rust's message for a number past <see cref="ulong.MaxValue"/>.</summary>
    internal const string TooLargeMessage = "number too large to fit in target type";

    /// <summary>
    /// Parses <paramref name="text"/>: optional leading <c>+</c>, then ASCII decimal digits only.
    /// </summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="value">The number, or 0 when the text does not parse.</param>
    /// <param name="error">Rust's error text, or <see langword="null"/> when the text parses.</param>
    /// <returns><see langword="true"/> when the text parses.</returns>
    internal static bool TryParse(ReadOnlySpan<char> text, out ulong value, out string? error)
    {
        value = 0;
        error = text.IsEmpty ? EmptyMessage : ParseDigits(WithoutPlusSign(text), out value);
        if (error is not null)
        {
            value = 0;
        }

        return error is null;
    }

    private static ReadOnlySpan<char> WithoutPlusSign(ReadOnlySpan<char> text) =>
        text[0] == '+' && text.Length > 1 ? text[1..] : text;

    private static string? ParseDigits(ReadOnlySpan<char> digits, out ulong value)
    {
        value = 0;
        foreach (char digit in digits)
        {
            string? error = AppendDigit(ref value, digit);
            if (error is not null)
            {
                return error;
            }
        }

        return null;
    }

    private static string? AppendDigit(ref ulong value, char digit)
    {
        if (!char.IsAsciiDigit(digit))
        {
            return InvalidDigitMessage;
        }

        ulong next = unchecked((value * 10) + (ulong)(digit - '0'));
        if (value > ulong.MaxValue / 10 || next < value * 10)
        {
            return TooLargeMessage;
        }

        value = next;
        return null;
    }
}

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Reads an int from text as Miller's <c>lib.TryIntFromString</c> and <c>TryIntFromStringWithBase</c>
/// do: Go's <c>strconv.ParseInt</c> and then <c>ParseUint</c>, so <c>0x8000000000000000</c> through
/// <c>0xffffffffffffffff</c> (and unsigned decimals past the int range) wrap to negative ints.
/// Underscores are refused.
/// </summary>
internal static class MillerIntegerText
{
    /// <summary>Reads an int with the base taken from its prefix: <c>0x</c>, <c>0b</c>, <c>0o</c>, a leading <c>0</c> for octal, or decimal.</summary>
    /// <param name="text">The text.</param>
    /// <param name="value">The int read.</param>
    /// <returns><see langword="true"/> when the whole text is an int.</returns>
    public static bool TryParse(string text, out long value) => TryParse(text, 0, out value);

    /// <summary>Reads an int in <paramref name="numberBase"/> (2 to 36), or with the base taken from its prefix when it is 0.</summary>
    /// <param name="text">The text.</param>
    /// <param name="numberBase">The base: 0, or 2 to 36.</param>
    /// <param name="value">The int read.</param>
    /// <returns><see langword="true"/> when the whole text is an int in that base.</returns>
    public static bool TryParse(string text, long numberBase, out long value)
    {
        value = 0;
        int signLength = SignLength(text);
        return IsUsable(text, numberBase)
            && TryParseMagnitude(text.AsSpan(signLength), (int)numberBase, out ulong magnitude)
            && TryApplySign(text, signLength, magnitude, out value);
    }

    private static bool IsUsable(string text, long numberBase) =>
        !text.Contains('_', StringComparison.Ordinal) && numberBase is 0 or (>= 2 and <= 36);

    private static int SignLength(string text) => text.StartsWith('-') || text.StartsWith('+') ? 1 : 0;

    /// <summary>Go's ranges: a negative needs a magnitude up to 2^63, an explicit plus one up to the int maximum; an unsigned one wraps.</summary>
    private static bool TryApplySign(string text, int signLength, ulong magnitude, out long value)
    {
        bool negative = signLength == 1 && text[0] == '-';
        value = negative ? unchecked(-(long)magnitude) : unchecked((long)magnitude);
        ulong limit = signLength == 0 ? ulong.MaxValue : negative ? 1UL << 63 : long.MaxValue;
        return magnitude <= limit;
    }

    private static bool TryParseMagnitude(ReadOnlySpan<char> digits, int numberBase, out ulong magnitude)
    {
        magnitude = 0;
        if (digits.IsEmpty)
        {
            return false;
        }

        if (numberBase == 0)
        {
            (numberBase, int prefixLength) = TakePrefix(digits);
            digits = digits[prefixLength..];
        }

        foreach (char digit in digits)
        {
            int digitValue = DigitValue(digit);
            if (digitValue >= numberBase || magnitude > (ulong.MaxValue - (ulong)digitValue) / (ulong)numberBase)
            {
                return false;
            }

            magnitude = (magnitude * (ulong)numberBase) + (ulong)digitValue;
        }

        return true;
    }

    /// <summary>Go's base-0 rule: <c>0b</c>, <c>0o</c> and <c>0x</c> (either case) need a digit after them; any other leading 0 means octal.</summary>
    private static (int NumberBase, int PrefixLength) TakePrefix(ReadOnlySpan<char> digits)
    {
        if (digits[0] != '0')
        {
            return (10, 0);
        }

        char prefix = digits.Length >= 3 ? char.ToLowerInvariant(digits[1]) : '0';
        return prefix switch
        {
            'b' => (2, 2),
            'o' => (8, 2),
            'x' => (16, 2),
            _ => (8, 1),
        };
    }

    private static int DigitValue(char digit)
    {
        if (char.IsAsciiDigit(digit))
        {
            return digit - '0';
        }

        return char.IsAsciiLetter(digit) ? char.ToLowerInvariant(digit) - 'a' + 10 : int.MaxValue;
    }
}

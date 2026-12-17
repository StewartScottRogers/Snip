using System.Globalization;

namespace Snip.Miller.Options;

/// <summary>
/// Reads an integer flag value as Miller does (<c>--seed</c>, <c>--nr-progress-mod</c>,
/// <c>--records-per-batch</c>): an optional sign, then decimal digits or a <c>0x</c>,
/// <c>0b</c> or <c>0o</c> prefix and its digits. A value past 64 signed bits but within 64
/// unsigned bits wraps to a negative number (measured: <c>--seed 0xffffffffffffffff</c> is
/// accepted, <c>--records-per-batch 0xffffffffffffffff</c> is not positive).
/// </summary>
internal static class MillerIntegerText
{
    /// <summary>Tries to read <paramref name="text"/> as a Miller integer.</summary>
    public static bool TryParse(string text, out long value)
    {
        value = 0;
        bool negative = text.StartsWith('-');
        string unsigned = negative || text.StartsWith('+') ? text[1..] : text;
        if (!TryParseUnsigned(unsigned, out ulong magnitude))
        {
            return false;
        }

        value = unchecked((long)magnitude);
        value = negative ? -value : value;
        return true;
    }

    private static bool TryParseUnsigned(string text, out ulong magnitude)
    {
        magnitude = 0;
        if (text.Length > 2 && text[0] == '0' && char.IsAsciiLetter(text[1]))
        {
            return TryParseWithBase(text[2..], char.ToLowerInvariant(text[1]), out magnitude);
        }

        return text.All(char.IsAsciiDigit)
            && ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out magnitude);
    }

    private static bool TryParseWithBase(string digits, char prefix, out ulong magnitude)
    {
        magnitude = 0;
        int radix = prefix switch
        {
            'x' => 16,
            'b' => 2,
            'o' => 8,
            _ => 0,
        };
        return radix != 0 && digits.All(c => DigitOf(c) < radix) && TryAccumulate(digits, radix, out magnitude);
    }

    private static bool TryAccumulate(string digits, int radix, out ulong magnitude)
    {
        magnitude = 0;
        foreach (char c in digits)
        {
            ulong next = (magnitude * (ulong)radix) + (ulong)DigitOf(c);
            if ((next - (ulong)DigitOf(c)) / (ulong)radix != magnitude)
            {
                return false;
            }

            magnitude = next;
        }

        return true;
    }

    private static int DigitOf(char c)
    {
        int digit = "0123456789abcdef".IndexOf(char.ToLowerInvariant(c), StringComparison.Ordinal);
        return digit < 0 ? int.MaxValue : digit;
    }
}

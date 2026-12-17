namespace Snip.Duff;

/// <summary>
/// Reads <c>-l</c>'s value as duff 0.5.2 does with C's <c>strtoull(optarg, &amp;temp, 10)</c>: leading
/// white space, an optional sign, then decimal digits, ignoring whatever follows them. No digit
/// or a value past 64 bits is invalid; a minus sign negates the value modulo 2^64, which duff
/// then stores in a signed <c>off_t</c>.
/// </summary>
internal static class DuffSampleLimit
{
    /// <summary>Parses <paramref name="text"/> as <c>strtoull</c> does.</summary>
    /// <returns><see langword="true"/> when duff would accept the value.</returns>
    public static bool TryParse(string text, out long limit)
    {
        string unsigned = text.TrimStart(' ', '\t', '\n', '\v', '\f', '\r');
        bool negative = unsigned.StartsWith('-');
        if (negative || unsigned.StartsWith('+'))
        {
            unsigned = unsigned[1..];
        }

        bool valid = TryReadDigits(unsigned, 0, out ulong value);
        limit = unchecked((long)(negative ? 0 - value : value));
        return valid;
    }

    private static bool TryReadDigits(string text, int position, out ulong value)
    {
        value = 0;
        int start = position;
        bool overflow = false;
        for (; position < text.Length && char.IsAsciiDigit(text[position]); position++)
        {
            ulong digit = (ulong)(text[position] - '0');
            overflow |= value > (ulong.MaxValue - digit) / 10;
            value = unchecked((value * 10) + digit);
        }

        return position > start && !overflow;
    }
}

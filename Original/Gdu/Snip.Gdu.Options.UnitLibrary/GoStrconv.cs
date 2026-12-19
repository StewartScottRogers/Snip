namespace Snip.Gdu.Options;

/// <summary>
/// Go's <c>strconv.ParseInt(s, 0, 64)</c> and <c>strconv.ParseBool</c>, the parsers pflag uses for
/// gdu's int and bool flags, with Go's error text.
/// </summary>
internal static class GoStrconv
{
    private const string Digits = "0123456789abcdefghijklmnopqrstuvwxyz";

    private static readonly string[] TrueTexts = ["1", "t", "T", "TRUE", "true", "True"];
    private static readonly string[] FalseTexts = ["0", "f", "F", "FALSE", "false", "False"];

    /// <summary>Parses a bool as <c>strconv.ParseBool</c>; returns the error text on failure, else null.</summary>
    public static string? ParseBool(string text, out bool value)
    {
        value = TrueTexts.Contains(text);
        return value || FalseTexts.Contains(text) ? null : $"strconv.ParseBool: parsing {GoQuote.Quote(text)}: invalid syntax";
    }

    /// <summary>
    /// Parses an integer as <c>strconv.ParseInt(text, 0, 64)</c>: an optional sign, then a
    /// <c>0x</c>, <c>0o</c>, <c>0b</c> or leading <c>0</c> base prefix, with underscores between
    /// digits. Returns the error text on failure, else null.
    /// </summary>
    public static string? ParseInt(string text, out long value)
    {
        value = 0;
        bool negative = text.StartsWith('-');
        bool signed = negative || text.StartsWith('+');
        string? error = ParseUnsigned(signed ? text[1..] : text, out ulong magnitude) ?? CheckRange(magnitude, negative);
        if (error is not null)
        {
            return $"strconv.ParseInt: parsing {GoQuote.Quote(text)}: {error}";
        }

        value = negative ? (long)(0UL - magnitude) : (long)magnitude;
        return null;
    }

    /// <summary>Whether <paramref name="text"/> parses as <c>strconv.ParseUint(text, 0, 64)</c>: no sign, at most 2^64-1.</summary>
    public static bool IsUnsignedInt(string text) => ParseUnsigned(text, out _) is null;

    private static string? CheckRange(ulong magnitude, bool negative)
    {
        ulong largest = negative ? 1UL << 63 : long.MaxValue;
        return magnitude > largest ? "value out of range" : null;
    }

    private static string? ParseUnsigned(string text, out ulong value)
    {
        value = 0;
        (int radix, int start) = Base(text);
        if (start >= text.Length || !UnderscoresBetweenDigits(text, start))
        {
            return "invalid syntax";
        }

        string digits = text[start..].Replace("_", "", StringComparison.Ordinal);
        foreach (char character in digits)
        {
            string? error = AppendDigit(ref value, character, radix);
            if (error is not null)
            {
                return error;
            }
        }

        return null;
    }

    private static string? AppendDigit(ref ulong value, char character, int radix)
    {
        int digit = Digits.IndexOf(char.ToLowerInvariant(character), StringComparison.Ordinal);
        if (digit < 0 || digit >= radix)
        {
            return "invalid syntax";
        }

        UInt128 next = ((UInt128)value * (uint)radix) + (uint)digit;
        if (next > ulong.MaxValue)
        {
            return "value out of range";
        }

        value = (ulong)next;
        return null;
    }

    private static (int Radix, int Start) Base(string text)
    {
        if (text.Length < 2 || text[0] != '0')
        {
            return (10, 0);
        }

        return char.ToLowerInvariant(text[1]) switch
        {
            'x' => (16, 2),
            'o' => (8, 2),
            'b' => (2, 2),
            _ => (8, 1),
        };
    }

    private static bool UnderscoresBetweenDigits(string text, int start)
    {
        // Go's underscoreOK: an underscore follows a digit or the base prefix, and a digit follows it.
        for (int index = start; index < text.Length; index++)
        {
            if (text[index] == '_' && !UnderscoreAllowed(text, start, index))
            {
                return false;
            }
        }

        return true;
    }

    private static bool UnderscoreAllowed(string text, int start, int index)
    {
        bool afterDigitOrPrefix = index == start ? start > 0 : text[index - 1] != '_';
        bool beforeDigit = index + 1 < text.Length && text[index + 1] != '_';
        return afterDigitOrPrefix && beforeDigit;
    }
}

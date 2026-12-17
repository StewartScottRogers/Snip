using System.Globalization;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Reads a float from text as Miller's <c>lib.TryFloatFromString</c> does with Go's
/// <c>strconv.ParseFloat</c>: decimal and exponent forms with an optional sign, hexadecimal with a
/// <c>p</c> exponent, <c>inf</c>, <c>infinity</c> and <c>nan</c> in any case. Underscores, spaces and
/// values too big for a float are refused.
/// </summary>
internal static class MillerFloatText
{
    private static readonly HashSet<string> InfinityWords = new(["inf", "infinity"], StringComparer.OrdinalIgnoreCase);

    /// <summary>Reads a float.</summary>
    /// <param name="text">The text.</param>
    /// <param name="value">The float read.</param>
    /// <returns><see langword="true"/> when the whole text is a float.</returns>
    public static bool TryParse(string text, out double value)
    {
        value = 0;
        if (text.Contains('_', StringComparison.Ordinal))
        {
            return false;
        }

        if (TryParseSpecial(text, out value))
        {
            return true;
        }

        int bodyStart = SignLength(text);
        bool parsed = text.AsSpan(bodyStart).StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? TryParseHex(text, bodyStart, out value)
            : TryParseDecimal(text, bodyStart, out value);
        return parsed && !double.IsInfinity(value);
    }

    private static int SignLength(string text) => text.StartsWith('+') || text.StartsWith('-') ? 1 : 0;

    /// <summary>Go's <c>special</c>: <c>nan</c> without a sign, <c>inf</c> or <c>infinity</c> with an optional one.</summary>
    private static bool TryParseSpecial(string text, out double value)
    {
        value = double.NaN;
        if (text.Equals("nan", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        value = text.StartsWith('-') ? double.NegativeInfinity : double.PositiveInfinity;
        return InfinityWords.Contains(text[SignLength(text)..]);
    }

    private static bool TryParseDecimal(string text, int bodyStart, out double value)
    {
        value = 0;
        int position = bodyStart;
        int digitCount = CountDigits(text, ref position);
        if (position < text.Length && text[position] == '.')
        {
            position++;
            digitCount += CountDigits(text, ref position);
        }

        if (digitCount == 0 || !TrySkipExponent(text, ref position, 'e') || position != text.Length)
        {
            return false;
        }

        value = double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        return true;
    }

    /// <summary>Go's hexadecimal float: <c>0x</c>, hex digits with an optional point, and a <c>p</c> exponent that must be there.</summary>
    private static bool TryParseHex(string text, int bodyStart, out double value)
    {
        value = 0;
        int position = bodyStart + 2;
        (double mantissa, int digitCount, int fractionDigits) = ReadHexMantissa(text, ref position);
        int exponentStart = position + 1;
        if (!IsCompleteHex(text, ref position, digitCount))
        {
            return false;
        }

        int exponent = int.Parse(text.AsSpan(exponentStart), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        double magnitude = Math.ScaleB(mantissa, exponent - (4 * fractionDigits));
        value = text[0] == '-' ? -magnitude : magnitude;
        return true;
    }

    private static bool IsCompleteHex(string text, ref int position, int digitCount) =>
        digitCount > 0 && HasMarker(text, position, 'p') && TrySkipExponent(text, ref position, 'p') && position == text.Length;

    private static (double Mantissa, int DigitCount, int FractionDigits) ReadHexMantissa(string text, ref int position)
    {
        double mantissa = 0;
        int integerDigits = AccumulateHex(text, ref position, ref mantissa);
        int fractionDigits = 0;
        if (position < text.Length && text[position] == '.')
        {
            position++;
            fractionDigits = AccumulateHex(text, ref position, ref mantissa);
        }

        return (mantissa, integerDigits + fractionDigits, fractionDigits);
    }

    private static int AccumulateHex(string text, ref int position, ref double mantissa)
    {
        int start = position;
        while (position < text.Length && char.IsAsciiHexDigit(text[position]))
        {
            mantissa = (mantissa * 16) + Convert.ToInt32(text[position].ToString(), 16);
            position++;
        }

        return position - start;
    }

    private static int CountDigits(string text, ref int position)
    {
        int start = position;
        while (position < text.Length && char.IsAsciiDigit(text[position]))
        {
            position++;
        }

        return position - start;
    }

    /// <summary>Skips an exponent (<paramref name="marker"/> in either case, an optional sign, digits); a missing one is fine, a marker without digits is not.</summary>
    private static bool TrySkipExponent(string text, ref int position, char marker)
    {
        if (!HasMarker(text, position, marker))
        {
            return true;
        }

        position++;
        position += HasExponentSign(text, position) ? 1 : 0;
        return CountDigits(text, ref position) > 0;
    }

    private static bool HasMarker(string text, int position, char marker) =>
        position < text.Length && char.ToLowerInvariant(text[position]) == marker;

    private static bool HasExponentSign(string text, int position) =>
        position < text.Length && text[position] is '+' or '-';
}

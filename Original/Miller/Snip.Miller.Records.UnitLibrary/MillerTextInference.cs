using System.Globalization;

namespace Snip.Miller.Records;

/// <summary>
/// Infers a Miller value's type from text as mlr 6.24.0 does for field values: ints in decimal,
/// <c>0x</c> hex, <c>0b</c> binary and <c>0o</c> octal with an optional sign; decimal ints with a
/// leading zero as strings (with <c>-O</c> as octal, or decimal when they have an 8 or 9); floats in decimal and exponent
/// forms; a decimal int too big for 64 bits as a float; everything else as a string.
/// </summary>
internal static class MillerTextInference
{
    internal static MillerValue Infer(string text, bool leadingZeroIsOctal)
    {
        if (text.Length == 0)
        {
            return MillerValue.Empty;
        }

        ReadOnlySpan<char> body = text.AsSpan(SignLength(text));
        if (TryParsePrefixedInt(body, out long magnitude))
        {
            return MillerValue.FromInferredInt(text, Signed(text, magnitude));
        }

        if (IsDecimalDigits(body))
        {
            return InferDecimalDigits(text, body, leadingZeroIsOctal);
        }

        return IsFloatSyntax(body) ? InferFloat(text) : MillerValue.FromString(text);
    }

    private static int SignLength(ReadOnlySpan<char> text) => text.Length > 0 && text[0] is '+' or '-' ? 1 : 0;

    private static long Signed(string text, long magnitude) => text[0] == '-' ? unchecked(-magnitude) : magnitude;

    private static bool TryParsePrefixedInt(ReadOnlySpan<char> body, out long magnitude)
    {
        magnitude = 0;
        return body.Length > 2 && body[0] == '0' && TryParseRadixDigits(body[2..], char.ToLowerInvariant(body[1]), out magnitude);
    }

    private static bool TryParseRadixDigits(ReadOnlySpan<char> digits, char prefix, out long magnitude)
    {
        magnitude = 0;
        return prefix switch
        {
            'x' => TryParseHex(digits, out magnitude),
            'b' => TryParseMagnitude(digits, 2, out magnitude),
            'o' => TryParseMagnitude(digits, 8, out magnitude),
            _ => false,
        };
    }

    private static bool TryParseHex(ReadOnlySpan<char> digits, out long magnitude)
    {
        bool parsed = ulong.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong hex);
        magnitude = unchecked((long)hex);
        return parsed;
    }

    private static bool TryParseMagnitude(ReadOnlySpan<char> digits, int radix, out long magnitude)
    {
        magnitude = 0;
        foreach (char digit in digits)
        {
            int digitValue = digit - '0';
            if (digitValue < 0 || digitValue >= radix || magnitude > (long.MaxValue - digitValue) / radix)
            {
                return false;
            }

            magnitude = (magnitude * radix) + digitValue;
        }

        return true;
    }

    private static MillerValue InferDecimalDigits(string text, ReadOnlySpan<char> body, bool leadingZeroIsOctal)
    {
        if (body.Length == 1 || body[0] != '0')
        {
            return InferDecimal(text);
        }

        if (!leadingZeroIsOctal)
        {
            return MillerValue.FromString(text);
        }

        return body.ContainsAnyInRange('8', '9') ? InferDecimal(text) : InferOctal(text, body);
    }

    /// <summary>Reads digits from 0 to 7 as octal; a number that does not fit 64 bits with its sign is a string, not a float as a decimal one is.</summary>
    private static MillerValue InferOctal(string text, ReadOnlySpan<char> digits)
    {
        Int128 magnitude = 0;
        foreach (char digit in digits)
        {
            magnitude = (magnitude * 8) + (digit - '0');
            if (magnitude > (Int128)long.MaxValue + 1)
            {
                return MillerValue.FromString(text);
            }
        }

        Int128 value = text[0] == '-' ? -magnitude : magnitude;
        return value <= long.MaxValue ? MillerValue.FromInferredInt(text, (long)value) : MillerValue.FromString(text);
    }

    private static MillerValue InferDecimal(string text) =>
        long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value)
            ? MillerValue.FromInferredInt(text, value)
            : InferFloat(text);

    private static MillerValue InferFloat(string text)
    {
        double value = double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        return double.IsInfinity(value) ? MillerValue.FromString(text) : MillerValue.FromInferredFloat(text, value);
    }

    private static bool IsDecimalDigits(ReadOnlySpan<char> body) => body.Length > 0 && !body.ContainsAnyExceptInRange('0', '9');

    private static bool IsFloatSyntax(ReadOnlySpan<char> body)
    {
        int at = CountDigits(body, 0);
        int mantissaDigits = at;
        if (at < body.Length && body[at] == '.')
        {
            int fractionDigits = CountDigits(body, at + 1);
            mantissaDigits += fractionDigits;
            at += 1 + fractionDigits;
        }

        return mantissaDigits > 0 && (at == body.Length || IsExponent(body[at..]));
    }

    private static bool IsExponent(ReadOnlySpan<char> exponent)
    {
        ReadOnlySpan<char> afterMarker = exponent[1..];
        return char.ToLowerInvariant(exponent[0]) == 'e' && IsDecimalDigits(afterMarker[SignLength(afterMarker)..]);
    }

    private static int CountDigits(ReadOnlySpan<char> text, int start)
    {
        int end = start;
        while (end < text.Length && char.IsAsciiDigit(text[end]))
        {
            end++;
        }

        return end - start;
    }
}

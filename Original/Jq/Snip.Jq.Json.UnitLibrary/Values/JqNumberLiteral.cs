using System.Globalization;
using System.Text;

namespace Snip.Jq.Json.Values;

/// <summary>
/// Reads a JSON number literal into decNumber's canonical text, as jq-1.8.2 prints it: the
/// coefficient without leading zeros, plain notation while the exponent is at most zero and the
/// adjusted exponent at least -6, scientific (<c>1.5E+3</c>) otherwise. Written from measurement.
/// </summary>
internal static class JqNumberLiteral
{
    private const long LargestAdjustedExponent = 999_999_999;
    private const long ExponentCeiling = 1_000_000_000_000_000;
    private const int LongestSpecialWord = 8;

    // jq reads every nan, "-nan" included, with its sign bit clear; double.NaN has it set.
    private const ulong PositiveNanBits = 0x7FF8_0000_0000_0000;

    private static readonly string[] NotANumberWords = ["nan", "snan"];
    private static readonly string[] InfinityWords = ["inf", "infinity"];

    public static JqNumber? Parse(ReadOnlySpan<byte> token)
    {
        int signLength = SignLength(token);
        bool negative = signLength == 1 && token[0] == (byte)'-';
        ReadOnlySpan<byte> text = token[signLength..];
        return ParseSpecial(text, negative) ?? ParseDecimal(text, negative);
    }

    private static int SignLength(ReadOnlySpan<byte> text)
    {
        return !text.IsEmpty && "+-".Contains((char)text[0], StringComparison.Ordinal) ? 1 : 0;
    }

    private static JqNumber? ParseSpecial(ReadOnlySpan<byte> text, bool negative)
    {
        string word = text.Length > LongestSpecialWord ? string.Empty : Encoding.ASCII.GetString(text).ToLowerInvariant();
        if (NotANumberWords.Contains(word))
        {
            return new JqNumber(BitConverter.UInt64BitsToDouble(PositiveNanBits));
        }

        return InfinityWords.Contains(word) ? Infinity(negative) : null;
    }

    private static JqNumber Infinity(bool negative)
    {
        return new JqNumber(negative ? double.NegativeInfinity : double.PositiveInfinity);
    }

    private static JqNumber? ParseDecimal(ReadOnlySpan<byte> text, bool negative)
    {
        StringBuilder digits = new();
        int index = ReadCoefficient(text, digits, out int fractionDigits);
        if (digits.Length == 0 || !TryReadExponent(text[index..], out long exponent))
        {
            return null;
        }

        string coefficient = digits.ToString().TrimStart('0');
        return FromParts(coefficient.Length == 0 ? "0" : coefficient, exponent - fractionDigits, negative);
    }

    private static JqNumber FromParts(string coefficient, long exponent, bool negative)
    {
        long adjusted = exponent + coefficient.Length - 1;
        if (coefficient != "0" && adjusted > LargestAdjustedExponent)
        {
            return Infinity(negative);
        }

        string sign = negative ? "-" : string.Empty;
        return JqNumber.FromCanonicalLiteral(sign + Canonical(coefficient, exponent, adjusted));
    }

    private static int ReadCoefficient(ReadOnlySpan<byte> text, StringBuilder digits, out int fractionDigits)
    {
        fractionDigits = 0;
        bool sawPoint = false;
        int index = 0;
        for (; index < text.Length; index++)
        {
            byte character = text[index];
            if (char.IsAsciiDigit((char)character))
            {
                digits.Append((char)character);
                fractionDigits += sawPoint ? 1 : 0;
            }
            else if (character == (byte)'.' && !sawPoint)
            {
                sawPoint = true;
            }
            else
            {
                break;
            }
        }

        return index;
    }

    private static bool TryReadExponent(ReadOnlySpan<byte> text, out long exponent)
    {
        exponent = 0;
        if (text.IsEmpty)
        {
            return true;
        }

        return (text[0] | 0x20) == (byte)'e' && TryReadSignedExponent(text[1..], out exponent);
    }

    private static bool TryReadSignedExponent(ReadOnlySpan<byte> signed, out long exponent)
    {
        exponent = 0;
        int signLength = SignLength(signed);
        ReadOnlySpan<byte> digits = signed[signLength..];
        if (digits.IsEmpty || digits.ContainsAnyExceptInRange((byte)'0', (byte)'9'))
        {
            return false;
        }

        exponent = ExponentValue(digits) * (signLength == 1 && signed[0] == (byte)'-' ? -1 : 1);
        return true;
    }

    private static long ExponentValue(ReadOnlySpan<byte> digits)
    {
        long value = 0;
        foreach (byte digit in digits)
        {
            value = Math.Min((value * 10) + (digit - '0'), ExponentCeiling);
        }

        return value;
    }

    private static string Canonical(string coefficient, long exponent, long adjusted)
    {
        if (exponent <= 0 && adjusted >= -6)
        {
            return Plain(coefficient, (int)exponent);
        }

        string mantissa = coefficient.Length > 1 ? coefficient[..1] + "." + coefficient[1..] : coefficient;
        string exponentSign = adjusted >= 0 ? "+" : "-";
        return mantissa + "E" + exponentSign + Math.Abs(adjusted).ToString(CultureInfo.InvariantCulture);
    }

    private static string Plain(string coefficient, int exponent)
    {
        if (exponent == 0)
        {
            return coefficient;
        }

        int point = coefficient.Length + exponent;
        return point > 0
            ? coefficient[..point] + "." + coefficient[point..]
            : "0." + new string('0', -point) + coefficient;
    }
}

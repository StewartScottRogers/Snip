using System.Globalization;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// How jq-1.8.2 compares two numbers (<c>jvp_number_cmp</c>, measured): two that still have their literals are compared
/// as exact decimals, so <c>9007199254740993</c> is greater than <c>9007199254740992</c> although both have the same
/// double; a computed number is compared as a double with any other.
/// </summary>
internal static class JqNumberComparison
{
    /// <summary>Compares two numbers, neither of them not-a-number.</summary>
    /// <returns>Negative, zero or positive as <paramref name="left"/> is less than, equal to or greater than <paramref name="right"/>.</returns>
    public static int Compare(JqNumber left, JqNumber right)
    {
        // Rounding to a double never swaps two decimals, so only equal doubles need their literals read.
        int order = left.Value.CompareTo(right.Value);
        return order != 0 ? order : CompareLiterals(left.Literal, right.Literal);
    }

    /// <summary>Gets whether two numbers are equal. Not-a-number equals nothing, itself included.</summary>
    public static bool AreEqual(JqNumber left, JqNumber right) =>
        left.Value == right.Value && CompareLiterals(left.Literal, right.Literal) == 0;

    private static int CompareLiterals(string? left, string? right)
    {
        if (left is null || right is null || string.Equals(left, right, StringComparison.Ordinal))
        {
            return 0;
        }

        Decimal first = Decimal.Read(left);
        Decimal second = Decimal.Read(right);
        return first.Sign != second.Sign
            ? first.Sign.CompareTo(second.Sign)
            : first.Sign * CompareMagnitudes(first, second);
    }

    private static int CompareMagnitudes(Decimal left, Decimal right)
    {
        int order = left.AdjustedExponent.CompareTo(right.AdjustedExponent);
        return order != 0 ? order : Math.Sign(string.CompareOrdinal(left.Digits, right.Digits));
    }

    // A literal as its sign (0 for a zero), the power of ten of its first significant digit and its significant digits.
    private readonly record struct Decimal(int Sign, long AdjustedExponent, string Digits)
    {
        // Reads decNumber's canonical text, which JqNumber.Literal holds: -12.50, 0.001 or 1.5E+3.
        public static Decimal Read(string literal)
        {
            string[] parts = literal.TrimStart('-').Split('E');
            long exponent = parts.Length == 1 ? 0 : long.Parse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            int point = parts[0].IndexOf('.', StringComparison.Ordinal);
            int integerDigits = point < 0 ? parts[0].Length : point;
            string digits = parts[0].Replace(".", string.Empty, StringComparison.Ordinal);
            string significant = digits.TrimStart('0');
            if (significant.Length == 0)
            {
                return new Decimal(0, 0, string.Empty);
            }

            long adjusted = exponent + integerDigits - 1 - (digits.Length - significant.Length);
            return new Decimal(literal.StartsWith('-') ? -1 : 1, adjusted, significant.TrimEnd('0'));
        }
    }
}

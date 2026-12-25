using System.Globalization;
using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Analysis;

/// <summary>Compares names in natural order as gdu does through maruel/natural 1.3.0's <c>Compare</c>: a run of digits in both names compares by its number, everything else byte by byte (<see cref="PathBytes"/>).</summary>
public static class NaturalOrder
{
    /// <summary>Compares two names in natural order.</summary>
    /// <param name="first">The first name.</param>
    /// <param name="second">The second name.</param>
    /// <returns>Less than zero when <paramref name="first"/> sorts first, zero when they are equal, greater than zero otherwise.</returns>
    public static int Compare(string first, string second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return Compare(PathBytes.Of(first), PathBytes.Of(second));
    }

    private static int Compare(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        while (true)
        {
            int prefix = CommonPrefix(first, second);
            first = first[prefix..];
            second = second[prefix..];
            if (first.Length == 0)
            {
                return -second.Length;
            }

            if (!SkipEqualNumbers(ref first, ref second, out int result))
            {
                return result;
            }
        }
    }

    // Compares the runs of digits both texts start with; skips them when they are equal and both texts go on past them.
    private static bool SkipEqualNumbers(ref ReadOnlySpan<byte> first, ref ReadOnlySpan<byte> second, out int result)
    {
        int firstDigits = Digits(first);
        int secondDigits = Digits(second);
        result = CompareNumberRuns(first, second, firstDigits, secondDigits);
        if (result != 0)
        {
            return false;
        }

        if (BothGoOnPastNumbers(first, second, firstDigits, secondDigits))
        {
            first = first[firstDigits..];
            second = second[secondDigits..];
            return true;
        }

        result = first.SequenceCompareTo(second);
        return false;
    }

    private static int CompareNumberRuns(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second, int firstDigits, int secondDigits) =>
        firstDigits > 0 && secondDigits > 0 ? CompareNumbers(first[..firstDigits], second[..secondDigits]) : 0;

    private static bool BothGoOnPastNumbers(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second, int firstDigits, int secondDigits) =>
        firstDigits > 0 && secondDigits > 0 && firstDigits < first.Length && secondDigits < second.Length;

    // Go's int(an - bn) on uint64 values: the wrapped difference read as signed, kept for its sign.
    private static int CompareNumbers(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        bool bothParse = ulong.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out ulong firstNumber)
            & ulong.TryParse(second, NumberStyles.None, CultureInfo.InvariantCulture, out ulong secondNumber);
        return bothParse ? Math.Sign(unchecked((long)(firstNumber - secondNumber))) : CompareNumericText(first, second);
    }

    private static int CompareNumericText(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        first = TrimLeadingZeros(first);
        second = TrimLeadingZeros(second);
        return first.Length != second.Length ? first.Length - second.Length : first.SequenceCompareTo(second);
    }

    private static ReadOnlySpan<byte> TrimLeadingZeros(ReadOnlySpan<byte> digits)
    {
        int firstNonZero = digits.IndexOfAnyExcept((byte)'0');
        return firstNonZero < 0 ? digits[^1..] : digits[firstNonZero..];
    }

    private static int CommonPrefix(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
    {
        int shorter = Math.Min(first.Length, second.Length);
        int index = 0;
        while (index < shorter && first[index] == second[index] && !char.IsAsciiDigit((char)first[index]))
        {
            index++;
        }

        return index;
    }

    private static int Digits(ReadOnlySpan<byte> text)
    {
        int firstNonDigit = text.IndexOfAnyExceptInRange((byte)'0', (byte)'9');
        return firstNonDigit < 0 ? text.Length : firstNonDigit;
    }
}

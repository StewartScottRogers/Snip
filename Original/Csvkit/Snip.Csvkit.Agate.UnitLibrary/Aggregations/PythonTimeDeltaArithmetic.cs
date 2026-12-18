using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>
/// The <c>datetime.timedelta</c> arithmetic agate's <c>Sum</c> and <c>Mean</c> do, from CPython 3.14's
/// <c>Lib/_pydatetime.py</c>: <c>__add__</c>, <c>__truediv__</c> by an <c>int</c> and <c>total_seconds</c>.
/// </summary>
public static class PythonTimeDeltaArithmetic
{
    private const long MicrosecondsPerSecond = 1_000_000;
    private const long MicrosecondsPerDay = 86_400 * MicrosecondsPerSecond;

    /// <summary>Ports <c>timedelta.__add__</c>: the fields added and normalised.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The sum.</returns>
    /// <exception cref="PythonException"><c>OverflowError</c> past 999999999 days.</exception>
    public static PythonTimeDelta Add(PythonTimeDelta left, PythonTimeDelta right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return new PythonTimeDelta(left.Days + right.Days, (long)left.Seconds + right.Seconds, (long)left.Microseconds + right.Microseconds);
    }

    /// <summary>
    /// Ports <c>timedelta.__truediv__</c> by an <c>int</c>: <c>timedelta(0, 0, _divide_and_round(usec, other))</c>, the
    /// microseconds divided and rounded half to even.
    /// </summary>
    /// <param name="dividend">The timedelta.</param>
    /// <param name="divisor">The divisor, at least 1.</param>
    /// <returns>The quotient.</returns>
    public static PythonTimeDelta Divide(PythonTimeDelta dividend, int divisor)
    {
        BigInteger quotient = DivideAndRound(TotalMicroseconds(dividend), divisor);
        BigInteger days = FloorDivide(quotient, MicrosecondsPerDay, out BigInteger microseconds);
        return new PythonTimeDelta((long)days, 0, (long)microseconds);
    }

    /// <summary>
    /// Ports <c>timedelta.total_seconds</c>: <c>((days * 86400 + seconds) * 10**6 + microseconds) / 10**6</c>, a true
    /// division correctly rounded to a float.
    /// </summary>
    /// <param name="value">The timedelta.</param>
    /// <returns>The seconds.</returns>
    public static double TotalSeconds(PythonTimeDelta value)
    {
        BigInteger total = TotalMicroseconds(value);
        BigInteger whole = BigInteger.DivRem(BigInteger.Abs(total), MicrosecondsPerSecond, out BigInteger fraction);
        string text = (total.Sign < 0 ? "-" : string.Empty) + whole.ToString(System.Globalization.CultureInfo.InvariantCulture) + "." + ((long)fraction).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
        return double.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary><c>timedelta._to_microseconds</c>.</summary>
    private static BigInteger TotalMicroseconds(PythonTimeDelta value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return ((BigInteger)value.Days * MicrosecondsPerDay) + ((BigInteger)value.Seconds * MicrosecondsPerSecond) + value.Microseconds;
    }

    /// <summary><c>_divide_and_round(a, b)</c> for a positive <paramref name="divisor"/>: floor division, rounded half to even.</summary>
    private static BigInteger DivideAndRound(BigInteger dividend, BigInteger divisor)
    {
        BigInteger quotient = FloorDivide(dividend, divisor, out BigInteger remainder);
        int half = (remainder * 2).CompareTo(divisor);
        return half > 0 || (half == 0 && !quotient.IsEven) ? quotient + 1 : quotient;
    }

    private static BigInteger FloorDivide(BigInteger dividend, BigInteger divisor, out BigInteger remainder)
    {
        BigInteger quotient = BigInteger.DivRem(dividend, divisor, out remainder);
        if (remainder.Sign < 0)
        {
            quotient--;
            remainder += divisor;
        }

        return quotient;
    }
}

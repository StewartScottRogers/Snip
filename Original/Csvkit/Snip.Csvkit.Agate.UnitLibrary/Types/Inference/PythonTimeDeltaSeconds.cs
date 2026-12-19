using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.TimeParse;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Inference;

/// <summary>
/// CPython 3.14's <c>datetime.timedelta(seconds=seconds)</c> as the C module builds it
/// (<c>Modules/_datetimemodule.c</c>, <c>delta_new</c>, <c>accum</c> and <c>microseconds_to_delta_ex</c>),
/// for the <c>int</c> or <c>float</c> seconds pytimeparse returns.
/// </summary>
internal static class PythonTimeDeltaSeconds
{
    private const long MicrosecondsPerSecond = 1_000_000;
    private const long MicrosecondsPerDay = 86_400_000_000;

    /// <summary>
    /// Ports <c>delta_new</c> with only <c>seconds</c>: <c>accum</c> adds the seconds' whole microseconds and
    /// keeps the fraction left over, which is rounded half to even on the sum's parity; then
    /// <c>microseconds_to_delta_ex</c> normalises the sum.
    /// </summary>
    /// <param name="seconds">The seconds, a Python <c>int</c> or <c>float</c>.</param>
    /// <returns>The timedelta.</returns>
    /// <exception cref="PythonException">
    /// <c>OverflowError</c> for an infinite float, for days past a C <c>int</c>, or for days past 999999999.
    /// </exception>
    internal static PythonTimeDelta FromSeconds(PyTimeParseSeconds seconds)
    {
        if (seconds.IsInteger)
        {
            return ToDelta(seconds.Integer * MicrosecondsPerSecond);
        }

        (BigInteger sum, double leftover) = AccumulateFloat(seconds.Float);
        return ToDelta(sum + RoundLeftover(sum, leftover));
    }

    /// <summary>
    /// <c>accum</c> for a float: <c>modf</c> splits it; the whole part times 1000000 is exact, and the
    /// fraction times 1000000 is split again into whole microseconds and what is left over.
    /// </summary>
    private static (BigInteger Sum, double Leftover) AccumulateFloat(double value)
    {
        double intpart = Math.Truncate(value);
        double fracpart = value - intpart;
        BigInteger sum = LongFromDouble(intpart) * MicrosecondsPerSecond;
        double dnum = MicrosecondsPerSecond * fracpart;
        double wholeMicroseconds = Math.Truncate(dnum);
        return (sum + (BigInteger)wholeMicroseconds, dnum - wholeMicroseconds);
    }

    /// <summary><c>PyLong_FromDouble</c>: an infinity raises <c>OverflowError</c>.</summary>
    private static BigInteger LongFromDouble(double value) =>
        double.IsInfinity(value)
            ? throw new PythonException("OverflowError", "cannot convert float infinity to integer")
            : (BigInteger)value;

    /// <summary>
    /// <c>delta_new</c>'s rounding of <c>leftover_us</c>: <c>round()</c> (half away from zero), but exactly
    /// halfway it rounds so the total is even: <c>2.0 * round((leftover_us + x_is_odd) * 0.5) - x_is_odd</c>.
    /// </summary>
    private static BigInteger RoundLeftover(BigInteger sum, double leftover)
    {
        double wholeMicroseconds = Math.Round(leftover, MidpointRounding.AwayFromZero);
        if (Math.Abs(wholeMicroseconds - leftover) == 0.5)
        {
            double xIsOdd = sum.IsEven ? 0.0 : 1.0;
            wholeMicroseconds = (2.0 * Math.Round((leftover + xIsOdd) * 0.5, MidpointRounding.AwayFromZero)) - xIsOdd;
        }

        return (BigInteger)wholeMicroseconds;
    }

    /// <summary>
    /// <c>microseconds_to_delta_ex</c>: floor-divides into days, seconds and microseconds; days that do not
    /// fit a C <c>int</c> raise <c>PyLong_AsInt</c>'s <c>OverflowError</c>, and <c>new_delta</c> checks the
    /// day range.
    /// </summary>
    private static PythonTimeDelta ToDelta(BigInteger microseconds)
    {
        BigInteger days = BigInteger.DivRem(microseconds, MicrosecondsPerDay, out BigInteger remainder);
        if (remainder.Sign < 0)
        {
            days--;
            remainder += MicrosecondsPerDay;
        }

        if (days < int.MinValue || days > int.MaxValue)
        {
            throw new PythonException("OverflowError", "Python int too large to convert to C int");
        }

        return new PythonTimeDelta((long)days, 0, (long)remainder);
    }
}

using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// Python's <c>datetime.timedelta</c> (CPython 3.14 <c>Lib/_pydatetime.py</c>, class <c>timedelta</c>),
/// normalised as Python normalises it: <see cref="Seconds"/> in [0, 86399] and
/// <see cref="Microseconds"/> in [0, 999999], so only <see cref="Days"/> carries the sign.
/// </summary>
public sealed record PythonTimeDelta
{
    private const long MicrosecondsPerSecond = 1_000_000;
    private const long SecondsPerDay = 86_400;
    private const long MaxDays = 999_999_999;

    /// <summary>Ports <c>timedelta.__new__(days, seconds, microseconds)</c> for whole numbers.</summary>
    /// <param name="days">The days.</param>
    /// <param name="seconds">The seconds.</param>
    /// <param name="microseconds">The microseconds.</param>
    /// <exception cref="PythonException"><c>OverflowError</c> when the days pass 999999999 either way.</exception>
    public PythonTimeDelta(long days, long seconds, long microseconds)
    {
        BigInteger total = (((BigInteger)days * SecondsPerDay) + seconds) * MicrosecondsPerSecond + microseconds;
        BigInteger totalSeconds = FloorDivide(total, MicrosecondsPerSecond, out BigInteger micros);
        BigInteger wholeDays = FloorDivide(totalSeconds, SecondsPerDay, out BigInteger secs);
        if (BigInteger.Abs(wholeDays) > MaxDays)
        {
            throw new PythonException("OverflowError", string.Create(CultureInfo.InvariantCulture, $"days={wholeDays}; must have magnitude <= {MaxDays}"));
        }

        Days = (long)wholeDays;
        Seconds = (int)secs;
        Microseconds = (int)micros;
    }

    /// <summary>Gets the days, which carry the sign (<c>timedelta.days</c>).</summary>
    public long Days { get; }

    /// <summary>Gets the seconds, 0 to 86399 (<c>timedelta.seconds</c>).</summary>
    public int Seconds { get; }

    /// <summary>Gets the microseconds, 0 to 999999 (<c>timedelta.microseconds</c>).</summary>
    public int Microseconds { get; }

    /// <summary>
    /// Ports <c>timedelta.__str__</c>: <c>H:MM:SS</c>, preceded by <c>"%d day%s, "</c> when there are
    /// days and followed by <c>.ffffff</c> when there are microseconds.
    /// </summary>
    /// <returns>Python's <c>str()</c> of the timedelta, such as <c>-1 day, 23:59:59.999999</c>.</returns>
    public override string ToString()
    {
        int hours = Seconds / 3600;
        int minutes = Seconds % 3600 / 60;
        string text = string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:D2}:{Seconds % 60:D2}");
        if (Days != 0)
        {
            string plural = Math.Abs(Days) != 1 ? "s" : string.Empty;
            text = string.Create(CultureInfo.InvariantCulture, $"{Days} day{plural}, ") + text;
        }

        return Microseconds == 0 ? text : text + string.Create(CultureInfo.InvariantCulture, $".{Microseconds:D6}");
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

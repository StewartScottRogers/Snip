using System.Globalization;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>xlrd 2.0.2's <c>xldate_as_datetime</c> (<c>xldate.py</c> lines 124-159).</summary>
internal static class XlsDates
{
    private const double MillisecondsPerDay = 86400000.0;
    private const double MaximumDays = 999999999;

    private static readonly DateTime Epoch1904 = new(1904, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
    private static readonly DateTime Epoch1900 = new(1899, 12, 31, 0, 0, 0, DateTimeKind.Unspecified);

    /// <summary>Converts Excel's days since its epoch, to the nearest millisecond, half to even.</summary>
    /// <param name="days">The days, whose fraction is the time of day.</param>
    /// <param name="from1904">Whether day 0 is 1904-01-01; otherwise day 60 is the 1900-02-29 that never was.</param>
    /// <returns>The date and time.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> or <c>OverflowError</c> as CPython raises them.</exception>
    public static DateTime ToDateTime(double days, bool from1904)
    {
        if (double.IsNaN(days))
        {
            throw new PythonException("ValueError", "cannot convert float NaN to integer");
        }

        if (double.IsInfinity(days))
        {
            throw new PythonException("OverflowError", "cannot convert float infinity to integer");
        }

        double wholeDays = Math.Truncate(days);
        CheckDays(wholeDays);
        double milliseconds = Math.Round((days - wholeDays) * MillisecondsPerDay);
        long ticks = Epoch(days, from1904).Ticks + ((long)wholeDays * TimeSpan.TicksPerDay) + ((long)milliseconds * TimeSpan.TicksPerMillisecond);
        return ticks >= 0 && ticks <= DateTime.MaxValue.Ticks
            ? new DateTime(ticks, DateTimeKind.Unspecified)
            : throw new PythonException("OverflowError", "date value out of range");
    }

    private static DateTime Epoch(double days, bool from1904)
    {
        if (from1904)
        {
            return Epoch1904;
        }

        return days < 60 ? Epoch1900 : Epoch1900.AddDays(-1);
    }

    /// <summary><c>timedelta(days)</c>'s range: past a C int, then past 999,999,999 days.</summary>
    private static void CheckDays(double wholeDays)
    {
        if (wholeDays is > int.MaxValue or < int.MinValue)
        {
            throw new PythonException("OverflowError", "Python int too large to convert to C int");
        }

        if (Math.Abs(wholeDays) > MaximumDays)
        {
            throw new PythonException("OverflowError", string.Create(CultureInfo.InvariantCulture, $"days={wholeDays:F0}; must have magnitude <= 999999999"));
        }
    }
}

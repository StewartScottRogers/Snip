using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;

/// <summary>parsedatetime 2.6's <c>Calendar._evalDT</c> (<c>__init__.py</c> lines 1016-1066).</summary>
public sealed partial class ParseDateTimeCalendar
{
    /// <summary>
    /// <c>_evalDT(datetimeString, sourceTime)</c>: with no <paramref name="sourceTime"/>, the stripped
    /// text read as an RFC 822 date (year, month and day accuracy, and hour, minute and second when
    /// all three are non-zero), else as a W3C-DTF date (all six accuracies), else
    /// <c>time.localtime()</c>. Reads <see cref="CurrentContext"/>, so it runs inside
    /// <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="datetimeString">The text to read.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The source time.</returns>
    /// <exception cref="Csv.PythonException">
    /// <c>RuntimeError</c> outside a context; <c>IndexError</c> for blank text;
    /// <c>TypeError</c> for a W3C-DTF Julian day; <c>OverflowError</c> for a field past a C int.
    /// </exception>
    public PythonStructTime EvalDT(string datetimeString, PythonStructTime? sourceTime)
    {
        ParseDateTimeContext context = CurrentContext;
        string s = PythonStrings.Strip(datetimeString);
        sourceTime ??= EvalRfc822(s, context);
        if (sourceTime is null)
        {
            sourceTime = FeedparserDates.ParseDateW3dtf(s, Ptc.TimeProvider);
            if (sourceTime is not null)
            {
                context.UpdateAccuracy(
                    ParseDateTimeContext.AccuracyYear, ParseDateTimeContext.AccuracyMonth, ParseDateTimeContext.AccuracyDay,
                    ParseDateTimeContext.AccuracyHour, ParseDateTimeContext.AccuracyMinute, ParseDateTimeContext.AccuracySecond);
            }
        }

        return sourceTime ?? PythonStructTime.LocalTime(Ptc.TimeProvider);
    }

    /// <summary>Lines 1039-1050: <c>_parse_date_rfc822(s)</c> and the accuracy it gives.</summary>
    private static PythonStructTime? EvalRfc822(string s, ParseDateTimeContext context)
    {
        if (FeedparserDates.ParseDateRfc822(s) is not (PythonStructTime time, _))
        {
            return null;
        }

        context.UpdateAccuracy(ParseDateTimeContext.AccuracyYear, ParseDateTimeContext.AccuracyMonth, ParseDateTimeContext.AccuracyDay);
        if (time.Hour != 0 && time.Minute != 0 && time.Second != 0)
        {
            context.UpdateAccuracy(ParseDateTimeContext.AccuracyHour, ParseDateTimeContext.AccuracyMinute, ParseDateTimeContext.AccuracySecond);
        }

        return time;
    }
}

using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;

/// <summary>
/// parsedatetime 2.6's time parsing: <c>Calendar._evalTimeStr</c>, <c>_evalMeridian</c> and
/// <c>_evalTimeStd</c> (<c>__init__.py</c> lines 1180-1261) and the partial parses that call them,
/// <c>_partialParseTimeStr</c>, <c>_partialParseMeridian</c> and <c>_partialParseTimeStd</c>
/// (lines 1605-1729).
/// </summary>
public sealed partial class ParseDateTimeCalendar
{
    /// <summary>
    /// <c>_partialParseTimeStr(s, sourceTime)</c> (lines 1605-1641): the first <c>CRE_TIME</c> word
    /// (<c>noon</c>, <c>midnight</c> and the other <c>re_sources</c>), or the whole text when it is a
    /// <c>re_values['now']</c> entry, evaluated by <see cref="EvalTimeStr"/>. The remaining text is
    /// <c>'%s %s' % (chunk1, chunk2)</c>, or <c>''</c> when the whole text was taken.
    /// </summary>
    /// <param name="s">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The remaining text, the source time and whether anything matched.</returns>
    public (string Remaining, PythonStructTime? SourceTime, bool Matched) PartialParseTimeStr(string s, PythonStructTime? sourceTime)
    {
        string? parseStr = null;
        Match m = Ptc.Compiled("CRE_TIME").Match(s);
        if (m.Success && m.Value != s)
        {
            parseStr = m.Value;
            s = $"{s[..m.Index]} {s[(m.Index + m.Length)..]}";
        }
        else if (m.Success || Ptc.Locale.ReValuesNow.Contains(s))
        {
            parseStr = s;
            s = string.Empty;
        }

        if (string.IsNullOrEmpty(parseStr))
        {
            return (s, sourceTime, false);
        }

        return (s, EvalTimeStr(parseStr, sourceTime), true);
    }

    /// <summary>
    /// <c>_partialParseMeridian(s, sourceTime)</c> (lines 1643-1686): the first <c>CRE_TIMEHMS2</c>
    /// match, rebuilt as <c>hours[:minutes[:seconds]] meridian</c> and evaluated by
    /// <see cref="EvalMeridian"/>. The remaining text is the text before and after the whole match
    /// (its leading separator included) joined by one space.
    /// </summary>
    /// <param name="s">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The remaining text, the source time and whether anything matched.</returns>
    public (string Remaining, PythonStructTime? SourceTime, bool Matched) PartialParseMeridian(string s, PythonStructTime? sourceTime)
    {
        Match m = Ptc.Compiled("CRE_TIMEHMS2").Match(s);
        if (!m.Success)
        {
            return (s, sourceTime, false);
        }

        string parseStr = m.Groups["hours"].Value;
        if (m.Groups["minutes"].Success)
        {
            parseStr += ":" + m.Groups["minutes"].Value;
            if (m.Groups["seconds"].Success)
            {
                parseStr += ":" + m.Groups["seconds"].Value;
            }
        }

        parseStr += " " + m.Groups["meridian"].Value;
        string remaining = $"{s[..m.Index]} {s[(m.Index + m.Length)..]}";
        return (remaining, EvalMeridian(parseStr, sourceTime), true);
    }

    /// <summary>
    /// <c>_partialParseTimeStd(s, sourceTime)</c> (lines 1688-1729): the first <c>CRE_TIMEHMS</c>
    /// match, rebuilt as <c>hours:minutes[:seconds]</c> and evaluated by <see cref="EvalTimeStd"/>.
    /// The remaining text is the text before the hours and after the last group matched (the leading
    /// separator stays in it) joined by one space.
    /// </summary>
    /// <param name="s">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The remaining text, the source time and whether anything matched.</returns>
    public (string Remaining, PythonStructTime? SourceTime, bool Matched) PartialParseTimeStd(string s, PythonStructTime? sourceTime)
    {
        Match m = Ptc.Compiled("CRE_TIMEHMS").Match(s);
        if (!m.Success)
        {
            return (s, sourceTime, false);
        }

        Group hours = m.Groups["hours"];
        Group seconds = m.Groups["seconds"];
        Group last = seconds.Success ? seconds : m.Groups["minutes"];
        string parseStr = $"{hours.Value}:{m.Groups["minutes"].Value}";
        if (seconds.Success)
        {
            parseStr += ":" + seconds.Value;
        }

        string remaining = $"{s[..hours.Index]} {s[(last.Index + last.Length)..]}";
        return (remaining, EvalTimeStd(parseStr, sourceTime), true);
    }

    /// <summary>
    /// <c>_evalTimeStr(datetimeString, sourceTime)</c> (lines 1180-1197): <see cref="EvalDT"/>, then
    /// a <c>re_values['now']</c> entry adds <c>ACU_NOW</c>; any other text takes <c>getSource</c>'s
    /// time of day when it has one and adds <c>ACU_HALFDAY</c> either way. Runs inside
    /// <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="datetimeString">The text <see cref="PartialParseTimeStr"/> took.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The source time.</returns>
    /// <exception cref="Csv.PythonException">What <see cref="EvalDT"/> raises.</exception>
    public PythonStructTime EvalTimeStr(string datetimeString, PythonStructTime? sourceTime)
    {
        string s = PythonStrings.Strip(datetimeString);
        PythonStructTime time = EvalDT(datetimeString, sourceTime);
        if (Ptc.Locale.ReValuesNow.Contains(s))
        {
            CurrentContext.UpdateAccuracy(ParseDateTimeContext.AccuracyNow);
            return time;
        }

        time = Ptc.GetSource(s, time) ?? time;
        CurrentContext.UpdateAccuracy(ParseDateTimeContext.AccuracyHalfDay);
        return time;
    }

    /// <summary>
    /// <c>_evalMeridian(datetimeString, sourceTime)</c> (lines 1199-1236): <see cref="EvalDT"/>, then
    /// the <c>CRE_TIMEHMS2</c> clock with its meridian applied (hour 24 is 0, 12 am is 0, a pm hour
    /// under 12 gains 12). A valid clock replaces the source time's and adds the accuracy of each
    /// group matched; an invalid one leaves the source time as it is. Runs inside
    /// <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="datetimeString">The text <see cref="PartialParseMeridian"/> built.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The source time.</returns>
    /// <exception cref="Csv.PythonException">What <see cref="EvalDT"/> raises.</exception>
    public PythonStructTime EvalMeridian(string datetimeString, PythonStructTime? sourceTime)
    {
        string s = PythonStrings.Strip(datetimeString);
        PythonStructTime time = EvalDT(datetimeString, sourceTime);
        (int hr, int mn, int sec) = (time.Hour, time.Minute, time.Second);
        Match m = Ptc.Compiled("CRE_TIMEHMS2").Match(s);
        if (m.Success)
        {
            (hr, mn, sec) = MeridianClock(s, m);
        }

        return ValidatedTime(time, hr, mn, sec, m);
    }

    /// <summary>
    /// <c>_evalTimeStd(datetimeString, sourceTime)</c> (lines 1238-1261): <see cref="EvalDT"/>, then
    /// the <c>CRE_TIMEHMS</c> clock (hour 24 is 0). A valid clock replaces the source time's and adds
    /// the accuracy of each group matched; an invalid one leaves the source time as it is. Runs
    /// inside <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="datetimeString">The text <see cref="PartialParseTimeStd"/> built.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The source time.</returns>
    /// <exception cref="Csv.PythonException">What <see cref="EvalDT"/> raises.</exception>
    public PythonStructTime EvalTimeStd(string datetimeString, PythonStructTime? sourceTime)
    {
        string s = PythonStrings.Strip(datetimeString);
        PythonStructTime time = EvalDT(datetimeString, sourceTime);
        (int hr, int mn, int sec) = (time.Hour, time.Minute, time.Second);
        Match m = Ptc.Compiled("CRE_TIMEHMS").Match(s);
        if (m.Success)
        {
            (hr, mn, sec) = FeedparserDates.ExtractTime(m);
        }

        return ValidatedTime(time, hr == 24 ? 0 : hr, mn, sec, m);
    }

    /// <summary>
    /// Lines 1211-1230: a bare hour of at most two characters is <c>(int(dt), 0, 0)</c>, anything
    /// longer is <c>_extract_time(m)</c>; hour 24 is 0, then the meridian moves the hour.
    /// </summary>
    private (int Hour, int Minute, int Second) MeridianClock(string s, Match m)
    {
        Group meridianGroup = m.Groups["meridian"];
        string dt = PythonStrings.Strip(s[..meridianGroup.Index]);
        (int hr, int mn, int sec) = dt.Length <= 2
            ? ((int)FeedparserDates.ParsePythonInt(dt)!.Value, 0, 0)
            : FeedparserDates.ExtractTime(m);
        return (MeridianHour(hr == 24 ? 0 : hr, meridianGroup.Value.ToLowerInvariant()), mn, sec);
    }

    /// <summary>Lines 1222-1230: 12 am is 0, and a pm hour under 12 gains 12.</summary>
    private int MeridianHour(int hr, string meridian)
    {
        if (Ptc.Am.Contains(meridian) && hr == 12)
        {
            hr = 0;
        }

        if (Ptc.Pm.Contains(meridian) && hr < 12)
        {
            hr += 12;
        }

        return hr;
    }

    /// <summary>
    /// Lines 1232-1234 and 1256-1259: a clock with the hour under 24 and the minute and second under
    /// 60 replaces the source time's and adds <c>_pop_time_accuracy(m, ...)</c>.
    /// </summary>
    private PythonStructTime ValidatedTime(PythonStructTime time, int hr, int mn, int sec, Match m)
    {
        if (hr >= 24 || mn >= 60 || sec >= 60)
        {
            return time;
        }

        FeedparserDates.PopTimeAccuracy(m, CurrentContext);
        return time with { Hour = hr, Minute = mn, Second = sec };
    }
}

using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// jq's <c>strptime/1</c>: parses text into jq's broken-down time array. Text after the match must start with a
/// blank and is appended to the array as a string. On the pinned Windows binary jq always recomputes the day of the
/// week with its own Gauss formula (builtin.c's <c>set_tm_wday</c>, which is a day out for January and February of
/// a century's first year), and never the day of the year.
/// </summary>
/// <param name="conversions">The local time zone <c>%s</c> converts to.</param>
internal sealed class JqStrptimeBuiltin(JqTimeConversions conversions) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "strptime";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => Parse(conversions, input, arguments[0]);

    /// <summary>Parses a value as <c>strptime/1</c> does.</summary>
    /// <param name="conversions">The local time zone.</param>
    /// <param name="input">The text.</param>
    /// <param name="format">The format.</param>
    /// <returns>The broken-down time array.</returns>
    public static JqArray Parse(JqTimeConversions conversions, JqValue input, JqValue format)
    {
        if (input is not JqString text || format is not JqString pattern)
        {
            throw new JqError("strptime/1 requires string inputs and arguments");
        }

        (JqBrokenDownTime Time, string Remainder)? parsed = JqStrptime.Parse(text.Value, pattern.Value, conversions);
        if (parsed is not { } result)
        {
            throw new JqError($"date \"{text.Value}\" does not match format \"{pattern.Value}\"");
        }

        result.Time.WeekDay = GaussWeekDay(result.Time);
        JqArray fields = result.Time.ToJq(0);
        return result.Remainder.Length == 0 ? fields : new JqArray([.. fields.Elements, new JqString(result.Remainder)]);
    }

    /// <summary>builtin.c's <c>set_tm_wday</c>, with C's truncating division and remainder.</summary>
    /// <param name="time">The fields.</param>
    /// <returns>The day of the week, 0 for Sunday.</returns>
    public static int GaussWeekDay(JqBrokenDownTime time)
    {
        long century = time.FullYear / 100;
        long year = (time.FullYear % 100) - (time.Month < 2 ? 1 : 0);
        int month = time.Month - 1 < 1 ? time.Month - 1 + 12 : time.Month - 1;
        long sum = time.Day + (long)Math.Floor((2.6 * month) - 0.2) + year + (long)Math.Floor(year / 4.0)
            + (long)Math.Floor(century / 4.0) - (2 * century);
        int weekDay = (int)(sum % 7);
        return weekDay < 0 ? weekDay + 7 : weekDay;
    }
}

using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.IsoDate;

/// <summary>isodate 0.7.2's <c>isotime.py</c>: <c>build_time_regexps</c> and <c>parse_time</c>.</summary>
public static class IsoTime
{
    private const int MicrosecondsPerSecond = 1_000_000;

    /// <summary>
    /// Ports <c>build_time_regexps</c> (<c>isotime.py</c> lines 21-70): complete, reduced-accuracy
    /// minute and hour times, extended then basic, each a decimal fraction on its last part and then
    /// <c>TZ_REGEX</c>, in the order <c>parse_time</c> tries them.
    /// </summary>
    private static readonly Regex[] TimeRegexes =
    [
        Build("T?(?<hour>[0-9]{2}):(?<minute>[0-9]{2}):(?<second>[0-9]{2}([,.][0-9]+)?)"),
        Build("T?(?<hour>[0-9]{2})(?<minute>[0-9]{2})(?<second>[0-9]{2}([,.][0-9]+)?)"),
        Build("T?(?<hour>[0-9]{2}):(?<minute>[0-9]{2}([,.][0-9]+)?)"),
        Build("T?(?<hour>[0-9]{2})(?<minute>[0-9]{2}([,.][0-9]+)?)"),
        Build("T?(?<hour>[0-9]{2}([,.][0-9]+)?)"),
    ];

    /// <summary>
    /// Ports <c>parse_time</c> (<c>isotime.py</c> lines 73-145): the first pattern that matches the
    /// whole string gives the time, its fraction spread over the smaller parts through
    /// <c>Decimal</c> arithmetic, and its time zone designator.
    /// </summary>
    /// <param name="timestring">The ISO 8601 time.</param>
    /// <returns>The time, checked as <c>datetime.time()</c> checks it.</returns>
    /// <exception cref="Iso8601Error">No pattern matches.</exception>
    /// <exception cref="PythonException"><c>ValueError</c> when a part is out of range for <c>time()</c>.</exception>
    public static IsoTimeOfDay ParseTime(string timestring)
    {
        ArgumentNullException.ThrowIfNull(timestring);
        foreach (Regex pattern in TimeRegexes)
        {
            Match match = pattern.Match(timestring);
            if (match.Success)
            {
                return BuildTime(match);
            }
        }

        throw new Iso8601Error("Unrecognised ISO 8601 time format: " + PythonText.Repr(timestring));
    }

    /// <summary>The body of <c>parse_time</c>'s loop once a pattern matches (lines 95-144).</summary>
    private static IsoTimeOfDay BuildTime(Match match)
    {
        TimeSpan? tzinfo = IsoTzInfo.BuildTzInfo(
            match.Groups["tzname"].Value,
            match.Groups["tzsign"].Value,
            ParseOptional(match.Groups["tzhour"]),
            ParseOptional(match.Groups["tzmin"]));
        string hour = Group(match, "hour");
        if (match.Groups.ContainsKey("second"))
        {
            ContextDecimal second = ContextDecimal.Parse(Group(match, "second")).QuantizeFloorToMicroseconds();
            return Create(int.Parse(hour, CultureInfo.InvariantCulture), int.Parse(Group(match, "minute"), CultureInfo.InvariantCulture), second, tzinfo);
        }

        if (match.Groups.ContainsKey("minute"))
        {
            ContextDecimal minute = ContextDecimal.Parse(Group(match, "minute"));
            ContextDecimal second = minute.FractionPart().Multiply(60).QuantizeFloorToMicroseconds();
            return Create(int.Parse(hour, CultureInfo.InvariantCulture), minute.Truncate(), second, tzinfo);
        }

        ContextDecimal hours = ContextDecimal.Parse(hour);
        ContextDecimal minutes = hours.FractionPart().Multiply(60);
        return Create(hours.Truncate(), minutes.Truncate(), minutes.FractionPart().Multiply(60), tzinfo);
    }

    /// <summary>
    /// Ports <c>time(hour, minute, int(second), int(((second - int(second)) * int(1e6)).to_integral()), tzinfo)</c>,
    /// the call each branch of <c>parse_time</c> ends with.
    /// </summary>
    private static IsoTimeOfDay Create(BigInteger hour, BigInteger minute, ContextDecimal second, TimeSpan? tzinfo)
    {
        BigInteger wholeSecond = second.Truncate();
        BigInteger microsecond = second.FractionPart().Multiply(MicrosecondsPerSecond).ToIntegral();
        PythonDateTimeArguments.CheckTime((long)hour, (long)minute, (long)wholeSecond, (long)microsecond);
        return new IsoTimeOfDay((int)hour, (int)minute, (int)wholeSecond, (int)microsecond, tzinfo);
    }

    /// <summary>A group's text with <c>,</c> replaced by <c>.</c>, as lines 96-98 do to every group.</summary>
    private static string Group(Match match, string name) => match.Groups[name].Value.Replace(',', '.');

    /// <summary>Ports <c>int(groups[name] or 0)</c>.</summary>
    private static int ParseOptional(Group group) =>
        group.Success ? int.Parse(group.Value, CultureInfo.InvariantCulture) : 0;

    /// <summary>Ports <c>add_re</c>: <c>\A</c>, the pattern, <c>TZ_REGEX</c>, then Python's <c>\Z</c> (.NET's <c>\z</c>).</summary>
    private static Regex Build(string pattern) =>
        new(@"\A" + pattern + IsoTzInfo.TzRegex + @"\z", RegexOptions.CultureInvariant);
}

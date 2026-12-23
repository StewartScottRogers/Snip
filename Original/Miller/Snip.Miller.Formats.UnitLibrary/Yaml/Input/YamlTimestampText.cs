// Ported to C# from resolve.go of go.yaml.in/yaml/v3 v3.0.6 (Apache-2.0, Canonical Ltd), and changed. See Snip.Miller.Yaml.UnitLibrary/Licences.
using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>
/// Reads dates and times as mlr's YAML library does, and writes them as Go prints them:
/// <c>2020-01-01 00:00:00 +0000 UTC</c>. Go names an offset that is the computer's own, such as <c>+0100 CET</c>; this
/// always repeats the offset, <c>+0100 +0100</c>.
/// </summary>
internal static class YamlTimestampText
{
    // The Gregorian calendar repeats after this many years and seconds. Go allows the year 0, which DateTime does not.
    private const int CycleYears = 400;
    private const long CycleSeconds = 146_097L * 86_400;

    private static readonly Regex Pattern = new(
        @"^(?<year>[0-9]{4})-(?<month>[0-9]{1,2})-(?<day>[0-9]{1,2})(([Tt]| +)(?<hour>[0-9]{1,2}):(?<minute>[0-9]{1,2}):(?<second>[0-9]{1,2})([.,](?<fraction>[0-9]+))?(?<zone>Z|(?<zoneSign>[-+])(?<zoneHour>[0-9]{2}):(?<zoneMinute>[0-9]{2}))?)?\z",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    /// <summary>Reads a date or a date and time.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The timestamp, or <see langword="null"/> when the text is not one.</returns>
    public static YamlScalarValue? Parse(string text)
    {
        // Looks before it matches, since most scalars are not dates.
        if (text.Length < 8 || text[4] != '-')
        {
            return null;
        }

        Match match = Pattern.Match(text);
        return match.Success && HasZoneWhereItMust(text, match) && IsInRange(match) ? TimestampOf(match) : null;
    }

    // A time after T has a zone; a time after a space has none.
    private static bool HasZoneWhereItMust(string text, Match match) =>
        !match.Groups["hour"].Success || match.Groups["zone"].Success == !text.Contains(' ', StringComparison.Ordinal);

    private static bool IsInRange(Match match) => HasDate(match) && HasTime(match) && NumberOf(match, "zoneHour") <= 24 && NumberOf(match, "zoneMinute") <= 60;

    private static bool HasDate(Match match)
    {
        int month = NumberOf(match, "month");
        int day = NumberOf(match, "day");
        return month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(DateTimeYearOf(match), month);
    }

    private static bool HasTime(Match match) =>
        NumberOf(match, "hour") < 24 && Math.Max(NumberOf(match, "minute"), NumberOf(match, "second")) < 60;

    private static int DateTimeYearOf(Match match) => NumberOf(match, "year") is 0 ? CycleYears : NumberOf(match, "year");

    private static int NumberOf(Match match, string group) =>
        match.Groups[group].Success ? int.Parse(match.Groups[group].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture) : 0;

    private static YamlScalarValue TimestampOf(Match match)
    {
        int year = DateTimeYearOf(match);
        DateTime time = new(year, NumberOf(match, "month"), NumberOf(match, "day"), NumberOf(match, "hour"), NumberOf(match, "minute"), NumberOf(match, "second"), DateTimeKind.Unspecified);
        bool hasOffset = match.Groups["zoneSign"].Success;
        int offsetMinutes = (match.Groups["zoneSign"].Value == "-" ? -1 : 1) * ((NumberOf(match, "zoneHour") * 60) + NumberOf(match, "zoneMinute"));
        string nanoseconds = match.Groups["fraction"].Value.PadRight(9, '0')[..9];
        int nanosecond = int.Parse(nanoseconds, NumberStyles.None, CultureInfo.InvariantCulture);

        string writtenYear = match.Groups["year"].Value;
        string fraction = nanosecond == 0 ? string.Empty : "." + nanoseconds.TrimEnd('0');
        string offset = string.Create(CultureInfo.InvariantCulture, $"{(offsetMinutes < 0 ? '-' : '+')}{Math.Abs(offsetMinutes) / 60:00}{Math.Abs(offsetMinutes) % 60:00}");
        string text = string.Create(CultureInfo.InvariantCulture, $"{writtenYear}-{time:MM-dd HH:mm:ss}{fraction} {offset} {(hasOffset ? offset : "UTC")}");
        string goSyntax = string.Create(
            CultureInfo.InvariantCulture,
            $"time.Date({NumberOf(match, "year")}, time.{time:MMMM}, {time.Day}, {time.Hour}, {time.Minute}, {time.Second}, {nanosecond}, {(hasOffset ? "time.Location(\"\")" : "time.UTC")})");
        return YamlScalarValue.FromTimestamp(text, goSyntax, OrderOf(match, time, offsetMinutes, nanosecond));
    }

    // Go compares the parts of its time value in turn: nanoseconds, then seconds in UTC.
    private static Int128 OrderOf(Match match, DateTime time, int offsetMinutes, int nanosecond)
    {
        long seconds = (time.Ticks / TimeSpan.TicksPerSecond) - (offsetMinutes * 60L) - (NumberOf(match, "year") == 0 ? CycleSeconds : 0);
        return ((Int128)nanosecond << 64) + seconds;
    }
}

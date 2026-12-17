namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Miller's <c>datediff(sec1, sec2, unit)</c>, like the spreadsheet DATEDIF on the two GMT calendar
/// dates: <c>y</c>, <c>m</c> and <c>d</c> count complete years, months and days; <c>ym</c>, <c>yd</c> and
/// <c>md</c> ignore the larger units. Negative when the first date is the later one.
/// </summary>
internal static class DateDiffFunction
{
    private static readonly Dictionary<string, Func<DateSpan, long>> Units = new(StringComparer.Ordinal)
    {
        ["d"] = span => span.ToDays - span.FromDays,
        ["m"] = span => span.Months,
        ["y"] = span => span.Months / 12,
        ["ym"] = span => span.Months % 12,
        ["md"] = DaysIgnoringMonthsAndYears,
        ["yd"] = DaysIgnoringYears,
    };

    /// <summary><c>datediff(sec1, sec2, unit)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int difference, or an error.</returns>
    public static MillerValue DateDiff(MillerFunctionCall call)
    {
        MillerValue first = call.Arguments[0];
        MillerValue second = call.Arguments[1];
        MillerValue unit = call.Arguments[2];
        if (!AreDateDiffArguments(first, second, unit) || !Units.TryGetValue(unit.OutputText.ToLowerInvariant(), out Func<DateSpan, long>? difference))
        {
            return MillerValue.Error;
        }

        long startDays = GmtTimestampFunctions.ToTime(first).EpochDays;
        long endDays = GmtTimestampFunctions.ToTime(second).EpochDays;
        long magnitude = difference(new DateSpan(Math.Min(startDays, endDays), Math.Max(startDays, endDays)));
        return MillerValue.FromInt(startDays > endDays ? -magnitude : magnitude);
    }

    private static bool AreDateDiffArguments(MillerValue first, MillerValue second, MillerValue unit) =>
        first.IsNumeric && second.IsNumeric && unit.Kind == MillerValueKind.String;

    private static int DaysInMonthBefore(long year, int month) =>
        month == 1 ? MillerUtcTime.DaysInMonth(year - 1, 12) : MillerUtcTime.DaysInMonth(year, month - 1);

    private static long DaysIgnoringMonthsAndYears(DateSpan span) =>
        span.ToDay >= span.FromDay ? span.ToDay - span.FromDay : DaysInMonthBefore(span.ToYear, span.ToMonth) - span.FromDay + span.ToDay;

    private static long DaysIgnoringYears(DateSpan span)
    {
        bool sameYear = (span.FromMonth * 32) + span.FromDay <= (span.ToMonth * 32) + span.ToDay;
        return span.ToDays - MillerUtcTime.DaysFromCivil(sameYear ? span.ToYear : span.ToYear - 1, span.FromMonth, span.FromDay);
    }

    /// <summary>The two dates, earlier first, with their calendar fields.</summary>
    private readonly struct DateSpan
    {
        public DateSpan(long fromDays, long toDays)
        {
            this.FromDays = fromDays;
            this.ToDays = toDays;
            (this.FromYear, this.FromMonth, this.FromDay) = MillerUtcTime.CivilFromDays(fromDays);
            (this.ToYear, this.ToMonth, this.ToDay) = MillerUtcTime.CivilFromDays(toDays);
        }

        public long FromDays { get; }

        public long ToDays { get; }

        public long FromYear { get; }

        public int FromMonth { get; }

        public int FromDay { get; }

        public long ToYear { get; }

        public int ToMonth { get; }

        public int ToDay { get; }

        /// <summary>Gets the complete months from the earlier date to the later.</summary>
        public long Months => ((this.ToYear - this.FromYear) * 12) + this.ToMonth - this.FromMonth - (this.ToDay < this.FromDay ? 1 : 0);
    }
}

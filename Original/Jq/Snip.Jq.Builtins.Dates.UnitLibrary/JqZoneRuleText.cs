namespace Snip.Jq.Builtins.Dates;

/// <summary>What glibc's and Apple's <c>TZ</c> strings share: how a rule names its day.</summary>
internal static class JqZoneRuleText
{
    private const int LastDayAfterNewYear = 365;

    /// <summary>Reads <c>n</c>, <c>Jn</c> or <c>Mm.w.d</c>.</summary>
    /// <param name="scanner">The string, at the day.</param>
    /// <param name="firstJulian">The smallest <c>Jn</c> the C library takes.</param>
    /// <param name="lastJulian">The largest.</param>
    /// <returns>The rule without its time, or <see langword="null"/> when this is no day.</returns>
    public static JqZoneRule? ReadDay(JqZoneTextScanner scanner, int firstJulian, int lastJulian)
    {
        if (scanner.TryRead('M'))
        {
            return ReadWeekDayOfMonth(scanner);
        }

        return scanner.TryRead('J')
            ? ReadNumberedDay(scanner, JqRuleDayKind.JulianDay, firstJulian, lastJulian)
            : ReadNumberedDay(scanner, JqRuleDayKind.DayAfterNewYear, 0, LastDayAfterNewYear);
    }

    private static JqZoneRule? ReadNumberedDay(JqZoneTextScanner scanner, JqRuleDayKind kind, int first, int last) =>
        scanner.ReadNumber() is int day && IsWithin(day, first, last) ? new JqZoneRule(kind, day, 0, 0, 0) : null;

    private static JqZoneRule? ReadWeekDayOfMonth(JqZoneTextScanner scanner)
    {
        int month = scanner.ReadNumber() ?? 0;
        int week = ReadAfterDot(scanner);
        int weekDay = ReadAfterDot(scanner);
        bool isDay = IsWithin(month, 1, 12) && IsWithin(week, 1, 5) && IsWithin(weekDay, 0, 6);
        return isDay ? new JqZoneRule(JqRuleDayKind.WeekDayOfMonth, weekDay, month, week, 0) : null;
    }

    private static int ReadAfterDot(JqZoneTextScanner scanner) => scanner.TryRead('.') ? scanner.ReadNumber() ?? -1 : -1;

    private static bool IsWithin(int number, int first, int last) => number >= first && number <= last;
}

namespace Snip.Jq.Builtins.Dates;

/// <summary>The three ways a <c>TZ</c> string names the day clocks change.</summary>
internal enum JqRuleDayKind
{
    /// <summary><c>n</c>: days after the 1st of January, the 29th of February counted.</summary>
    DayAfterNewYear,

    /// <summary><c>Jn</c>: the day of a year without a 29th of February, from 1.</summary>
    JulianDay,

    /// <summary><c>Mm.w.d</c>: weekday <c>d</c> of week <c>w</c> of month <c>m</c>, week 5 the last.</summary>
    WeekDayOfMonth,
}

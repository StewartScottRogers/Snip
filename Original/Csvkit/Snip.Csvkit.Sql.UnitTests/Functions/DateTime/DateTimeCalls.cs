using Snip.Csvkit.Sql.Functions.DateTime;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Functions.Scalar;
using Snip.Csvkit.Sql.UnitTests.Evaluation;

namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// Evaluates an SQL expression with the date and time functions on a fixed clock, <see cref="Clock"/>. The result is
/// written as the sqlite3 shell shows <c>typeof(x) || ':' || x</c>: <c>text:2024-01-31</c>, <c>null</c>.
/// </summary>
internal static class DateTimeCalls
{
    /// <summary>
    /// 2026-12-18 07:09:05.678 UTC, in United States Eastern Time with the rules the shell applies under
    /// <c>TZ=EST5EDT</c>, built here so that no test needs the machine's time zones.
    /// </summary>
    internal static TimeProvider Clock { get; } = new FixedClock();

    private static readonly SqlFunctionRegistry Functions = OnClock();

    /// <summary>The value in a statement that started at the clock's time.</summary>
    internal static string Describe(string sql) => DescribeAt(sql, Clock.GetUtcNow());

    /// <summary>The value in a statement that started at <paramref name="statementTime"/>, whatever the clock says.</summary>
    internal static string DescribeAt(string sql, DateTimeOffset statementTime) =>
        EvaluatedExpressions.Describe(sql, new FakeEvaluationScope { StatementTime = statementTime }, Functions);

    internal static string ErrorOf(string sql) => EvaluatedExpressions.ErrorOf(sql, functions: Functions);

    private static SqlFunctionRegistry OnClock()
    {
        SqlFunctionRegistry registry = new();
        registry.Add(DateFunction.On(Clock));
        registry.Add(TimeFunction.On(Clock));
        registry.Add(DatetimeFunction.On(Clock));
        registry.Add(JuliandayFunction.On(Clock));
        registry.Add(UnixepochFunction.On(Clock));
        registry.Add(new StrftimeFunction(Clock));
        registry.Add(new TimediffFunction(Clock));
        registry.Add(new CharFunction());
        return registry;
    }

    private sealed class FixedClock : TimeProvider
    {
        private static readonly TimeZoneInfo Eastern = TimeZoneInfo.CreateCustomTimeZone(
            "EST5EDT",
            TimeSpan.FromHours(-5),
            "EST5EDT",
            "EST",
            "EDT",
            [
                DaylightRule(new System.DateTime(1, 1, 1), new System.DateTime(2006, 12, 31), (4, 1), (10, 5)),
                DaylightRule(new System.DateTime(2007, 1, 1), new System.DateTime(9999, 12, 31), (3, 2), (11, 1)),
            ]);

        public override TimeZoneInfo LocalTimeZone => Eastern;

        public override DateTimeOffset GetUtcNow() => new(2026, 12, 18, 7, 9, 5, 678, TimeSpan.Zero);

        /// <summary>An hour of daylight time from 02:00 on one Sunday to 02:00 on another; week 5 is the month's last.</summary>
        private static TimeZoneInfo.AdjustmentRule DaylightRule(
            System.DateTime first, System.DateTime last, (int Month, int Week) start, (int Month, int Week) end) =>
            TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(first, last, TimeSpan.FromHours(1), Sunday(start), Sunday(end));

        private static TimeZoneInfo.TransitionTime Sunday((int Month, int Week) day) =>
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new System.DateTime(1, 1, 1, 2, 0, 0), day.Month, day.Week, DayOfWeek.Sunday);
    }
}

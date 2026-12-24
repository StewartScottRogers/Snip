using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// <c>timediff(A, B)</c> (<c>lang_datefunc.html</c> section 1): the time to add to B to reach A, as
/// <c>(+|-)YYYY-MM-DD HH:MM:SS.SSS</c>, which is also a modifier. Whole months count first, as many as do not pass A;
/// days and time are what is left. Observed, sqlite3 3.50.4: going back from B, the months counted are at most the
/// difference of the two calendar months, so 2023-03-31 to 2023-03-01 is 30 days. Moving B by months reads its written
/// parts, so an hour 24 can pass A even at no months, and one month is taken off again:
/// <c>timediff('2023-02-01 00:10','2023-01-30 24:30')</c> is <c>+-001-11-30 23:40:00.000</c>.
/// </summary>
/// <param name="clock">The clock <c>now</c> reads outside a statement.</param>
internal sealed class TimediffFunction(TimeProvider clock) : IStatementTimeFunction
{
    private readonly SqlTimeArguments timeArguments = new(clock);

    /// <inheritdoc/>
    public string Name => "timediff";

    /// <inheritdoc/>
    public int ArgumentCount => 2;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => Invoke(arguments, timeArguments.ClockTime);

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments, DateTimeOffset statementTime) =>
        timeArguments.Read([arguments[0]], 0, statementTime) is { } end && timeArguments.Read([arguments[1]], 0, statementTime) is { } start
            ? SqlValue.FromText(Describe(end, start))
            : SqlValue.Null;

    /// <inheritdoc/>
    public bool ReadsClock(IReadOnlyList<SqlValue> arguments) =>
        timeArguments.ReadsClock([arguments[0]], 0)
        || (timeArguments.Read([arguments[0]], 0, default) is not null && timeArguments.ReadsClock([arguments[1]], 0));

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new TimediffFunction(TimeProvider.System));

    private static string Describe(SqlTimeValue end, SqlTimeValue start)
    {
        int sign = end.Instant < start.Instant ? -1 : 1;
        int months = Math.Abs(MonthsSinceYearZero(end) - MonthsSinceYearZero(start));
        long left = months == 0 ? sign * (end.Instant - start.Instant) : LeftAfter(end, start, sign, months);
        while (left < 0)
        {
            months--;
            left = LeftAfter(end, start, sign, months);
        }

        int month = ((months % 12) + 12) % 12;
        string year = SqlTimeOutput.PadWithZeros((months - month) / 12, 4);
        TimeSpan rest = TimeSpan.FromMilliseconds(left);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{(sign < 0 ? '-' : '+')}{year}-{month:00}-{rest.Days:00} {rest:hh\\:mm\\:ss\\.fff}");
    }

    private static int MonthsSinceYearZero(SqlTimeValue time) => (time.Civil.Year * 12) + time.Civil.Month;

    /// <summary>What is left to reach <paramref name="end"/> after the months, negative when they pass it.</summary>
    private static long LeftAfter(SqlTimeValue end, SqlTimeValue start, int sign, int months) =>
        sign * (end.Instant - SqlTimeShift.AddMonths(start, sign * months)!.Instant);
}

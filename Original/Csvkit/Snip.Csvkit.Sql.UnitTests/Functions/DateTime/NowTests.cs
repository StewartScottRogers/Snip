using Snip.Csvkit.Sql.Functions.DateTime;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// <c>now</c> (<c>lang_datefunc.html</c> section 2, format 11) in a statement started, unless a test says otherwise, at
/// 2026-12-18 07:09:05.678 UTC, the clock's time. The
/// shell's own clock cannot be fixed, so these answers follow the page; what is said to be observed, the sqlite3 3.50.4
/// shell showed on its own clock.
/// </summary>
[TestClass]
public sealed class NowTests
{
    [TestMethod]
    [DataRow("datetime('now')", "text:2026-12-18 07:09:05", DisplayName = "format 11")]
    [DataRow("datetime('NOW')", "text:2026-12-18 07:09:05", DisplayName = "observed: any case")]
    [DataRow("datetime(' now')", "null", DisplayName = "observed: no space around it")]
    [DataRow("date()", "text:2026-12-18", DisplayName = "section 2: no time value is now, section 4: the current date")]
    [DataRow("time()", "text:07:09:05", DisplayName = "section 2: time without a time value")]
    [DataRow("strftime('%s')", "text:1797577745", DisplayName = "section 4: the current unix timestamp")]
    [DataRow("unixepoch()", "integer:1797577745", DisplayName = "section 4: the same as an INTEGER")]
    [DataRow("unixepoch('subsec')", "real:1797577745.678", DisplayName = "section 3: subsec first is now with milliseconds")]
    [DataRow("datetime('subsecond')", "text:2026-12-18 07:09:05.678", DisplayName = "section 3: so is subsecond")]
    [DataRow("datetime('subsec','+1 day')", "text:2026-12-19 07:09:05.678", DisplayName = "observed: subsec, then modifiers")]
    [DataRow("datetime('now','localtime')", "text:2026-12-18 02:09:05", DisplayName = "modifier 23")]
    [DataRow("datetime('now','utc')", "text:2026-12-18 07:09:05", DisplayName = "observed: now is known to be UTC")]
    [DataRow("datetime('now','auto')", "text:2026-12-18 07:09:05", DisplayName = "observed: auto leaves now")]
    [DataRow("datetime('now','unixepoch')", "null", DisplayName = "observed: now is no number")]
    [DataRow("date('now','start of month','+1 month','-1 day')", "text:2026-12-31", DisplayName = "section 4: the last day of the month")]
    [DataRow("timediff('now','1809-02-12')", "text:+0217-10-06 07:09:05.678", DisplayName = "section 4: Lincoln's age")]
    [DataRow("timediff('now','now')", "text:+0000-00-00 00:00:00.000", DisplayName = "observed: now is one instant")]
    [DataRow("date(*)", "text:2026-12-18", DisplayName = "observed: date(*) is date()")]
    [DataRow("time(*)", "text:07:09:05", DisplayName = "observed: time(*) is time()")]
    [DataRow("datetime(*)", "text:2026-12-18 07:09:05", DisplayName = "observed: datetime(*) is datetime()")]
    [DataRow("julianday(*) = julianday()", "integer:1", DisplayName = "observed: julianday(*) is julianday()")]
    [DataRow("unixepoch(*)", "integer:1797577745", DisplayName = "observed: unixepoch(*) is unixepoch()")]
    [DataRow("strftime(*)", "null", DisplayName = "observed: strftime(*) is strftime(), NULL")]
    public void Evaluate_Now_IsTheStatementTime(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }


    /// <summary>Section 2: now "always returns exactly the same value for multiple invocations within the same sqlite3_step() call".</summary>
    [TestMethod]
    [DataRow("datetime('now')", "text:2001-02-03 04:05:06")]
    [DataRow("datetime()", "text:2001-02-03 04:05:06")]
    [DataRow("CURRENT_TIMESTAMP", "text:2001-02-03 04:05:06")]
    [DataRow("datetime(*)", "text:2001-02-03 04:05:06")]
    [DataRow("datetime('subsec')", "text:2001-02-03 04:05:06.789")]
    [DataRow("strftime('%Y')", "text:2001")]
    [DataRow("timediff('now','2001-02-03 04:05:06')", "text:+0000-00-00 00:00:00.789")]
    [DataRow("datetime('now','localtime')", "text:2001-02-02 23:05:06", DisplayName = "The time zone is still the clock's")]
    public void Evaluate_StatementTimeOtherThanTheClocks_IsNow(string sql, string expected)
    {
        DateTimeOffset statementTime = new(2001, 2, 3, 4, 5, 6, 789, TimeSpan.Zero);

        string result = DateTimeCalls.DescribeAt(sql, statementTime);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("timediff(*)", "wrong number of arguments to function timediff()", DisplayName = "observed: timediff() takes two arguments")]
    [DataRow("DATE(*) FILTER (WHERE 1)", "FILTER may not be used with non-aggregate DATE()", DisplayName = "observed")]
    public void Evaluate_BadStarCall_IsSqlitesError(string sql, string expected)
    {
        string message = DateTimeCalls.ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    /// <summary>Called outside a statement, every function's now is its own clock's.</summary>
    [TestMethod]
    [DataRow("strftime", "%s", "now", "text:1797577745")]
    [DataRow("timediff", "now", "2026-12-18", "text:+0000-00-00 07:09:05.678")]
    public void Invoke_NowOutsideAStatement_IsTheClocks(string name, string first, string second, string expected)
    {
        IScalarFunction function = name == "strftime" ? new StrftimeFunction(DateTimeCalls.Clock) : new TimediffFunction(DateTimeCalls.Clock);

        SqlValue value = function.Invoke([SqlValue.FromText(first), SqlValue.FromText(second)]);

        Assert.AreEqual(expected, StoredValues.Describe(value));
    }
    [TestMethod]
    [DataRow("date")]
    [DataRow("time")]
    [DataRow("datetime")]
    [DataRow("julianday")]
    [DataRow("unixepoch")]
    [DataRow("strftime")]
    [DataRow("timediff")]
    public void BuiltIn_Name_IsRegistered(string name)
    {
        bool isFound = SqlFunctionRegistry.BuiltIn.TryFindScalar(name, 2, out IScalarFunction? function);

        Assert.IsTrue(isFound);
        Assert.AreEqual(name, function!.Name);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    public void BuiltIn_TimediffWithOtherCounts_IsNotFound(int argumentCount)
    {
        bool isFound = SqlFunctionRegistry.BuiltIn.TryFindScalar("timediff", argumentCount, out _);

        Assert.IsFalse(isFound, "Section 1: timediff takes exactly two arguments.");
    }

    [TestMethod]
    public void Invoke_NowThroughBuiltIn_IsTheSystemClocks()
    {
        long before = TimeProvider.System.GetUtcNow().ToUnixTimeSeconds();
        SqlFunctionRegistry.BuiltIn.TryFindScalar("unixepoch", 0, out IScalarFunction? function);

        SqlValue now = function!.Invoke([]);

        Assert.IsInRange(before, TimeProvider.System.GetUtcNow().ToUnixTimeSeconds(), now.Integer);
    }
}

using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// <c>now</c> (<c>lang_datefunc.html</c> section 2, format 11) on a clock fixed at 2026-12-18 07:09:05.678 UTC. The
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
    public void Evaluate_Now_ReadsTheClock(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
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

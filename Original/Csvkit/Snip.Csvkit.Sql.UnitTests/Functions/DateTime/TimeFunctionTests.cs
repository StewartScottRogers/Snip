namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// <c>time(...)</c> (<c>lang_datefunc.html</c> section 1).
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class TimeFunctionTests
{
    [TestMethod]
    [DataRow("time('2025-05-29 14:16:01.99')", "text:14:16:01", DisplayName = "section 1: HH:MM:SS")]
    [DataRow("time('2025-05-29 14:16:01.99','subsec')", "text:14:16:01.990", DisplayName = "section 1: HH:MM:SS.SSS")]
    [DataRow("time('10:00:30.0015','subsec')", "text:10:00:30.002", DisplayName = "observed: rounded to a millisecond")]
    [DataRow("time('10')", "text:12:00:00", DisplayName = "observed: a number is a Julian day")]
    [DataRow("time('10:0')", "null", DisplayName = "observed: invalid text")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

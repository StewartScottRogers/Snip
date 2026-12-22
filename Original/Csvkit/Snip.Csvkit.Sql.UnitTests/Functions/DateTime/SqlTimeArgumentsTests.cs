namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// How the arguments are read together (<c>lang_datefunc.html</c> sections 2 and 3): NULL and unreadable text,
/// and what a value without modifiers shows.
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class SqlTimeArgumentsTests
{
    [TestMethod]
    [DataRow("datetime(NULL)", "null", DisplayName = "observed: NULL")]
    [DataRow("datetime('2023-01-01',NULL)", "null", DisplayName = "observed: a NULL modifier")]
    [DataRow("datetime('')", "null", DisplayName = "observed: empty text")]
    [DataRow("datetime('bad')", "null", DisplayName = "observed: no time value")]
    [DataRow("datetime('2024-01-31','bad','+1 day')", "null", DisplayName = "observed: nothing after a failed modifier")]
    [DataRow("datetime(x'323032332d30312d3031')", "text:2023-01-01 00:00:00", DisplayName = "observed: a BLOB is text")]
    [DataRow("datetime('2024-01-31',1)", "null", DisplayName = "observed: a number is no modifier")]
    [DataRow("datetime('2024-01-31'||char(0)||'x','+1 day'||char(0)||'x')", "text:2024-02-01 00:00:00", DisplayName = "observed: text ends at NUL")]
    [DataRow("datetime('2023-02-30 24:30')", "text:2023-03-03 24:30:00", DisplayName = "observed: a day past the month's end becomes a real date")]
    [DataRow("datetime('2023-02-28 24:30')", "text:2023-02-28 24:30:00", DisplayName = "observed: hour 24 on an early day keeps the date")]
    [DataRow("datetime('2023-02-30','auto')", "text:2023-02-30 00:00:00", DisplayName = "observed: a modifier keeps the written date")]
    [DataRow("datetime('24:41','subsec')", "text:2000-01-02 24:41:00.000", DisplayName = "observed: hour 24 of a time alone")]
    [DataRow("datetime('24:41','+1 month')", "text:2000-02-03 00:41:00", DisplayName = "observed: months from hour 24 of a time alone")]
    [DataRow("datetime('01:00+02:00','+1 month')", "text:2000-01-31 23:00:00", DisplayName = "observed: months from a time alone with a zone")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

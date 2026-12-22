namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// <c>unixepoch(...)</c> (<c>lang_datefunc.html</c> section 1).
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class UnixepochFunctionTests
{
    [TestMethod]
    [DataRow("unixepoch('2025-05-29 14:16:00')", "integer:1748528160", DisplayName = "section 1: seconds")]
    [DataRow("unixepoch('2004-01-01 02:34:56')", "integer:1072924496", DisplayName = "section 4: seconds since")]
    [DataRow("unixepoch('2024-01-31 00:00:01.234','subsec')", "real:1706659201.234", DisplayName = "section 1: a REAL with subsec")]
    [DataRow("unixepoch('2024-01-31','subsec')", "real:1706659200.0", DisplayName = "observed: a REAL without a fraction")]
    [DataRow("unixepoch('1969-12-31 23:59:59.5')", "integer:-1", DisplayName = "observed: rounded down before 1970")]
    [DataRow("unixepoch('1969-12-31 23:59:59.5','subsec')", "real:-0.5", DisplayName = "observed: with its fraction before 1970")]
    [DataRow("unixepoch('bad')", "null", DisplayName = "observed: invalid")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

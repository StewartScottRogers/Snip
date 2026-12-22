namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// <c>julianday(...)</c> (<c>lang_datefunc.html</c> section 1).
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class JuliandayFunctionTests
{
    [TestMethod]
    [DataRow("julianday('2025-05-29 14:16:00')", "real:2460825.09444444", DisplayName = "section 1: a day number with its fraction")]
    [DataRow("julianday('0000-01-01')", "real:1721059.5", DisplayName = "section 5: year 0")]
    [DataRow("julianday('9999-12-31 23:59:59')", "real:5373484.49998843", DisplayName = "section 5: the last second")]
    [DataRow("julianday('-4713-11-24 12:00')", "real:0.0", DisplayName = "section 1: the first instant")]
    [DataRow("julianday('2000-01-01 12:00')", "real:2451545.0", DisplayName = "observed: noon on 2000-01-01")]
    [DataRow("julianday('1900-03-01')", "real:2415079.5", DisplayName = "observed: 1900 is no leap year")]
    [DataRow("julianday('2024-01-31','subsec')", "real:2460340.5", DisplayName = "observed: subsec changes nothing")]
    [DataRow("julianday('bad')", "null", DisplayName = "observed: invalid")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

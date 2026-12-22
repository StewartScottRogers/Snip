namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// <c>date(...)</c> (<c>lang_datefunc.html</c> section 1).
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class DateFunctionTests
{
    [TestMethod]
    [DataRow("date('2025-05-29 14:16:00')", "text:2025-05-29", DisplayName = "section 1: YYYY-MM-DD")]
    [DataRow("date('-0044-03-15')", "text:-0044-03-15", DisplayName = "observed: a year before 0")]
    [DataRow("date('2024-01-31','subsec')", "text:2024-01-31", DisplayName = "observed: subsec changes nothing")]
    [DataRow("date('2024-13-31')", "null", DisplayName = "observed: invalid")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

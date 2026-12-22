namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// <c>datetime(...)</c> (<c>lang_datefunc.html</c> section 1).
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class DatetimeFunctionTests
{
    [TestMethod]
    [DataRow("datetime('2025-05-29 14:16:01.99')", "text:2025-05-29 14:16:01", DisplayName = "section 1: YYYY-MM-DD HH:MM:SS")]
    [DataRow("datetime('2025-05-29 14:16:01.99','subsec')", "text:2025-05-29 14:16:01.990", DisplayName = "section 1: with subsec")]
    [DataRow("datetime('2025-05-29 14:16:01.99','+1')", "null", DisplayName = "observed: invalid")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// <c>timediff(A,B)</c> (<c>lang_datefunc.html</c> section 1).
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class TimediffFunctionTests
{
    [TestMethod]
    [DataRow("timediff('2023-02-15','2023-03-15')", "text:-0000-01-00 00:00:00.000", DisplayName = "section 1: a month of 28 days")]
    [DataRow("timediff('2023-03-15','2023-04-15')", "text:-0000-01-00 00:00:00.000", DisplayName = "section 1: a month of 31 days")]
    [DataRow("timediff('2023-04-15','2023-03-15')", "text:+0000-01-00 00:00:00.000", DisplayName = "observed: forward")]
    [DataRow("timediff('2024-01-01','2024-01-01')", "text:+0000-00-00 00:00:00.000", DisplayName = "observed: nothing")]
    [DataRow("timediff('2024-01-01','2024-01-01 00:00:00.001')", "text:-0000-00-00 00:00:00.001", DisplayName = "observed: a millisecond")]
    [DataRow("timediff('2024-01-01 10:00','2023-12-31 11:30')", "text:+0000-00-00 22:30:00.000", DisplayName = "observed: a time under a day")]
    [DataRow("timediff('2024-02-29','2023-02-28')", "text:+0001-00-01 00:00:00.000", DisplayName = "observed: over a leap day")]
    [DataRow("timediff('2001-02-28','2000-05-31')", "text:+0000-08-28 00:00:00.000", DisplayName = "observed: months end early")]
    [DataRow("timediff('2024-02-29','2024-03-31')", "text:-0000-01-02 00:00:00.000", DisplayName = "observed: back past a short month")]
    [DataRow("timediff('2023-03-01','2023-03-31')", "text:-0000-00-30 00:00:00.000", DisplayName = "observed: 30 days, not a month")]
    [DataRow("timediff('9999-12-31','-4713-11-24 12:00')", "text:+14712-01-06 12:00:00.000", DisplayName = "observed: the widest")]
    [DataRow("timediff('-4713-11-24 12:00','9999-12-31')", "text:-14712-01-06 12:00:00.000", DisplayName = "observed: the widest, back")]
    [DataRow("timediff(2460000,2460001.5)", "text:-0000-00-01 12:00:00.000", DisplayName = "observed: Julian days")]
    [DataRow("timediff('2023-02-01 00:10','2023-01-30 24:30')", "text:+-001-11-30 23:40:00.000", DisplayName = "observed: hour 24 passes A at no months")]
    [DataRow("timediff('bad','2023-02-28')", "null", DisplayName = "observed: an invalid A")]
    [DataRow("timediff('2023-02-28','bad')", "null", DisplayName = "observed: an invalid B")]
    [DataRow("timediff('2023-02-28',NULL)", "null", DisplayName = "observed: NULL")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

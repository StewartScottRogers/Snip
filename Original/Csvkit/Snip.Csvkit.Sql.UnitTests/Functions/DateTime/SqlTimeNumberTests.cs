namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// Numeric time values (<c>lang_datefunc.html</c> section 2, format 12) and the modifiers <c>unixepoch</c>,
/// <c>julianday</c> and <c>auto</c> that say what one means (section 3).
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class SqlTimeNumberTests
{
    [TestMethod]
    [DataRow("datetime(2456572.84952685)", "text:2013-10-07 08:23:19", DisplayName = "format 12")]
    [DataRow("datetime(2460000)", "text:2023-02-24 12:00:00", DisplayName = "format 12, an INTEGER")]
    [DataRow("datetime('2460000.5')", "text:2023-02-25 00:00:00", DisplayName = "format 12, as text")]
    [DataRow("datetime(' 2460000.5 ')", "text:2023-02-25 00:00:00", DisplayName = "observed: white space around it")]
    [DataRow("datetime('2.4600005e6')", "text:2023-02-25 00:00:00", DisplayName = "observed: an exponent")]
    [DataRow("datetime('2460000.5x')", "null", DisplayName = "observed: text after it")]
    [DataRow("datetime(0)", "text:-4713-11-24 12:00:00", DisplayName = "section 1: day 0")]
    [DataRow("datetime(5373484.499999)", "text:9999-12-31 23:59:59", DisplayName = "section 5: the last day")]
    [DataRow("datetime(5373484.5)", "null", DisplayName = "section 5: past the last day")]
    [DataRow("datetime(-1)", "null", DisplayName = "observed: a negative day")]
    [DataRow("datetime(5373484.499999999)", "null", DisplayName = "observed: rounds up past the last day")]
    [DataRow("datetime(1092941466,'unixepoch')", "text:2004-08-19 18:51:06", DisplayName = "section 3: unixepoch")]
    [DataRow("datetime('1092941466','UNIXEPOCH')", "text:2004-08-19 18:51:06", DisplayName = "section 3: unixepoch of text")]
    [DataRow("datetime(-1.5,'unixepoch','subsec')", "text:1969-12-31 23:59:58.500", DisplayName = "observed: a negative timestamp")]
    [DataRow("datetime(0.0005,'unixepoch','subsec')", "text:1970-01-01 00:00:00.001", DisplayName = "observed: rounded to a millisecond")]
    [DataRow("datetime(-210866760000,'unixepoch')", "text:-4713-11-24 12:00:00", DisplayName = "observed: the first timestamp")]
    [DataRow("datetime(-210866760001,'unixepoch')", "null", DisplayName = "observed: before the first")]
    [DataRow("datetime(253402300799,'unixepoch')", "text:9999-12-31 23:59:59", DisplayName = "observed: the last timestamp")]
    [DataRow("datetime(253402300800,'unixepoch')", "null", DisplayName = "observed: past the last")]
    [DataRow("datetime(1e999,'unixepoch')", "null", DisplayName = "observed: infinity")]
    [DataRow("datetime('2024-05-15','unixepoch')", "null", DisplayName = "section 3: unixepoch needs a number")]
    [DataRow("datetime(1092941466,'+1 day','unixepoch')", "null", DisplayName = "section 3: unixepoch only comes first")]
    [DataRow("datetime(2460000,'julianday')", "text:2023-02-24 12:00:00", DisplayName = "section 3: julianday")]
    [DataRow("datetime('2024-05-15','julianday')", "null", DisplayName = "section 3: julianday needs a number")]
    [DataRow("datetime(2460000,'+1 day','julianday')", "null", DisplayName = "section 3: julianday only comes first")]
    [DataRow("datetime(99999999,'julianday')", "null", DisplayName = "observed: julianday out of range")]
    [DataRow("datetime(2460000,'auto')", "text:2023-02-24 12:00:00", DisplayName = "section 3: auto, a Julian day")]
    [DataRow("datetime(5373484.499999,'auto')", "text:9999-12-31 23:59:59", DisplayName = "section 3: auto, the last Julian day")]
    [DataRow("datetime(5373485,'auto')", "text:1970-03-04 04:38:05", DisplayName = "section 3: auto, then a timestamp")]
    [DataRow("datetime(1092941466,'auto')", "text:2004-08-19 18:51:06", DisplayName = "section 3: auto, a timestamp")]
    [DataRow("datetime(-1,'auto')", "text:1969-12-31 23:59:59", DisplayName = "section 3: auto, a negative timestamp")]
    [DataRow("datetime(-210866760000,'auto')", "text:-4713-11-24 12:00:00", DisplayName = "section 3: auto, the first timestamp")]
    [DataRow("datetime(-210866760001,'auto')", "null", DisplayName = "section 3: auto, before the first")]
    [DataRow("datetime(253402300799,'auto')", "text:9999-12-31 23:59:59", DisplayName = "section 3: auto, the last timestamp")]
    [DataRow("datetime(253402300800,'auto')", "null", DisplayName = "section 3: auto, past the last")]
    [DataRow("datetime('2024-05-15','auto')", "text:2024-05-15 00:00:00", DisplayName = "section 3: auto is a no-op for text")]
    [DataRow("datetime(2460000,'floor','auto')", "null", DisplayName = "section 3: auto only comes first")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

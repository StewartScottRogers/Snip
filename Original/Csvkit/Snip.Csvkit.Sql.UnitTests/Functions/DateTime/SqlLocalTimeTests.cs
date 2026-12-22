namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// The <c>localtime</c> and <c>utc</c> modifiers (<c>lang_datefunc.html</c> section 3), in United States Eastern
/// Time as sqlite3 shows it under <c>TZ=EST5EDT</c>.
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class SqlLocalTimeTests
{
    [TestMethod]
    [DataRow("datetime('2024-01-15 12:00','localtime')", "text:2024-01-15 07:00:00", DisplayName = "modifier 23, winter")]
    [DataRow("datetime('2024-07-15 12:00:01.234','localtime','subsec')", "text:2024-07-15 08:00:01.234", DisplayName = "modifier 23, summer")]
    [DataRow("datetime(1092941466,'unixepoch','localtime')", "text:2004-08-19 14:51:06", DisplayName = "section 4: a timestamp")]
    [DataRow("datetime('2024-01-15 12:00','utc')", "text:2024-01-15 17:00:00", DisplayName = "modifier 24, winter")]
    [DataRow("datetime('2024-07-15 12:00','utc')", "text:2024-07-15 16:00:00", DisplayName = "modifier 24, summer")]
    [DataRow("datetime('2024-07-15 12:00','localtime','utc')", "text:2024-07-15 12:00:00", DisplayName = "section 3: utc undoes localtime")]
    [DataRow("datetime('2024-01-15 12:00','localtime','+1 day','localtime')", "text:2024-01-16 07:00:00", DisplayName = "observed: localtime once")]
    [DataRow("datetime('2024-07-15 12:00','utc','+1 day','utc')", "text:2024-07-16 16:00:00", DisplayName = "observed: utc once")]
    [DataRow("datetime('2024-01-15 12:00Z','utc')", "text:2024-01-15 12:00:00", DisplayName = "observed: Z is known to be UTC")]
    [DataRow("datetime('2024-01-15 12:00+01:00','utc')", "text:2024-01-15 11:00:00", DisplayName = "observed: so is a time with a zone")]
    [DataRow("datetime('2024-01-15 12:00+00:00','utc')", "text:2024-01-15 17:00:00", DisplayName = "observed: but not +00:00")]
    [DataRow("datetime('12:00+01:00','+0 days','utc')", "text:2000-01-01 11:00:00", DisplayName = "observed: a time alone only once moved")]
    [DataRow("datetime('12:00+01:00','utc')", "text:2000-01-01 16:00:00", DisplayName = "observed: not before")]
    [DataRow("datetime('2024-03-10 06:59:59','localtime')", "text:2024-03-10 01:59:59", DisplayName = "observed: before clocks go forward")]
    [DataRow("datetime('2024-03-10 07:00','localtime')", "text:2024-03-10 03:00:00", DisplayName = "observed: after")]
    [DataRow("datetime('2024-03-10 02:30','utc')", "text:2024-03-10 07:30:00", DisplayName = "observed: a time that was skipped")]
    [DataRow("datetime('2024-03-10 03:00','utc')", "text:2024-03-10 07:00:00", DisplayName = "observed: just after the skip")]
    [DataRow("datetime('2024-11-03 01:30','utc')", "text:2024-11-03 05:30:00", DisplayName = "observed: a time that came twice")]
    [DataRow("datetime('2024-11-03 02:00','utc')", "text:2024-11-03 07:00:00", DisplayName = "observed: just after it")]
    [DataRow("datetime('2040-03-20 12:00','localtime')", "text:2040-03-20 07:00:00", DisplayName = "section 5: 2040 by the clocks of 2000")]
    [DataRow("datetime('1950-04-07 12:00','localtime')", "text:1950-04-07 08:00:00", DisplayName = "section 5: 1950 by the clocks of 2002")]
    [DataRow("datetime('-0002-04-05 12:00','localtime')", "text:-0002-04-05 08:00:00", DisplayName = "section 5: -2 by the clocks of 1998")]
    [DataRow("datetime('1900-03-01 00:00','localtime')", "text:1900-02-29 19:00:00", DisplayName = "observed: a year of the mapped leap year")]
    [DataRow("date('1900-02-29','localtime')", "text:1900-02-28", DisplayName = "observed: a day only the mapped year has")]
    [DataRow("datetime('2024-01-15 12:00','subsec','utc')", "text:2024-01-15 17:00:00", DisplayName = "observed: utc forgets subsec")]
    [DataRow("datetime('2024-01-31','+1 month','utc','floor')", "text:2024-03-02 05:00:00", DisplayName = "observed: utc forgets what floor takes back")]
    [DataRow("datetime('2024-01-31','+1 month','localtime','floor')", "text:2024-02-28 19:00:00", DisplayName = "observed: localtime does not")]
    [DataRow("datetime('-4713-11-24 12:00','localtime')", "null", DisplayName = "observed: before the first instant")]
    [DataRow("datetime('9999-12-31 23:00','utc','-1 day')", "null", DisplayName = "observed: past the last")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("datetime('9999-12-31','+10 day','localtime')")]
    [DataRow("datetime('9999-12-31','+10 day','utc','-20 day')")]
    [DataRow("datetime(1092941466,'localtime')")]
    public void Evaluate_OutsideTheYearsSqliteWorksIn_IsNull(string sql)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual("null", result, "Section 5: outside 0000 to 9999 \"the results of these functions are undefined\" (ADR-0170).");
    }
}

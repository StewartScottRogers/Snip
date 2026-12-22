namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// The texts a time value may be (<c>lang_datefunc.html</c> section 2, formats 1 to 10) and those it may not,
/// which are NULL.
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class SqlTimeTextTests
{
    [TestMethod]
    [DataRow("datetime('2013-10-07')", "text:2013-10-07 00:00:00", DisplayName = "format 1")]
    [DataRow("datetime('2013-10-07 08:23')", "text:2013-10-07 08:23:00", DisplayName = "format 2")]
    [DataRow("datetime('2013-10-07 08:23:19')", "text:2013-10-07 08:23:19", DisplayName = "format 3")]
    [DataRow("datetime('2013-10-07 08:23:19.120','subsec')", "text:2013-10-07 08:23:19.120", DisplayName = "format 4")]
    [DataRow("datetime('2013-10-07T08:23')", "text:2013-10-07 08:23:00", DisplayName = "format 5")]
    [DataRow("datetime('2013-10-07T08:23:19')", "text:2013-10-07 08:23:19", DisplayName = "format 6")]
    [DataRow("datetime('2013-10-07T08:23:19.120','subsec')", "text:2013-10-07 08:23:19.120", DisplayName = "format 7")]
    [DataRow("datetime('08:23')", "text:2000-01-01 08:23:00", DisplayName = "format 8, on 2000-01-01")]
    [DataRow("datetime('08:23:19')", "text:2000-01-01 08:23:19", DisplayName = "format 9")]
    [DataRow("datetime('08:23:19.120','subsec')", "text:2000-01-01 08:23:19.120", DisplayName = "format 10")]
    [DataRow("datetime('2013-10-07T08:23:19.120Z','subsec')", "text:2013-10-07 08:23:19.120", DisplayName = "section 2: Z is a no-op")]
    [DataRow("datetime('2013-10-07 04:23:19.120-04:00','subsec')", "text:2013-10-07 08:23:19.120", DisplayName = "section 2: a zone is subtracted")]
    [DataRow("datetime('2023-01-01 10:00+01:30')", "text:2023-01-01 08:30:00", DisplayName = "section 2: a zone east of UTC")]
    [DataRow("datetime('12:00:00+02:00')", "text:2000-01-01 10:00:00", DisplayName = "section 2: a zone on a time alone")]
    [DataRow("datetime('2023-01-01 10:00:30.1239','subsec')", "text:2023-01-01 10:00:30.124", DisplayName = "section 2: more than three fraction digits")]
    [DataRow("datetime('2023-01-01 10:00:30.5','subsec')", "text:2023-01-01 10:00:30.500", DisplayName = "section 2: one fraction digit")]
    [DataRow("datetime('2023-01-01 10:00:59.9996','subsec')", "text:2023-01-01 10:00:59.999", DisplayName = "observed: a fraction is at most .999")]
    [DataRow("datetime('2023-01-01 10:00z')", "text:2023-01-01 10:00:00", DisplayName = "observed: a lower-case z")]
    [DataRow("datetime('2023-01-01 10:00 -01:30  ')", "text:2023-01-01 11:30:00", DisplayName = "observed: white space around the zone")]
    [DataRow("datetime('2023-01-01 10:00+14:59')", "text:2022-12-31 19:01:00", DisplayName = "observed: the widest zone")]
    [DataRow("datetime('2023-01-01 10:00+15:00')", "null", DisplayName = "observed: no wider zone")]
    [DataRow("datetime('2023-01-01 10:00+01:60')", "null", DisplayName = "observed: a zone's minutes end at 59")]
    [DataRow("datetime('2023-01-01 10:00+0130')", "null", DisplayName = "observed: a zone needs its colon")]
    [DataRow("datetime('2023-01-01Z')", "null", DisplayName = "observed: a zone needs a time")]
    [DataRow("datetime('2023-01-01  T 10:00')", "text:2023-01-01 10:00:00", DisplayName = "observed: any white space and T between")]
    [DataRow("datetime('2023-01-0110:00')", "text:2023-01-01 10:00:00", DisplayName = "observed: nothing between")]
    [DataRow("datetime('2023-01-01t10:00')", "null", DisplayName = "observed: no lower-case t")]
    [DataRow("datetime('2023-01-01T')", "text:2023-01-01 00:00:00", DisplayName = "observed: a date and a bare T")]
    [DataRow("datetime('-0044-03-15')", "text:-0044-03-15 00:00:00", DisplayName = "observed: a year before 0")]
    [DataRow("datetime('-4713-11-24 12:00:00')", "text:-4713-11-24 12:00:00", DisplayName = "observed: the first instant")]
    [DataRow("datetime('-4713-11-24 11:59:59')", "null", DisplayName = "observed: nothing before it")]
    [DataRow("datetime('-4714-12-01')", "null", DisplayName = "observed: no year before -4713")]
    [DataRow("datetime('9999-12-31 23:59:59.999','subsec')", "text:9999-12-31 23:59:59.999", DisplayName = "observed: the last instant")]
    [DataRow("datetime('2023-01-01 24:30')", "text:2023-01-01 24:30:00", DisplayName = "observed: hour 24 stays as written")]
    [DataRow("datetime('9999-12-31 24:00')", "null", DisplayName = "observed: past the end through hour 24")]
    [DataRow("datetime('2023-01-01 25:00')", "null", DisplayName = "observed: no hour 25")]
    [DataRow("datetime('2023-01-01 23:60')", "null", DisplayName = "observed: no minute 60")]
    [DataRow("datetime('2023-01-01 23:59:60')", "null", DisplayName = "observed: no second 60")]
    [DataRow("datetime('2023-02-30')", "text:2023-03-02 00:00:00", DisplayName = "observed: a day past the month's end")]
    [DataRow("datetime('2023-01-32')", "null", DisplayName = "observed: no day 32")]
    [DataRow("datetime('2023-01-00')", "null", DisplayName = "observed: no day 0")]
    [DataRow("datetime('2023-13-01')", "null", DisplayName = "observed: no month 13")]
    [DataRow("datetime('2023-00-01')", "null", DisplayName = "observed: no month 0")]
    [DataRow("datetime('2023-1-1')", "null", DisplayName = "section 2: one-digit parts")]
    [DataRow("datetime('2023-01-01 10')", "null", DisplayName = "section 2: an hour alone")]
    [DataRow("datetime('2023-01-01 10:00:30.')", "null", DisplayName = "section 2: a point without digits")]
    [DataRow("datetime('2023/01/01')", "null", DisplayName = "section 2: slashes")]
    [DataRow("datetime(' 2023-01-01')", "null", DisplayName = "observed: a leading space")]
    [DataRow("datetime('2023-01-01 10:00x')", "null", DisplayName = "observed: text after the time")]
    [DataRow("datetime('２０２３-01-01')", "null", DisplayName = "observed: only ASCII digits")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// The named modifiers (<c>lang_datefunc.html</c> section 3), but those about numbers and time zones.
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class SqlTimeModifiersTests
{
    [TestMethod]
    [DataRow("datetime('2023-12-31','+2 months','ceiling')", "text:2024-03-02 00:00:00", DisplayName = "modifier 14, the default")]
    [DataRow("datetime('2023-12-31','+2 months','floor')", "text:2024-02-29 00:00:00", DisplayName = "modifier 15")]
    [DataRow("datetime('2024-02-29','+1 year','floor')", "text:2025-02-28 00:00:00", DisplayName = "modifier 15, a year on")]
    [DataRow("datetime('2000-01-31','+0001-01-00','floor')", "text:2001-02-28 00:00:00", DisplayName = "modifier 15, after a shift by date")]
    [DataRow("datetime('2024-01-31','floor')", "text:2024-01-31 00:00:00", DisplayName = "modifier 15, nothing to resolve")]
    [DataRow("datetime('2024-02-30','floor')", "text:2024-02-29 00:00:00", DisplayName = "observed: floor takes the date as written")]
    [DataRow("datetime('2024-01-31','+1 month','floor','floor')", "text:2024-02-27 00:00:00", DisplayName = "observed: floor twice takes the days twice")]
    [DataRow("datetime('2024-01-31','+1 month','ceiling','floor')", "text:2024-03-02 00:00:00", DisplayName = "observed: ceiling settles it")]
    [DataRow("datetime('2024-01-31','+1 month','+1 day','floor')", "text:2024-03-03 00:00:00", DisplayName = "observed: a shift by days settles it")]
    [DataRow("datetime('2024-01-31','+1 month','+01:00','floor')", "text:2024-02-29 01:00:00", DisplayName = "observed: a shift by time does not")]
    [DataRow("datetime('2024-05-15 13:14:15','start of month')", "text:2024-05-01 00:00:00", DisplayName = "modifier 16")]
    [DataRow("datetime('2024-05-15 13:14:15','start of year')", "text:2024-01-01 00:00:00", DisplayName = "modifier 17")]
    [DataRow("datetime('2024-05-15 13:14:15','start of day')", "text:2024-05-15 00:00:00", DisplayName = "modifier 18")]
    [DataRow("datetime('2024-05-15 13:14:15','START of Day')", "text:2024-05-15 00:00:00", DisplayName = "observed: any case")]
    [DataRow("datetime('2023-02-31 10:00','start of day')", "text:2023-02-31 00:00:00", DisplayName = "observed: a date past the month's end stays")]
    [DataRow("datetime('2024-05-15 13:14:15','start of  day')", "null", DisplayName = "observed: one space only")]
    [DataRow("datetime('2024-05-15 13:14:15','start of week')", "null", DisplayName = "section 3: no start of week")]
    [DataRow("date('9999-12-31','+1 day','start of month','-1 day')", "null", DisplayName = "observed: from an instant out of range")]
    [DataRow("datetime('01:00+02:00','start of day')", "text:2000-01-01 00:00:00", DisplayName = "observed: the zone of a time alone is dropped")]
    [DataRow("datetime('2024-05-15 13:14:15','weekday 0')", "text:2024-05-19 13:14:15", DisplayName = "modifier 19, Sunday")]
    [DataRow("datetime('2024-05-15 13:14:15','weekday 3')", "text:2024-05-15 13:14:15", DisplayName = "modifier 19, already there")]
    [DataRow("datetime('2024-05-15 13:14:15','weekday 6')", "text:2024-05-18 13:14:15", DisplayName = "modifier 19, Saturday")]
    [DataRow("datetime('2024-05-15 13:14:15','weekday  1.0 ')", "text:2024-05-20 13:14:15", DisplayName = "observed: a whole REAL")]
    [DataRow("datetime('2024-05-15 13:14:15','weekday 7')", "null", DisplayName = "observed: no weekday 7")]
    [DataRow("datetime('2024-05-15 13:14:15','weekday 1.5')", "null", DisplayName = "observed: no weekday 1.5")]
    [DataRow("datetime('2024-05-15 13:14:15','weekday ')", "null", DisplayName = "observed: no number")]
    [DataRow("datetime('01:00+02:00','weekday 6')", "text:2000-01-01 01:00:00", DisplayName = "observed: a time alone without its zone")]
    [DataRow("datetime('2024-01-31','subsec')", "text:2024-01-31 00:00:00.000", DisplayName = "modifier 25")]
    [DataRow("datetime('2024-01-31','SUBSECOND')", "text:2024-01-31 00:00:00.000", DisplayName = "modifier 26")]
    [DataRow("datetime('2023-01-01 24:30','subsec')", "text:2023-01-01 24:30:00.000", DisplayName = "observed: hour 24 stays as written")]
    [DataRow("datetime('2024-01-31','xyz')", "null", DisplayName = "observed: no such modifier")]
    [DataRow("datetime('2024-01-31','')", "null", DisplayName = "observed: an empty modifier")]
    [DataRow("date('2024-02-10','start of month','+1 month','-1 day')", "text:2024-02-29", DisplayName = "section 4: the last day of a month")]
    [DataRow("date('2024-05-15','start of year','+9 months','weekday 2')", "text:2024-10-01", DisplayName = "section 4: the first Tuesday in October")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// The modifiers that add an amount of time (<c>lang_datefunc.html</c> section 3, 1 to 13).
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class SqlTimeShiftTests
{
    [TestMethod]
    [DataRow("datetime('2024-01-31','+5 days')", "text:2024-02-05 00:00:00", DisplayName = "modifier 1")]
    [DataRow("datetime('2024-01-31','1 day')", "text:2024-02-01 00:00:00", DisplayName = "modifier 1, no s, no sign")]
    [DataRow("datetime('2024-01-31','-90 hours')", "text:2024-01-27 06:00:00", DisplayName = "modifier 2")]
    [DataRow("datetime('2024-01-31','90 minutes')", "text:2024-01-31 01:30:00", DisplayName = "modifier 3")]
    [DataRow("datetime('2024-01-31','+1.0005 seconds','subsec')", "text:2024-01-31 00:00:01.001", DisplayName = "modifier 4")]
    [DataRow("datetime('2024-01-31','-1.0005 seconds','subsec')", "text:2024-01-30 23:59:58.999", DisplayName = "modifier 4, rounded away from zero")]
    [DataRow("datetime('2024-03-15','+3 months')", "text:2024-06-15 00:00:00", DisplayName = "modifier 5")]
    [DataRow("datetime('2024-03-15','-15 months')", "text:2022-12-15 00:00:00", DisplayName = "modifier 5, back over a year")]
    [DataRow("datetime('2024-03-15','-1 year')", "text:2023-03-15 00:00:00", DisplayName = "modifier 6")]
    [DataRow("datetime('2024-01-31','+1 DAYS')", "text:2024-02-01 00:00:00", DisplayName = "section 3: any case")]
    [DataRow("datetime('2024-01-31','+1.5e0 days')", "text:2024-02-01 12:00:00", DisplayName = "section 3: any floating point number")]
    [DataRow("datetime('2024-01-31','+1 month')", "text:2024-03-02 00:00:00", DisplayName = "section 3: a month past the shorter month's end")]
    [DataRow("datetime('2024-02-29','+1 year')", "text:2025-03-01 00:00:00", DisplayName = "section 3: a year from 29 February")]
    [DataRow("datetime('2024-01-31','-1.5 months')", "text:2023-12-16 00:00:00", DisplayName = "observed: a part of a month counts 30 days")]
    [DataRow("datetime('2024-01-31','+1.5 years')", "text:2025-08-01 12:00:00", DisplayName = "observed: a part of a year counts 365 days")]
    [DataRow("datetime('2024-01-31','+.5 days')", "text:2024-01-31 12:00:00", DisplayName = "observed: a sign before a bare fraction")]
    [DataRow("datetime('2024-01-31','.5 days')", "null", DisplayName = "observed: no bare fraction without one")]
    [DataRow("datetime('2024-01-31','5. days')", "text:2024-02-05 00:00:00", DisplayName = "observed: a point without digits")]
    [DataRow("datetime('2024-01-31','+1  day')", "text:2024-02-01 00:00:00", DisplayName = "observed: more white space")]
    [DataRow("datetime('2024-01-31','+1day')", "null", DisplayName = "observed: no white space")]
    [DataRow("datetime('2024-01-31','+-5 days')", "null", DisplayName = "observed: two signs")]
    [DataRow("datetime('2024-01-31','+1.2.3 days')", "null", DisplayName = "observed: not a number")]
    [DataRow("datetime('2024-01-31','+1')", "null", DisplayName = "observed: no unit")]
    [DataRow("datetime('2024-01-31','+1 week')", "null", DisplayName = "section 3: no such unit")]
    [DataRow("datetime('2024-01-31','+1 dayss')", "null", DisplayName = "observed: one s only")]
    [DataRow("datetime('2024-01-31','+1 day ')", "null", DisplayName = "observed: a space after")]
    [DataRow("date('9999-12-31','+5373484 days','-5373484 days')", "text:9999-12-31", DisplayName = "observed: out of range and back")]
    [DataRow("date('2000-01-01','+5373485 days','-5373485 days')", "null", DisplayName = "observed: the most days")]
    [DataRow("date('2000-01-01','+128969998335 hours','-128969998335 hours')", "text:2000-01-01", DisplayName = "observed: the most hours")]
    [DataRow("date('2000-01-01','+128969998336 hours','-128969998336 hours')", "null", DisplayName = "observed: one more hour")]
    [DataRow("date('2000-01-01','+7737900007423 minutes','-7737900007423 minutes')", "text:2000-01-01", DisplayName = "observed: the most minutes")]
    [DataRow("date('2000-01-01','+7737900007424 minutes','-7737900007424 minutes')", "null", DisplayName = "observed: one more minute")]
    [DataRow("date('2000-01-01','+464269992787967 seconds','-464269992787967 seconds')", "text:2000-01-01", DisplayName = "observed: the most seconds")]
    [DataRow("date('2000-01-01','+464269992787968 seconds','-464269992787968 seconds')", "null", DisplayName = "observed: one more second")]
    [DataRow("date('9999-12-31','+1 day')", "null", DisplayName = "observed: past the end")]
    [DataRow("date('9999-12-01','+1 month','-1 month')", "null", DisplayName = "observed: past the last year")]
    [DataRow("date('-4713-12-01','-1 year','+1 year')", "null", DisplayName = "observed: before the first year")]
    [DataRow("date('2000-01-01','+1e30 years')", "null", DisplayName = "observed: more years than there are")]
    [DataRow("date('9999-12-31','+1 day','+1 month')", "null", DisplayName = "observed: months from an instant out of range")]
    [DataRow("date('-4713-12-01','+14712 years')", "text:9999-12-01", DisplayName = "observed: to the last year")]
    [DataRow("datetime('2024-01-31','+01:02')", "text:2024-01-31 01:02:00", DisplayName = "modifier 7")]
    [DataRow("datetime('2024-01-31','01:02')", "text:2024-01-31 01:02:00", DisplayName = "modifier 7, no sign")]
    [DataRow("datetime('2024-01-31','-01:02:03')", "text:2024-01-30 22:57:57", DisplayName = "modifier 8")]
    [DataRow("datetime('2024-01-31','+01:02:03.456','subsec')", "text:2024-01-31 01:02:03.456", DisplayName = "modifier 9")]
    [DataRow("datetime('2024-01-31','+24:30')", "text:2024-01-31 00:30:00", DisplayName = "observed: modulo a day")]
    [DataRow("datetime('2024-01-31','-23:00-14:00')", "text:2024-01-30 11:00:00", DisplayName = "observed: less its zone")]
    [DataRow("datetime('2024-01-31','+25:00')", "null", DisplayName = "observed: no hour 25")]
    [DataRow("datetime('2000-01-01','+0001-01-01')", "text:2001-02-02 00:00:00", DisplayName = "modifier 10")]
    [DataRow("datetime('2000-01-01','-0001-01-01')", "text:1998-11-30 00:00:00", DisplayName = "modifier 10, back")]
    [DataRow("datetime('2000-01-01','+0001-01-01 01:02')", "text:2001-02-02 01:02:00", DisplayName = "modifier 11")]
    [DataRow("datetime('2000-01-01','+0001-01-01 01:02:03')", "text:2001-02-02 01:02:03", DisplayName = "modifier 12")]
    [DataRow("datetime('2000-01-01','-0001-01-01 01:02:03.456','subsec')", "text:1998-11-29 22:57:56.544", DisplayName = "modifier 13")]
    [DataRow("datetime('2000-01-01','0001-01-01')", "null", DisplayName = "section 3: modifier 10 needs a sign")]
    [DataRow("datetime('-4713-12-01','+14712-00-06 12:00:00.000')", "text:9999-12-07 12:00:00", DisplayName = "observed: five year digits")]
    [DataRow("datetime('2000-01-01','+001-01-01')", "null", DisplayName = "observed: three year digits")]
    [DataRow("datetime('2000-01-01','+9999-00-00')", "null", DisplayName = "observed: past the last year by a shift by date")]
    [DataRow("datetime('2000-01-01','+0001-12-01')", "null", DisplayName = "observed: at most 11 months")]
    [DataRow("datetime('2000-01-01','+0001-11-31')", "null", DisplayName = "observed: at most 30 days")]
    [DataRow("datetime('2000-01-01','+0001-01-01T01:02')", "null", DisplayName = "observed: T is no separator")]
    [DataRow("datetime('2000-01-01','+0001-01-01 25:00')", "null", DisplayName = "observed: a bad time")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

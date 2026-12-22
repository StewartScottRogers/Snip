namespace Snip.Csvkit.Sql.UnitTests.Functions.DateTime;

/// <summary>
/// <c>strftime(...)</c> and its substitutions (<c>lang_datefunc.html</c> section 1).
/// Rows cite the page or say "observed" for what the sqlite3 3.50.4 shell showed; every answer is the shell's.
/// </summary>
[TestClass]
public sealed class StrftimeFunctionTests
{
    [TestMethod]
    [DataRow("strftime('%d','2024-01-05 03:04:05.678')", "text:05", DisplayName = "section 1: %d")]
    [DataRow("strftime('%e','2024-01-05 03:04:05.678')", "text: 5", DisplayName = "section 1: %e")]
    [DataRow("strftime('%f','2024-01-05 03:04:05.678')", "text:05.678", DisplayName = "section 1: %f")]
    [DataRow("strftime('%F','2024-01-05 03:04:05.678')", "text:2024-01-05", DisplayName = "section 1: %F")]
    [DataRow("strftime('%G','2024-01-05 03:04:05.678')", "text:2024", DisplayName = "section 1: %G")]
    [DataRow("strftime('%g','2024-01-05 03:04:05.678')", "text:24", DisplayName = "section 1: %g")]
    [DataRow("strftime('%H','2024-01-05 03:04:05.678')", "text:03", DisplayName = "section 1: %H")]
    [DataRow("strftime('%I','2024-01-05 03:04:05.678')", "text:03", DisplayName = "section 1: %I")]
    [DataRow("strftime('%j','2024-01-05 03:04:05.678')", "text:005", DisplayName = "section 1: %j")]
    [DataRow("strftime('%J','2024-01-05 03:04:05.678')", "text:2460314.627843495", DisplayName = "section 1: %J")]
    [DataRow("strftime('%k','2024-01-05 03:04:05.678')", "text: 3", DisplayName = "section 1: %k")]
    [DataRow("strftime('%l','2024-01-05 03:04:05.678')", "text: 3", DisplayName = "section 1: %l")]
    [DataRow("strftime('%m','2024-01-05 03:04:05.678')", "text:01", DisplayName = "section 1: %m")]
    [DataRow("strftime('%M','2024-01-05 03:04:05.678')", "text:04", DisplayName = "section 1: %M")]
    [DataRow("strftime('%p','2024-01-05 03:04:05.678')", "text:AM", DisplayName = "section 1: %p")]
    [DataRow("strftime('%P','2024-01-05 03:04:05.678')", "text:am", DisplayName = "section 1: %P")]
    [DataRow("strftime('%R','2024-01-05 03:04:05.678')", "text:03:04", DisplayName = "section 1: %R")]
    [DataRow("strftime('%s','2024-01-05 03:04:05.678')", "text:1704423845", DisplayName = "section 1: %s")]
    [DataRow("strftime('%S','2024-01-05 03:04:05.678')", "text:05", DisplayName = "section 1: %S")]
    [DataRow("strftime('%T','2024-01-05 03:04:05.678')", "text:03:04:05", DisplayName = "section 1: %T")]
    [DataRow("strftime('%U','2024-01-05 03:04:05.678')", "text:00", DisplayName = "section 1: %U")]
    [DataRow("strftime('%u','2024-01-05 03:04:05.678')", "text:5", DisplayName = "section 1: %u")]
    [DataRow("strftime('%V','2024-01-05 03:04:05.678')", "text:01", DisplayName = "section 1: %V")]
    [DataRow("strftime('%w','2024-01-05 03:04:05.678')", "text:5", DisplayName = "section 1: %w")]
    [DataRow("strftime('%W','2024-01-05 03:04:05.678')", "text:01", DisplayName = "section 1: %W")]
    [DataRow("strftime('%Y','2024-01-05 03:04:05.678')", "text:2024", DisplayName = "section 1: %Y")]
    [DataRow("strftime('%%','2024-01-05 03:04:05.678')", "text:%", DisplayName = "section 1: %%")]
    [DataRow("strftime('%H|%I|%k|%l|%p|%P','2024-01-05 12:30')", "text:12|12|12|12|PM|pm", DisplayName = "observed: noon")]
    [DataRow("strftime('%H|%I|%k|%l|%p|%P','2024-01-05 00:30')", "text:00|12| 0|12|AM|am", DisplayName = "observed: midnight")]
    [DataRow("strftime('%H|%I|%k|%l|%p|%P|%T','2021-01-01 24:30')", "text:24|12|24|12|PM|pm|24:30:00", DisplayName = "section 1: hour 24")]
    [DataRow("strftime('%G %g %V %u %U %W %w %j','2023-01-01')", "text:2022 22 52 7 01 00 0 001", DisplayName = "observed: the ISO year before")]
    [DataRow("strftime('%G %g %V %u %U %W %w %j','2020-12-31')", "text:2020 20 53 4 52 52 4 366", DisplayName = "observed: ISO week 53")]
    [DataRow("strftime('%G %g %V %u %U %W %w %j','2024-12-30')", "text:2025 25 01 1 52 53 1 365", DisplayName = "observed: the ISO year after")]
    [DataRow("strftime('%G %g %V %u %U %W %w %j','2018-01-01')", "text:2018 18 01 1 00 01 1 001", DisplayName = "observed: a year starting on Monday")]
    [DataRow("strftime('%Y %F %G %g','-0044-03-15')", "text:-044 -044-03-15 -044 -44", DisplayName = "observed: years before 0")]
    [DataRow("strftime('%Y %G %g','0000-01-01')", "text:0000 -001 -1", DisplayName = "observed: the ISO year before 0")]
    [DataRow("strftime('%F %j %V','2015-06-30 24:40')", "text:2015-07-01 181 26", DisplayName = "observed: hour 24 on a month's last day")]
    [DataRow("strftime('%F %j %U %W %V','2023-12-31 24:30')", "text:2024-01-01 001 00 01 01", DisplayName = "observed: hour 24 on a year's last day")]
    [DataRow("strftime('%s','2024-01-31 00:00:01.234','subsec')", "text:1706659201.234", DisplayName = "section 3: %s with subsec")]
    [DataRow("strftime('%s','1969-12-31 23:59:59.5','subsec')", "text:-0.500", DisplayName = "observed: %s with subsec before 1970")]
    [DataRow("strftime('%S %T','2024-01-31 00:00:01.234','subsec')", "text:01 00:00:01", DisplayName = "observed: %S and %T without it")]
    [DataRow("strftime('%f','2023-01-01 10:00:59.9996')", "text:59.999", DisplayName = "observed: %f at most 59.999")]
    [DataRow("strftime('%f','2023-01-01 10:00:30.0005')", "text:30.000", DisplayName = "observed: %f of the seconds as written")]
    [DataRow("strftime('%J',0)", "text:0", DisplayName = "observed: %J of day 0")]
    [DataRow("strftime('%J','2000-01-01 12:00')", "text:2451545", DisplayName = "observed: %J of a whole day")]
    [DataRow("strftime('héé %d ü','2024-01-05')", "text:héé 05 ü", DisplayName = "observed: text around")]
    [DataRow("strftime('','2024-01-05')", "text:", DisplayName = "observed: an empty format")]
    [DataRow("strftime(1.50,'2024-01-05')", "text:1.5", DisplayName = "observed: a number as the format")]
    [DataRow("strftime('a'||char(0)||'b','2024-01-01')", "text:a", DisplayName = "observed: a format ends at NUL")]
    [DataRow("strftime('%Y %y','2024-01-05')", "null", DisplayName = "section 1: an unsupported substitution")]
    [DataRow("strftime('abc%','2024-01-05')", "null", DisplayName = "observed: a percent sign at the end")]
    [DataRow("strftime()", "null", DisplayName = "observed: no arguments")]
    [DataRow("strftime(NULL,'2024-01-05')", "null", DisplayName = "observed: a NULL format")]
    [DataRow("strftime('text','bad')", "null", DisplayName = "observed: an invalid time")]
    public void Evaluate_Call_ReturnsWhatSqliteReturns(string sql, string expected)
    {
        string result = DateTimeCalls.Describe(sql);

        Assert.AreEqual(expected, result);
    }
}

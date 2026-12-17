namespace Snip.Eza.Metadata.UnitTests;

[TestClass]
public sealed class CustomTimeFormatTests
{
    private static readonly TimeSpan Mountain = TimeSpan.FromHours(-7);
    private static readonly DateTimeOffset December = new(2026, 12, 17, 1, 2, 3, Mountain);
    private static readonly DateTimeOffset March = new(2025, 3, 5, 7, 8, 9, Mountain);
    private static readonly DateTimeOffset Midnight = new(2027, 2, 1, 0, 0, 0, Mountain);
    private static readonly DateTimeOffset Evening = new(2026, 12, 16, 23, 0, 0, Mountain);

    [TestMethod]
    public void Format_MeasuredSpecifiers_MatchEza()
    {
        CustomTimeFormat format = new("%Y/%m/%d %H:%M:%S %a %b %e %j %y %p %I %Z %z %A %B %%");

        Assert.AreEqual("2026/12/17 01:02:03 Thu Dec 17 351 26 AM 01 -07:00 -0700 Thursday December %", format.Format(December));
        Assert.AreEqual("2027/02/01 00:00:00 Mon Feb  1 032 27 AM 12 -07:00 -0700 Monday February %", format.Format(Midnight));
        Assert.AreEqual("2026/12/16 23:00:00 Wed Dec 16 350 26 PM 11 -07:00 -0700 Wednesday December %", format.Format(Evening));
    }

    [TestMethod]
    public void Format_MeasuredPaddingAndCompositeSpecifiers_MatchEza()
    {
        CustomTimeFormat format = new("%k|%l|%P|%u|%w|%C|%D|%F|%T|%R|%:z|%f|%.f|%.3f|%s|%-d|%_m|%0e|%U|%G|%h|%n|%t");

        Assert.AreEqual(" 1| 1|am|4|4|20|12/17/26|2026-12-17|01:02:03|01:02|-07:00|000000000||.000|1797494523|17|12|17|50|2026|Dec|\n|\t", format.Format(December));
        Assert.AreEqual(" 7| 7|am|3|3|20|03/05/25|2025-03-05|07:08:09|07:08|-07:00|000000000||.000|1741183689|5| 3|05|09|2025|Mar|\n|\t", format.Format(March));
    }

    [TestMethod]
    public void Format_PmAndSunday_UseTheirForms()
    {
        DateTimeOffset sunday = new(2026, 12, 20, 15, 4, 5, Mountain);
        CustomTimeFormat format = new("%P %u %w %I %l %r %c %x %X %W %V %g");

        string text = format.Format(sunday);

        Assert.AreEqual("pm 7 0 03  3 03:04:05 PM Sun Dec 20 15:04:05 2026 12/20/26 15:04:05 50 51 26", text);
    }

    [TestMethod]
    [DataRow(8567329L, ".856732900|.856|.856732|.856732900|856|856732|856732900")]
    [DataRow(5000000L, ".500|.500|.500000|.500000000|500|500000|500000000")]
    [DataRow(1234560L, ".123456|.123|.123456|.123456000|123|123456|123456000")]
    public void Format_FractionSpecifiers_WriteTheNanoseconds(long ticks, string expected)
    {
        CustomTimeFormat format = new("%.f|%.3f|%.6f|%.9f|%3f|%6f|%9f");

        string text = format.Format(December.AddTicks(ticks));

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    public void Format_PositiveOffset_HasAPlusSign()
    {
        DateTimeOffset kolkata = new(2026, 12, 17, 1, 2, 3, new TimeSpan(5, 30, 0));

        string text = new CustomTimeFormat("%z %:z").Format(kolkata);

        Assert.AreEqual("+0530 +05:30", text);
    }

    [TestMethod]
    [DataRow("%Q x")]
    [DataRow("x %")]
    [DataRow("%-")]
    [DataRow("%-Q")]
    public void Format_UnknownSpecifierOrLonePercent_Throws(string pattern)
    {
        CustomTimeFormat format = new(pattern);

        Assert.ThrowsExactly<FormatException>(() => format.Format(December));
    }
}

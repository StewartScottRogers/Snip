namespace Snip.Miller;

[TestClass]
public sealed class MillerPosixZoneTests
{
    [TestMethod]
    [DataRow("JST-9", 32_400, "JST")]
    [DataRow("<+0545>-5:45", 20_700, "+0545")]
    [DataRow("LMT+4:56:02", -17_762, "LMT")]
    [DataRow("<-03>3", -10_800, "-03")]
    public void At_ZoneWithoutDaylightTime_IsItsStandardTimeAlways(string text, long offset, string name)
    {
        Assert.AreEqual((offset, name), MillerPosixZone.Parse(text)!.At(0));
    }

    [TestMethod]
    // North: the United States in 2024.
    [DataRow("EST5EDT,M3.2.0,M11.1.0", 1_710_053_999L, "EST")]
    [DataRow("EST5EDT,M3.2.0,M11.1.0", 1_710_054_000L, "EDT")]
    [DataRow("EST5EDT,M3.2.0,M11.1.0", 1_730_613_599L, "EDT")]
    [DataRow("EST5EDT,M3.2.0,M11.1.0", 1_730_613_600L, "EST")]
    [DataRow("EST5EDT", 1_710_054_000L, "EDT")]
    [DataRow("EST5EDT4;M3.2.0/2,M11.1.0/2", 1_710_054_000L, "EDT")]

    // South: daylight time over the turn of the year.
    [DataRow("AEST-10AEDT,M10.1.0,M4.1.0/3", 1_712_419_199L, "AEDT")]
    [DataRow("AEST-10AEDT,M10.1.0,M4.1.0/3", 1_712_419_200L, "AEST")]
    [DataRow("AEST-10AEDT,M10.1.0,M4.1.0/3", 1_728_143_999L, "AEST")]
    [DataRow("AEST-10AEDT,M10.1.0,M4.1.0/3", 1_728_144_000L, "AEDT")]

    // The last week of a month.
    [DataRow("CET-1CEST,M3.5.0,M10.5.0/3", 1_711_846_800L, "CEST")]
    [DataRow("CET-1CEST,M3.5.0,M10.5.0/3", 1_729_990_799L, "CEST")]
    [DataRow("CET-1CEST,M3.5.0,M10.5.0/3", 1_729_990_800L, "CET")]

    // J60 is 1 March in every year, day 60 only in a leap year.
    [DataRow("AAA0BBB,J60/0,J300/0", 1_677_628_800L, "BBB")]
    [DataRow("AAA0BBB,J60/0,J300/0", 1_709_251_200L, "BBB")]
    [DataRow("AAA0BBB,J60/0,J300/0", 1_709_251_199L, "AAA")]
    [DataRow("AAA0BBB,60/0,300/0", 1_677_628_800L, "AAA")]
    [DataRow("AAA0BBB,60/0,300/0", 1_677_715_200L, "BBB")]
    [DataRow("AAA0BBB,60/0,300/0", 1_709_251_200L, "BBB")]
    public void At_ZoneWithDaylightTime_ChangesAtItsDates(string text, long instant, string name)
    {
        Assert.AreEqual(name, MillerPosixZone.Parse(text)!.At(instant).Abbreviation);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("JS-9")]
    [DataRow("JST")]
    [DataRow("JST-9 ")]
    [DataRow("JST-169")]
    [DataRow("JST-9:60")]
    [DataRow("JST-9:00:60")]
    [DataRow("EST5EDT169")]
    [DataRow("EST5EDT,M3.2.0")]
    [DataRow("EST5EDT,M0.2.0,M11.1.0")]
    [DataRow("EST5EDT,M13.2.0,M11.1.0")]
    [DataRow("EST5EDT,M3.0.0,M11.1.0")]
    [DataRow("EST5EDT,M3.6.0,M11.1.0")]
    [DataRow("EST5EDT,M3.2.7,M11.1.0")]
    [DataRow("EST5EDT,J0,J300")]
    [DataRow("EST5EDT,J366,J300")]
    [DataRow("EST5EDT,366,300")]
    [DataRow("EST5EDT,M3.2.0/200,M11.1.0")]
    [DataRow("EST5EDT,M3.2.0,M11.1.0/2:99")]
    public void Parse_TextThatIsNoZone_GivesNothing(string text)
    {
        Assert.IsNull(MillerPosixZone.Parse(text));
    }

    [TestMethod]
    public void Parse_TextLongerThanAZoneString_GivesNothing()
    {
        Assert.IsNull(MillerPosixZone.Parse(new string('A', 300) + "-9"));
    }
}

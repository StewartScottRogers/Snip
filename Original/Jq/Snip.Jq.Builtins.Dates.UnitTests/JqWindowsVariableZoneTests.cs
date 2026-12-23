namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// The zone the Windows C runtime builds from <c>TZ</c>, each answer measured on jq-1.8.2 on Windows (ADR-0230):
/// it refuses no value, and any text after the offset turns the United States' daylight saving time on.
/// </summary>
[TestClass]
public sealed class JqWindowsVariableZoneTests
{
    [TestMethod]
    [DataRow("EST5EDT", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 EDT")]
    [DataRow("EST5", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 03:53:20 -0500 EST")]
    [DataRow("UTC0", "2015-03-05 23:53:41 +0000 UTC", "2015-07-04 08:53:20 +0000 UTC")]
    [DataRow("UTC", "2015-03-05 23:53:41 +0000 UTC", "2015-07-04 08:53:20 +0000 UTC")]
    [DataRow("GMT", "2015-03-05 23:53:41 +0000 GMT", "2015-07-04 08:53:20 +0000 GMT")]
    [DataRow("IST-5:30", "2015-03-06 05:23:41 +0530 IST", "2015-07-04 14:23:20 +0530 IST")]
    [DataRow("IST-05:30:00", "2015-03-06 05:23:41 +0530 IST", "2015-07-04 14:23:20 +0530 IST")]
    [DataRow("AAA+3:15:30", "2015-03-05 20:38:11 -0315 AAA", "2015-07-04 05:37:50 -0315 AAA")]
    [DataRow("AAA-3:15:30BBB", "2015-03-06 03:09:11 +0315 AAA", "2015-07-04 13:08:50 +0415 BBB")]
    [DataRow("AAA+3BBB", "2015-03-05 20:53:41 -0300 AAA", "2015-07-04 06:53:20 -0200 BBB")]
    [DataRow("ABC 5DEF", "2015-03-05 18:53:41 -0500 ABC", "2015-07-04 04:53:20 -0400  5D")]
    [DataRow("ABCD5EFGH", "2015-03-05 23:53:41 +0000 ABC", "2015-07-04 09:53:20 +0100 D5E")]
    [DataRow("AB5CD", "2015-03-05 23:53:41 +0000 AB5", "2015-07-04 09:53:20 +0100 CD")]
    [DataRow("5", "2015-03-05 23:53:41 +0000 5", "2015-07-04 08:53:20 +0000 5")]
    [DataRow("-5", "2015-03-05 23:53:41 +0000 -5", "2015-07-04 08:53:20 +0000 -5")]
    [DataRow(":EST5EDT", "2015-03-05 23:53:41 +0000 :ES", "2015-07-04 09:53:20 +0100 T5E")]
    [DataRow("America/New_York", "2015-03-05 23:53:41 +0000 Ame", "2015-07-04 09:53:20 +0100 ric")]
    [DataRow("Etc/UTC", "2015-03-05 23:53:41 +0000 Etc", "2015-07-04 09:53:20 +0100 /UT")]
    [DataRow("<EST>5<EDT>", "2015-03-05 23:53:41 +0000 <ES", "2015-07-04 09:53:20 +0100 T>5")]
    [DataRow("<+0530>-5:30", "2015-02-11 21:53:41 -3000 <+0", "2015-06-12 07:53:20 -2900 >-5")]
    [DataRow("EST5EDT,M3.2.0,M11.1.0", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 EDT")]
    [DataRow("EST5EDT4,M3.2.0/2,M11.1.0/2", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 EDT")]
    [DataRow("EST+-5EDT", "2015-03-05 23:53:41 +0000 EST", "2015-07-04 09:53:20 +0100 -5E")]
    [DataRow("EST--5EDT", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 -5E")]
    [DataRow("EST5:EDT", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 EDT")]
    [DataRow("EST5:30EDT", "2015-03-05 18:23:41 -0530 EST", "2015-07-04 04:23:20 -0430 EDT")]
    [DataRow("EST5:99", "2015-03-05 17:14:41 -0639 EST", "2015-07-04 02:14:20 -0639 EST")]
    [DataRow("EST5:30:99", "2015-03-05 18:22:02 -0531 EST", "2015-07-04 03:21:41 -0531 EST")]
    [DataRow("EST5:-30", "2015-03-05 19:23:41 -0430 EST", "2015-07-04 05:23:20 -0330 -30")]
    [DataRow("EST5: 30", "2015-03-05 18:23:41 -0530 EST", "2015-07-04 04:23:20 -0430  30")]
    [DataRow("EST5:+30EDT", "2015-03-05 18:23:41 -0530 EST", "2015-07-04 04:23:20 -0430 +30")]
    [DataRow("EST5 EDT", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400  ED")]
    [DataRow("EST5E", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 E")]
    [DataRow("EST5ED", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 ED")]
    [DataRow("EST24", "2015-03-04 23:53:41 -2400 EST", "2015-07-03 08:53:20 -2400 EST")]
    [DataRow("EST25", "2015-03-04 22:53:41 -2500 EST", "2015-07-03 07:53:20 -2500 EST")]
    [DataRow("EST-25EDT", "2015-03-07 00:53:41 +2500 EST", "2015-07-05 10:53:20 +2600 EDT")]
    [DataRow("EST-100", "2015-03-10 03:53:41 +0000 EST", "2015-07-08 12:53:20 +0000 EST")]
    [DataRow("EST1000", "2015-01-23 07:53:41 -0000 EST", "2015-05-23 16:53:20 -0000 EST")]
    [DataRow("EST-1000EDT", "2015-04-16 16:53:41 +0100 EDT", "2015-08-15 01:53:20 +0100 EDT")]
    [DataRow("EST99999", "2003-10-08 08:53:41 -9900 EST", "2004-02-05 17:53:20 -9900 EST")]
    [DataRow("EST596524", "2083-03-24 02:21:57 +2228 EST", "2083-07-22 11:21:36 +2228 EST")]
    [DataRow("EST99999999999", "2015-03-06 00:53:41 +0100 EST", "2015-07-04 09:53:20 +0100 EST")]
    [DataRow("EST-99999999999", "2015-03-05 22:53:41 -0100 EST", "2015-07-04 07:53:20 -0100 EST")]
    [DataRow("EST005EDT", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 EDT")]
    [DataRow("EST5.5EDT", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 .5E")]
    [DataRow("EST5,EDT", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 ,ED")]
    [DataRow("E", "2015-03-05 23:53:41 +0000 E", "2015-07-04 08:53:20 +0000 E")]
    [DataRow("EST", "2015-03-05 23:53:41 +0000 EST", "2015-07-04 08:53:20 +0000 EST")]
    [DataRow("ESTEDT", "2015-03-05 23:53:41 +0000 EST", "2015-07-04 09:53:20 +0100 EDT")]
    [DataRow("EST-", "2015-03-05 23:53:41 +0000 EST", "2015-07-04 08:53:20 +0000 EST")]
    [DataRow("EST-EDT", "2015-03-05 23:53:41 +0000 EST", "2015-07-04 09:53:20 +0100 EDT")]
    [DataRow("EST:30", "2015-03-05 23:23:41 -0030 EST", "2015-07-04 08:23:20 -0030 EST")]
    [DataRow("EST:EDT", "2015-03-05 23:53:41 +0000 EST", "2015-07-04 09:53:20 +0100 EDT")]
    [DataRow("EST0EDT", "2015-03-05 23:53:41 +0000 EST", "2015-07-04 09:53:20 +0100 EDT")]
    [DataRow("est5edt", "2015-03-05 18:53:41 -0500 est", "2015-07-04 04:53:20 -0400 edt")]
    [DataRow("CET-1CEST", "2015-03-06 00:53:41 +0100 CET", "2015-07-04 10:53:20 +0200 CES")]
    [DataRow("NZST-12NZDT", "2015-03-05 23:53:41 +0000 NZS", "2015-07-04 09:53:20 +0100 T-1")]
    [DataRow("XXX-14", "2015-03-06 13:53:41 +1400 XXX", "2015-07-04 22:53:20 +1400 XXX")]
    [DataRow("XXX-15", "2015-03-06 14:53:41 +1500 XXX", "2015-07-04 23:53:20 +1500 XXX")]
    [DataRow("XXX23:59:59YYY", "2015-03-04 23:53:42 -2359 XXX", "2015-07-03 09:53:21 -2259 YYY")]
    [DataRow(" EST5EDT", "2015-03-05 23:53:41 +0000  ES", "2015-07-04 09:53:20 +0100 T5E")]
    [DataRow("EST5EDT ", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 EDT")]
    [DataRow("%z%5", "2015-03-05 18:53:41 -0500 %z%", "2015-07-04 03:53:20 -0500 %z%")]
    [DataRow("ABCDEFGHIJKLMNOPQRSTUVWXYZ5ABC", "2015-03-05 23:53:41 +0000 ABC", "2015-07-04 09:53:20 +0100 DEF")]
    [DataRow("EST5EDT+4", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 EDT")]
    [DataRow("EST5+6EDT", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 EDT")]
    [DataRow("EST++5EDT", "2015-03-05 23:53:41 +0000 EST", "2015-07-04 09:53:20 +0100 EDT")]
    [DataRow("EST+5EDT", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 04:53:20 -0400 EDT")]
    [DataRow("EST- 5EDT", "2015-03-06 04:53:41 +0500 EST", "2015-07-04 14:53:20 +0600  5E")]
    [DataRow("EST5::30EDT", "2015-03-05 18:53:11 -0500 EST", "2015-07-04 04:52:50 -0400 EDT")]
    [DataRow("EST5:30:15:7", "2015-03-05 18:23:26 -0530 EST", "2015-07-04 04:23:05 -0430 :7")]
    [DataRow("EST5:30:", "2015-03-05 18:23:41 -0530 EST", "2015-07-04 03:23:20 -0530 EST")]
    [DataRow("EST5:", "2015-03-05 18:53:41 -0500 EST", "2015-07-04 03:53:20 -0500 EST")]
    [DataRow("EST0:00:01", "2015-03-05 23:53:40 -0000 EST", "2015-07-04 08:53:19 -0000 EST")]
    [DataRow("EST-0:00:01", "2015-03-05 23:53:42 +0000 EST", "2015-07-04 08:53:21 +0000 EST")]
    [DataRow("EST-0:30", "2015-03-06 00:23:41 +0030 EST", "2015-07-04 09:23:20 +0030 EST")]
    [DataRow("EST0:59:59", "2015-03-05 22:53:42 -0059 EST", "2015-07-04 07:53:21 -0059 EST")]
    [DataRow("EST-0:59:59EDT", "2015-03-06 00:53:40 +0059 EST", "2015-07-04 10:53:19 +0159 EDT")]
    [DataRow("UTC-0", "2015-03-05 23:53:41 +0000 UTC", "2015-07-04 08:53:20 +0000 UTC")]
    [DataRow("MST7MDT", "2015-03-05 16:53:41 -0700 MST", "2015-07-04 02:53:20 -0600 MDT")]
    [DataRow("Pacific Standard Time", "2015-03-05 23:53:41 +0000 Pac", "2015-07-04 09:53:20 +0100 ifi")]
    [DataRow("EST5:99999999999", "2015-03-05 18:54:41 -0459 EST", "2015-07-04 03:54:20 -0459 EST")]
    [DataRow("EST-5:-60:-3600EDT", "2015-03-06 03:53:41 +0400 EST", "2015-07-04 13:53:20 +0500 -60")]
    public void LocalTime_InTheZoneTheVariableGives_MatchesJq(string variable, string winter, string summer)
    {
        Assert.AreEqual(
            $"\"{winter}\"\n\"{summer}\"",
            Run("1425599621, 1436000000 | strflocaltime(\"%F %T %z %Z\")", variable));
    }

    [TestMethod]
    [DataRow("Ést5édt", "2015-07-04 04:53:20 -0400 \uFFFDdt")]
    [DataRow("€€€5", "2015-07-04 03:53:20 -0500 \uFFFD\uFFFD\uFFFD")]
    public void ZoneName_WithACharacterOutsideAscii_WritesTheReplacementCharacter(string variable, string expected)
    {
        Assert.AreEqual($"\"{expected}\"", Run("1436000000 | strflocaltime(\"%F %T %z %Z\")", variable));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void LocalTime_VariableUnsetOrEmpty_UsesTheSystemZone(string? variable)
    {
        Assert.AreEqual("\"16 US Mountain Standard Time -0700\"", Run("1425599621 | strflocaltime(\"%H %Z %z\")", variable));
    }

    [TestMethod]
    [DataRow("EST5EDT", 1970, 8_146_800, 25_678_800)]
    [DataRow("EST5EDT", 1978, 7_887_600, 26_024_400)]
    [DataRow("EST5EDT", 1996, 8_406_000, 25_938_000)]
    [DataRow("EST5EDT", 2004, 8_146_800, 26_283_600)]
    [DataRow("EST5EDT", 2006, 7_887_600, 26_024_400)]
    [DataRow("EST5EDT", 2007, 5_986_800, 26_542_800)]
    [DataRow("EST5EDT", 2015, 5_727_600, 26_283_600)]
    [DataRow("EST5EDT", 2032, 6_332_400, 26_888_400)]
    [DataRow("EST5EDT", 2100, 6_246_000, 26_802_000)]
    [DataRow("EST5EDT", 3000, 5_814_000, 26_370_000)]
    [DataRow("AAA-12BBB", 2015, 5_666_400, 26_222_400)]
    [DataRow("XXX5:30:30YYY", 2015, 5_729_430, 26_285_430)]
    public void DaylightSavingTime_StartsAndEndsWhenTheRuntimeSays(string variable, int year, int start, int end)
    {
        string standard = variable[..3];
        string daylight = variable[^3..];
        string program = $"([{year},0,1,0,0,0,0,0] | mktime) as $s | {start - 1}, {start}, {end - 1}, {end} | $s + . | strflocaltime(\"%Z\")";

        Assert.AreEqual($"\"{standard}\"\n\"{daylight}\"\n\"{daylight}\"\n\"{standard}\"", Run(program, variable));
    }

    [TestMethod]
    [DataRow("EST5EDT", "[2015,2,8,1,59,59,0,0]", "3/8/2015 1:59:59 AM -0500 EST Sun 067")]
    [DataRow("EST5EDT", "[2015,2,8,2,0,0,0,0]", "3/8/2015 1:00:00 AM -0500 EST Sun 067")]
    [DataRow("EST5EDT", "[2015,2,8,2,59,59,0,0]", "3/8/2015 1:59:59 AM -0500 EST Sun 067")]
    [DataRow("EST5EDT", "[2015,2,8,3,0,0,0,0]", "3/8/2015 3:00:00 AM -0400 EDT Sun 067")]
    [DataRow("EST5EDT", "[2015,10,1,0,59,59,0,0]", "11/1/2015 12:59:59 AM -0400 EDT Sun 305")]
    [DataRow("EST5EDT", "[2015,10,1,1,30,0,0,0]", "11/1/2015 1:30:00 AM -0500 EST Sun 305")]
    [DataRow("EST5EDT", "[2015,6,40,30,70,80,0,0]", "8/10/2015 7:11:20 AM -0400 EDT Mon 222")]
    [DataRow("EST5EDT", "[1969,11,31,19,0,0,0,0]", "12/31/1969 7:00:00 PM -0500 EST Wed 365")]
    [DataRow("EST5EDT", "[3001,0,19,2,59,59,0,0]", "1/19/3001 2:59:59 AM -0500 EST Mon 019")]
    [DataRow("AAA-14BBB", "[2015,2,8,2,30,0,0,0]", "3/8/2015 1:30:00 AM +1400 AAA Sun 067")]
    public void FormatLocal_NormalisesTheFieldsAsMktimeDoes(string variable, string fields, string expected)
    {
        Assert.AreEqual($"\"{expected}\"", Run($"{fields} | strflocaltime(\"%c %z %Z %a %j\")", variable));
    }

    [TestMethod]
    [DataRow(null, "US Mountain Standard Time|-0700")]
    [DataRow("EST5EDT", "EDT|-0400")]
    [DataRow("IST-5:30", "|+0630")]
    [DataRow("AAA0:30BBB", "BBB|+0030")]
    public void FormatLocal_FieldsMktimeRefuses_WritesTheDaylightNameAndOffset(string? variable, string expected)
    {
        Assert.AreEqual($"\"{expected}\"", Run("[1960,0,1,0,0,0,0,0] | strflocaltime(\"%Z|%z\")", variable));
    }

    // Not measured: the PC jq ran on has no daylight saving time (ADR-0230).
    [TestMethod]
    public void FormatLocal_FieldsMktimeRefusesInASystemZoneWithDaylightTime_WritesItsDaylightNameAndOffset()
    {
        Assert.AreEqual(
            "\"EDT|-0400\"",
            DateProgramRunner.Run("[1960,0,1,0,0,0,0,0] | strflocaltime(\"%Z|%z\")", FixedClock.Eastern));
    }

    [TestMethod]
    [DataRow("EST5EDT", "0", "[1969,11,31,19,0,0,3,364]")]
    [DataRow("EST5EDT", "32536799999", "[3001,0,19,2,59,59,1,18]")]
    [DataRow("XXX100YYY", "259200", "[1969,11,30,20,0,0,2,363]")]
    [DataRow("XXX100YYY", "345600", "[1969,11,31,20,0,0,4,364]")]
    [DataRow("XXX100YYY", "259201", ": error converting number of seconds since epoch to datetime")]
    [DataRow("EST596523", "1425599621", ": error converting number of seconds since epoch to datetime")]
    public void LocalTime_NearTheEndsOfTheRange_MatchesJq(string variable, string seconds, string expected)
    {
        Assert.AreEqual(expected, Run($"{seconds} | localtime", variable));
    }

    [TestMethod]
    public void FormatLocal_FieldsWhoseLocalTimeTheRuntimeCannotWrite_AreLeftAsTheyWere()
    {
        Assert.AreEqual(
            "\"12/30/1969 11:00:00 PM|YYY|-9900\"",
            Run("[1969,11,30,23,0,0,0,0] | strflocaltime(\"%c|%Z|%z\")", "XXX100YYY"));
    }

    private static string Run(string program, string? variable) => DateProgramRunner.Run(program, zoneVariable: variable);
}

namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary><c>strftime/1</c> and <c>strflocaltime/1</c> against jq-1.8.2's Linux build, measured with <c>TZ=MST7</c> (ADR-0211).</summary>
[TestClass]
public sealed class JqGlibcStrftimeTests
{
    /// <summary>The zone glibc builds from <c>TZ=MST7</c>.</summary>
    private static readonly TimeZoneInfo Mountain = TimeZoneInfo.CreateCustomTimeZone("MST7", TimeSpan.FromHours(-7), "MST7", "MST");

    [TestMethod]
    [DataRow("1425599621|strftime(\"%a|%A|%b|%B|%h\")", "\"Thu|Thursday|Mar|March|Mar\"")]
    [DataRow("1425599621|strftime(\"%c|%x|%X|%r\")", "\"Thu Mar  5 23:53:41 2015|03/05/15|23:53:41|11:53:41 PM\"")]
    [DataRow("1425599621|strftime(\"%D|%F|%R|%T\")", "\"03/05/15|2015-03-05|23:53|23:53:41\"")]
    [DataRow("1425599621|strftime(\"%C|%y|%Y|%g|%G\")", "\"20|15|2015|15|2015\"")]
    [DataRow("1425599621|strftime(\"%d|%e|%H|%I|%k|%l|%m|%M|%S\")", "\"05| 5|23|11|23|11|03|53|41\"")]
    [DataRow("1425599621|strftime(\"%j|%U|%V|%W|%u|%w\")", "\"064|09|10|09|4|4\"")]
    [DataRow("1425599621|strftime(\"%p|%P|%s|%z|%Z\")", "\"PM|pm|1425624821|+0000|GMT\"")]
    [DataRow("1425560000|strftime(\"%k|%l|%p|%P|%r\")", "\"12|12|PM|pm|12:53:20 PM\"")]
    [DataRow("1425513600|strftime(\"%k|%l|%I|%p\")", "\" 0|12|12|AM\"")]
    [DataRow("1425599621|strftime(\"%EY|%Ec|%EC|%Ex|%EX|%Ey|%Od|%Om|%OB|%Oy\")", "\"2015|Thu Mar  5 23:53:41 2015|20|03/05/15|23:53:41|15|05|03|March|15\"")]
    public void Strftime_EachConversion_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("1425599621|strftime(\"%n%t%%\")", "\"\\n\\t%\"")]
    [DataRow("1425599621|strftime(\"%f|%q|%v|%+|%J|%:z|%i|%é\")", "\"%f|%q|%v|%+|%J|%:z|%i|%é\"")]
    [DataRow("1425599621|strftime(\"%E|%Eq|%Ed|%Ox|%5Ed|%^Ox\")", "\"%E|%Eq|%Ed|%Ox| %5Ed|%^OX\"")]
    [DataRow("1425599621|strftime(\"%#EB|%#Ea|%#Eh|%^q\")", "\"%#EB|%#Ea|%#EH|%^Q\"")]
    [DataRow("1425599621|strftime(\"%\")", "\"%\"")]
    [DataRow("1425599621|strftime(\"x%\")", "\"x%\"")]
    [DataRow("1425599621|strftime(\"%5\")", "\"   %5\"")]
    public void Strftime_UnknownConversionOrModifier_IsCopiedAsJqDoes(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("1425599621|strftime(\"%^a|%^B|%#a|%#B|%#Z|%#p|%^p|%^P|%#P|%^c|%^r\")", "\"THU|MARCH|THU|MARCH|gmt|pm|PM|pm|pm|THU MAR  5 23:53:41 2015|11:53:41 PM\"")]
    [DataRow("1425599621|strftime(\"%^é|%^5é\")", "\"%^é| %^5é\"")]
    public void Strftime_Flags_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("1425599621|strftime(\"%-d|%_d|%0e|%-e|%_m|%-m|%-j|%_j|%_H\")", "\"5| 5|05|5| 3|3|64| 64|23\"")]
    [DataRow("1425599621|strftime(\"%5Y|%_5d|%-5d|%05e|%5e|%3m\")", "\"02015|    5|    5|00005|    5|003\"")]
    [DataRow("1425599621|strftime(\"%5a|%05a|%_5a|%8D|%5n|%5%|%5p|%12s\")", "\"  Thu|00Thu|  Thu|03/05/15|    \\n|    %|   PM|  1425624821\"")]
    [DataRow("1425599621|strftime(\"%5z|%_z|%-z|%_8z|%08z|%5Z|%^Z\")", "\"    +00000|+   0|+0|       +       0|0000000+00000000|  GMT|GMT\"")]
    [DataRow("1425599621|strflocaltime(\"%5z|%_z|%-z|%_8z|%5Z|%#Z\")", "\"    -00700|- 700|-700|       -     700|  MST|mst\"")]
    [DataRow("1425599621|strftime(\"%-_d|%_-d|%0_d\")", "\" 5|5| 5\"")]
    [DataRow("1425599621|strftime(\"%9q|%_9q\")", "\"      %9q|     %_9q\"")]
    [DataRow("1425599621|strftime(\"%99Y\")", "\"000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000002015\"")]
    [DataRow("1425599621|strftime(\"%104Y\")", "\"00000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000002015\"")]
    [DataRow("1425599621|strftime(\"%105Y\")", ": strftime/1: unknown system failure")]
    [DataRow("1425599621|strftime(\"%99999999999Y\")", ": strftime/1: unknown system failure")]
    public void Strftime_WidthsAndTheBuffersEnd_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("[7,0,1]|strftime(\"%Y|%C|%y|%F|%G|%g\")", "\"7|0|07|7-01-01|7|07\"")]
    [DataRow("[-1,5,1]|strftime(\"%Y|%C|%y|%F|%G|%5Y|%_5Y\")", "\"-1|-1|99|-1-06-01|-1|-0001|   -1\"")]
    [DataRow("[-5,5,1]|strftime(\"%y|%C|%Ey\")", "\"95|-1|95\"")]
    [DataRow("[123,5,1]|strftime(\"%Y|%C|%y\")", "\"123|1|23\"")]
    [DataRow("[2016,0,1]|strftime(\"%G-%V-%u|%g|%U|%W\")", "\"2015-53-5|15|00|00\"")]
    [DataRow("[2014,11,31]|strftime(\"%G-%V-%u|%g|%U|%W\")", "\"2015-01-3|15|52|52\"")]
    [DataRow("[2012,11,31]|strftime(\"%G-%V-%u\")", "\"2013-01-1\"")]
    [DataRow("[2147485547,0,1]|strftime(\"%Y|%C\")", "\"-2147481749|-21474818\"")]
    [DataRow("[2015,0,4]|strftime(\"%u|%w|%U|%W\")", "\"7|0|01|00\"")]
    public void Strftime_YearsAndWeeksAtTheirEdges_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }
}

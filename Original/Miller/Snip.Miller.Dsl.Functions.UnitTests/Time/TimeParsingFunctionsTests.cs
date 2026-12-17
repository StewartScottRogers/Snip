namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on mlr 6.24.0.</summary>
[TestClass]
public sealed class TimeParsingFunctionsTests
{
    [TestMethod]
    [DataRow("%A|%B|%C|%D|%F|%G|%H|%I|%M|%N|%O|%R|%S|%T|%U|%V|%W|%X|%Y|%Z", "Friday|July|20|07/14/17|2017-07-14|2017|02|02|40|987654209|987654209|02:40|00|02:40:00|28|28|28|02:40:00|2017|UTC")]
    [DataRow("%a|%b|%c|%d|%e|%g|%h|%j|%k|%l|%m|%p|%r|%s|%u|%v|%w|%x|%y|%z|%%", "Fri|Jul|Fri Jul 14 02:40:00 2017|14|14|17|Jul|195| 2| 2|07|AM|02:40:00 AM|1500000000|5|14-Jul-2017|5|07/14/17|17|+0000|%")]
    [DataRow("%n%t", "\n\t")]
    [DataRow("%1S|%3S|%6S|%9S", "00.9|00.987|00.987654|00.987654209")]
    [DataRow("%1s|%3N|%1H|%1|%5S x", "00.9s|00.987N|00.9H|00.9|00.98765 x")]
    [DataRow("abc", "abc")]
    [DataRow("%%Y", "%Y")]
    [DataRow("%E", "(error)")]
    [DataRow("%J", "(error)")]
    [DataRow("%Q", "(error)")]
    [DataRow("%f", "(error)")]
    [DataRow("%i", "(error)")]
    [DataRow("%0S", "(error)")]
    [DataRow("%", "(error)")]
    public void FormatSeconds_EachLetter_GivesMillersText(string format, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("strftime", "f:1500000000.987654321", "s:" + format);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("f:1483228800.000001", "%e|%U|%V|%G|%g|%W|%j|%k|%l|%I|%p|%N|%u|%w|%a|%C|%y", " 1|01|52|2016|16|00|001| 0|12|12|AM|000000953|7|0|Sun|20|17")]
    [DataRow("i:1483362005", "%e|%U|%V|%G|%W|%j|%k|%l|%I|%p|%r|%c|%A", " 2|01|01|2017|01|002|13| 1|01|PM|01:00:05 PM|Mon Jan  2 13:00:05 2017|Monday")]
    [DataRow("i:1230768000", "%U|%V|%G|%W|%j", "00|01|2009|00|001")]
    [DataRow("i:1262217600", "%U|%V|%G|%W|%j|%F", "52|53|2009|52|365|2009-12-31")]
    [DataRow("f:-1.5", "%F %T %3S %N %s", "1969-12-31 23:59:58 58.500 500000000 -2")]
    [DataRow("f:-0.25", "%s|%S|%3S|%N", "-1|59|59.750|750000000")]
    [DataRow("i:1500000000", "%N|%3S|%s|%1S|%5S", "000000000|00.000|1500000000|00.0|00.00000")]
    [DataRow("i:-62135596800", "%Y-%m-%d %C %y", "0001-01-01 00 01")]
    [DataRow("i:253402300800", "%Y-%m-%d %C", "10000-01-01 100")]
    [DataRow("i:-62198755200", "%Y|%C|%y|%G", "-0001|00|01|-0002")]
    [DataRow("i:17", "%Y %s", "1970 17")]
    [DataRow("f:1500000000.5", "%3S%3S", "00.50000.500")]
    public void FormatSeconds_Instant_GivesMillersText(string seconds, string format, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("strftime", seconds, "s:" + format);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("s:abc", "s:%Y", "(error)")]
    [DataRow("s:17", "s:%Y", "(error)")]
    [DataRow("empty", "s:%Y", "")]
    [DataRow("absent", "s:%Y", "(error)")]
    [DataRow("true", "s:%Y", "(error)")]
    [DataRow("map", "s:%Y", "(error)")]
    [DataRow("i:1", "i:2", "(error)")]
    [DataRow("i:1", "empty", "(error)")]
    [DataRow("i:1", "absent", "(error)")]
    public void FormatSeconds_NotATime_GivesMillersAnswer(string seconds, string format, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("strftime", seconds, format);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("i:1500000000987654321", "s:%Y-%m-%d %H:%M:%9S %N %s %3S", "2017-07-14 02:40:00.987654321 987654321 1500000000 00.987")]
    [DataRow("i:-1", "s:%F %T %N %6S %s", "1969-12-31 23:59:59 999999999 59.999999 -1")]
    [DataRow("f:1.5", "s:%Y", "(error)")]
    [DataRow("s:abc", "s:%Y", "(error)")]
    [DataRow("empty", "s:%Y", "")]
    [DataRow("absent", "s:%Y", "(error)")]
    [DataRow("i:1", "i:2", "(error)")]
    [DataRow("i:1", "empty", "(error)")]
    public void FormatNanoseconds_Value_GivesMillersText(string nanoseconds, string format, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("strfntime", nanoseconds, format);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("2015-08-28T13:33:21Z", "%Y-%m-%dT%H:%M:%SZ", "1440768801")]
    [DataRow("2015-08-28T13:33:21.345Z", "%Y-%m-%dT%H:%M:%SZ", "1440768801.345")]
    [DataRow("1970-01-01 00:00:00 -0400", "%Y-%m-%d %H:%M:%S %z", "14400")]
    [DataRow("2015-08-28 13:33:21 +0130", "%Y-%m-%d %H:%M:%S %z", "1440763401")]
    [DataRow("2015 -2359", "%Y %z", "1420156740")]
    [DataRow("2015-8-2", "%Y-%m-%d", "1438473600")]
    [DataRow("15-08-28", "%y-%m-%d", "1440720000")]
    [DataRow("70-01-01", "%y-%m-%d", "0")]
    [DataRow("69-01-01", "%y-%m-%d", "-31536000")]
    [DataRow("68-01-01", "%y-%m-%d", "3092601600")]
    [DataRow("2015 240", "%Y %j", "1440720000")]
    [DataRow("2016 366", "%Y %j", "1483142400")]
    [DataRow("aug 28 2015", "%b %d %Y", "1440720000")]
    [DataRow("August 28 2015", "%B %d %Y", "1440720000")]
    [DataRow("2015 Aug", "%Y %h", "1438387200")]
    [DataRow("Friday Aug 28 2015", "%A %b %d %Y", "1440720000")]
    [DataRow("2015 Sat 08 28", "%Y %a %m %d", "1440720000")]
    [DataRow("2015-08-28 01:02:03 PM", "%Y-%m-%d %I:%M:%S %p", "1440766923")]
    [DataRow("2015-08-28 12:02:03 AM", "%Y-%m-%d %I:%M:%S %p", "1440720123")]
    [DataRow("2015 pm 1", "%Y %p %I", "1420117200")]
    [DataRow("2015 1 pm", "%Y %H %p", "1420117200")]
    [DataRow("2015-08-28 13 PM", "%F %H %p", "1440766800")]
    [DataRow("2015-08-28 12 PM", "%F %H %p", "1440763200")]
    [DataRow("2015 0", "%Y %I", "1420070400")]
    [DataRow("2015 7", "%Y %l", "1420095600")]
    [DataRow("2015 7", "%Y %e", "1420588800")]
    [DataRow("2015-08-28 13", "%Y-%m-%d %k", "1440766800")]
    [DataRow("2015-08-28 13:33:21", "%F %T", "1440768801")]
    [DataRow("2015-08-28 13:33", "%F %R", "1440768780")]
    [DataRow("08/28/15", "%D", "1440720000")]
    [DataRow("01/02/15", "%x", "1420156800")]
    [DataRow("01:02:03", "%X", "-62167215477")]
    [DataRow("Fri Aug 28 13:33:21 2015", "%c", "1440768801")]
    [DataRow("2015-08-28 13:33:21 UTC", "%Y-%m-%d %H:%M:%S %Z", "1440768801")]
    [DataRow("2015 EST", "%Y %Z", "1420070400")]
    [DataRow("2015-08-28 13:33:21.250", "%Y-%m-%d %H:%M:%S.%f", "1440768801.25")]
    [DataRow("2015 25", "%Y %f", "1420070400.25")]
    [DataRow("2015 .25", "%Y %f", "1420070400.25")]
    [DataRow("2015 .", "%Y .%f", "1420070400")]
    [DataRow("2015%", "%Y%%", "1420070400")]
    [DataRow("x", "x", "-62167219200")]
    [DataRow("13:33", "%H:%M", "-62167170420")]
    [DataRow("5", "%S", "-62167219195")]
    [DataRow("21.5:", "%S:", "-62167219178.5")]
    [DataRow("21,5Z", "%SZ", "-62167219178.5")]
    [DataRow("21.123456789123Z", "%SZ", "-62167219178.87654")]
    [DataRow("201", "%Y", "-55824249600")]
    [DataRow("2015123", "%Y%m%d", "1449100800")]
    [DataRow("2015 12", "%Y %y", "1325376000")]
    [DataRow("15 2015", "%y %Y", "1420070400")]
    [DataRow("1600-02-29", "%F", "-11670998400")]
    [DataRow("9999-12-31 23:59:59", "%F %T", "253402300799")]
    public void ParseSeconds_Matching_GivesMillersSeconds(string text, string format, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("strptime", "s:" + text, "s:" + format);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("1500000000", "%s")]
    [DataRow("21.5", "%S")]
    [DataRow("21.Z", "%SZ")]
    [DataRow("x", "%S")]
    [DataRow("21.5.", "%S.")]
    [DataRow("21.5 ", "%S%Z")]
    [DataRow("5.5Z", "%SZ")]
    [DataRow("21.5x", "%S")]
    [DataRow("2015-08-28T13:33:21Z", "%Y-%m-%dT%H:%M:%3SZ")]
    [DataRow("2015-08-28 13:33:21 +01:30", "%Y-%m-%d %H:%M:%S %z")]
    [DataRow("2015 Z", "%Y %z")]
    [DataRow("2015 Asia/Tokyo", "%Y %Z")]
    [DataRow("2015 utc", "%Y %Z")]
    [DataRow("2015-08-28 extra", "%Y-%m-%d")]
    [DataRow("2015-08", "%Y-%m-%d")]
    [DataRow("2015-13-28", "%Y-%m-%d")]
    [DataRow("2015 0", "%Y %m")]
    [DataRow("2015 1 0", "%Y %m %d")]
    [DataRow("2015-02-30", "%Y-%m-%d")]
    [DataRow("1900-02-29", "%F")]
    [DataRow("2015 24", "%Y %H")]
    [DataRow("2015 13 PM", "%Y %I %p")]
    [DataRow("2015 60", "%Y %M")]
    [DataRow("2015 60", "%Y %S")]
    [DataRow("2015 366", "%Y %j")]
    [DataRow("2015 0", "%Y %j")]
    [DataRow("2015 0240", "%Y %j")]
    [DataRow("2015 40 8 28", "%Y %j %m %d")]
    [DataRow("abc", "%Y")]
    [DataRow("12345", "%Y")]
    [DataRow("-0001-01-01", "%Y-%m-%d")]
    [DataRow("2015  08", "%Y %m")]
    [DataRow(" 2015", "%Y")]
    [DataRow("2015 Augu", "%Y %b")]
    [DataRow("2015 Aug 28", "%Y %B %d")]
    [DataRow("2015 xx", "%Y %a")]
    [DataRow("2015 xm", "%Y %p")]
    [DataRow("2015 Q", "%Y %Q")]
    [DataRow("2015 %", "%Y %")]
    [DataRow("2015 a", "%Y %n")]
    [DataRow("2015 1", "%Y %U")]
    [DataRow("2015-08-28 123456", "%Y-%m-%d %N")]
    [DataRow(" 2-Aug-2015", "%v")]
    [DataRow("2015", "")]
    public void ParseSeconds_NotMatching_GivesError(string text, string format)
    {
        string actual = TimeFunctionCalls.Invoke("strptime", "s:" + text, "s:" + format);

        Assert.AreEqual("(error)", actual);
    }

    [TestMethod]
    [DataRow("empty", "s:%Y")]
    [DataRow("absent", "s:%Y")]
    [DataRow("i:2015", "s:%Y")]
    [DataRow("s:2015", "i:5")]
    [DataRow("empty", "empty")]
    public void ParseSeconds_NotAString_GivesError(string text, string format)
    {
        string actual = TimeFunctionCalls.Invoke("strptime", text, format);

        Assert.AreEqual("(error)", actual);
    }

    [TestMethod]
    public void ParseSeconds_WholeSeconds_IsAFloat()
    {
        MillerValue actual = TimeFunctionCalls.InvokeValue("strptime", TimeFunctionCalls.CreateContext(TimeProvider.System), "s:2015", "s:%Y");

        Assert.AreEqual(MillerValueKind.Float, actual.Kind);
    }

    [TestMethod]
    [DataRow("s:2015-08-28T13:33:21.345Z", "s:%Y-%m-%dT%H:%M:%SZ", "1440768801345000000")]
    [DataRow("s:2015-08-28T13:33:21.123456789Z", "s:%Y-%m-%dT%H:%M:%SZ", "1440768801123456789")]
    [DataRow("s:1970-01-01 00:00:00 +0200", "s:%Y-%m-%d %H:%M:%S %z", "-7200000000000")]
    [DataRow("s:2015 1", "s:%Y %f", "1420070400100000000")]
    [DataRow("s:2015 .1234567891", "s:%Y %f", "(error)")]
    [DataRow("s:1500000000", "s:%s", "(error)")]
    [DataRow("empty", "s:%Y", "(error)")]
    [DataRow("s:abc", "s:%Y", "(error)")]
    [DataRow("absent", "s:%Y", "(error)")]
    [DataRow("s:2015", "i:1", "(error)")]
    [DataRow("i:1", "s:%Y", "(error)")]
    public void ParseNanoseconds_Text_GivesMillersNanoseconds(string text, string format, string expected)
    {
        string actual = TimeFunctionCalls.Invoke("strpntime", text, format);

        Assert.AreEqual(expected, actual);
    }
}

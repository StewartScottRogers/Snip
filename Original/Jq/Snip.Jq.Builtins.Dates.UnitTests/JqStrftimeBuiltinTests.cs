namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>strftime/1</c> against jq-1.8.2 on Windows in Arizona: the Windows C runtime's conversions in the en-US
/// forms, its <c>#</c> flag and <c>E</c>/<c>O</c> modifiers, its field checks, and jq's buffer of the format's bytes
/// plus 100.
/// </summary>
[TestClass]
public sealed class JqStrftimeBuiltinTests
{
    [TestMethod]
    [DataRow("a", "Thu")]
    [DataRow("A", "Thursday")]
    [DataRow("b", "Mar")]
    [DataRow("B", "March")]
    [DataRow("c", "3/5/2015 11:53:41 PM")]
    [DataRow("C", "20")]
    [DataRow("d", "05")]
    [DataRow("D", "03/05/15")]
    [DataRow("e", " 5")]
    [DataRow("F", "2015-03-05")]
    [DataRow("g", "15")]
    [DataRow("G", "2015")]
    [DataRow("h", "Mar")]
    [DataRow("H", "23")]
    [DataRow("I", "11")]
    [DataRow("j", "064")]
    [DataRow("m", "03")]
    [DataRow("M", "53")]
    [DataRow("n", "\\n")]
    [DataRow("p", "PM")]
    [DataRow("r", "11:53:41 PM")]
    [DataRow("R", "23:53")]
    [DataRow("S", "41")]
    [DataRow("t", "\\t")]
    [DataRow("T", "23:53:41")]
    [DataRow("u", "4")]
    [DataRow("U", "09")]
    [DataRow("V", "10")]
    [DataRow("w", "4")]
    [DataRow("W", "09")]
    [DataRow("x", "3/5/2015")]
    [DataRow("X", "11:53:41 PM")]
    [DataRow("y", "15")]
    [DataRow("Y", "2015")]
    [DataRow("z", "-0700")]
    [DataRow("Z", "US Mountain Standard Time")]
    [DataRow("%", "%")]
    public void Invoke_EachConversion_MatchesJq(string conversion, string expected)
    {
        Assert.AreEqual($"\"<{expected}>\"", DateProgramRunner.Run($"1425599621.5|strftime(\"<%{conversion}>\")"));
    }

    [TestMethod]
    [DataRow("E")]
    [DataRow("O")]
    [DataRow("Q")]
    [DataRow("q")]
    [DataRow("+")]
    [DataRow("f")]
    [DataRow("L")]
    [DataRow("1")]
    [DataRow("i")]
    [DataRow("k")]
    [DataRow("l")]
    [DataRow("P")]
    [DataRow("s")]
    public void Invoke_ConversionTheRuntimeLacks_Fails(string conversion)
    {
        Assert.AreEqual(": strftime/1: unknown system failure", DateProgramRunner.Run($"1425599621.5|strftime(\"<%{conversion}>\")"));
    }

    [TestMethod]
    [DataRow("[2015,2,5]|strftime(\"%A %j %c\")", "\"Sunday 001 3/5/2015 12:00:00 AM\"")]
    [DataRow("[2015,13,5,0,0,0,0,0]|strftime(\"%Y\")", "\"2015\"")]
    [DataRow("[2015,-1,5,0,0,0,0,0]|strftime(\"%Y\")", "\"2015\"")]
    [DataRow("[2015,11,5,0,0,0,0,0]|strftime(\"%Y %b\")", "\"2015 Dec\"")]
    [DataRow("[2015,2,5,0,0,60,0,0]|strftime(\"%S\")", "\"60\"")]
    [DataRow("[2015,2,5,0,0,0,0,365]|strftime(\"%j\")", "\"366\"")]
    [DataRow("[0,2,5,0,0,0,0,0]|strftime(\"%Y\")", "\"0000\"")]
    [DataRow("[1899,2,5,0,0,0,0,0]|strftime(\"%Y\")", "\"1899\"")]
    [DataRow("[9999,2,5,0,0,0,0,0]|strftime(\"%Y\")", "\"9999\"")]
    [DataRow("[123,2,5,0,0,0,0,0]|strftime(\"%C %y %Y %G\")", "\"01 23 0123 0122\"")]
    [DataRow("[2015,2,5,0,0,0,9,0]|strftime(\"%x\")", "\"3/5/2015\"")]
    [DataRow("[2015,2,5,0,0,0,9,0]|strftime(\"%V\")", "\"01\"")]
    [DataRow("[-1,2,5,0,0,0,0,0]|strftime(\"%V\")", "\"52\"")]
    [DataRow("[2017,0,1,0,0,0,0,0]|strftime(\"%G %V\")", "\"2016 52\"")]
    [DataRow("[2015,2,5,0,0,0,9,0]|strftime(\"%c\")", "\"3/5/2015 12:00:00 AM\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%x %X %c\")", "\"3/5/2015 12:00:00 AM 3/5/2015 12:00:00 AM\"")]
    [DataRow("[2015,2,5,0,0,0,9,400]|strftime(\"%D %F\")", "\"03/05/15 2015-03-05\"")]
    [DataRow("[2015,2,5,0,0,0,0,400]|strftime(\"%u\")", "\"7\"")]
    [DataRow("[2015,2,5,0,0,99,0,0]|strftime(\"%H:%M\")", "\"00:00\"")]
    [DataRow("[2015,2,5,0,99,0,0,0]|strftime(\"%I\")", "\"12\"")]
    [DataRow("[2015,2,5,13,0,0,0,0]|strftime(\"%I %p %r\")", "\"01 PM 1:00:00 PM\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%I %p %r\")", "\"12 AM 12:00:00 AM\"")]
    [DataRow("[2015,0,1,0,0,0,4,0]|strftime(\"%U %W %V %G %g\")", "\"00 00 01 2015 15\"")]
    [DataRow("[2016,0,1,0,0,0,5,0]|strftime(\"%U %W %V %G %g\")", "\"00 00 53 2015 15\"")]
    [DataRow("[2014,11,29,0,0,0,1,362]|strftime(\"%U %W %V %G %g\")", "\"52 52 01 2015 15\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%z %Z %y %C\")", "\"-0700 US Mountain Standard Time 15 20\"")]
    [DataRow("[99999,2,5,0,0,0,0,0]|strftime(\"%z\")", "\"-0700\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%%%n\")", "\"%\\n\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"é%Y\")", "\"é2015\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"\")", "\"\"")]
    public void Invoke_BrokenDownTime_GoesToTheRuntimeUnnormalised(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program));
    }

    [TestMethod]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%#d %#j %#x %#c\")", "\"5 1 Sunday, March 5, 2015 Sunday, March 5, 2015 12:00:00 AM\"")]
    [DataRow(
        "[2015,2,5,0,0,0,0,0]|strftime(\"%#H %#e %#D %#F %#R %#T %#U %#y %#Y %#m %#M %#S %#I %#r %#p %#a %#V %#g %#G %#w %#u %#z %#Z %#n %#%\")",
        "\"0 5 3/5/15 2015-3-5 0:0 0:0:0 1 15 2015 3 0 0 12 12:00:00 AM AM Sun 52 14 2014 0 7 -0700 US Mountain Standard Time \\n %\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%Ex %EX %Ec %OH %Oy %E%\")", "\"3/5/2015 12:00:00 AM 3/5/2015 12:00:00 AM 00 15 %\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%#Ed\")", "\"5\"")]
    public void Invoke_FlagsAndModifiers_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program));
    }

    [TestMethod]
    [DataRow("[2015,2,32,0,0,0,0,0]|strftime(\"%d\")")]
    [DataRow("[2015,2,0,0,0,0,0,0]|strftime(\"%e\")")]
    [DataRow("[2015,2,0,0,0,0,0,0]|strftime(\"%d\")")]
    [DataRow("[2015,2,5,24,0,0,0,0]|strftime(\"%H\")")]
    [DataRow("[2015,2,5,0,60,0,0,0]|strftime(\"%M\")")]
    [DataRow("[2015,2,5,0,0,61,0,0]|strftime(\"%S\")")]
    [DataRow("[2015,2,5,0,0,0,7,0]|strftime(\"%a\")")]
    [DataRow("[2015,2,5,0,0,0,0,366]|strftime(\"%j\")")]
    [DataRow("[-5,2,5,0,0,0,0,0]|strftime(\"%Y\")")]
    [DataRow("[-1,2,5,0,0,0,0,0]|strftime(\"%Y\")")]
    [DataRow("[10000,2,5,0,0,0,0,0]|strftime(\"%Y\")")]
    [DataRow("[2015,12,5,0,0,0,0,0]|strftime(\"%m\")")]
    [DataRow("[2015,12,5,0,0,0,0,0]|strftime(\"%b\")")]
    [DataRow("[2015,12,5,0,0,0,0,0]|strftime(\"%x\")")]
    [DataRow("[2015,2,5,0,0,0,9,0]|strftime(\"%#x\")")]
    [DataRow("[2015,2,5,0,0,0,9,0]|strftime(\"%U\")")]
    [DataRow("[2015,2,5,0,0,0,0,400]|strftime(\"%U\")")]
    [DataRow("[2015,2,5,0,99,0,0,0]|strftime(\"%H %R\")")]
    [DataRow("[2015,2,5,0,99,0,0,0]|strftime(\"%T\")")]
    [DataRow("[2015,2,5,30,0,0,0,0]|strftime(\"%p\")")]
    [DataRow("[2015,2,5,30,0,0,0,0]|strftime(\"%I\")")]
    [DataRow("[2015,2,5,30,0,0,0,0]|strftime(\"%X\")")]
    [DataRow("[]|strftime(\"%Y %m %d\")")]
    [DataRow("[2015]|strftime(\"%Y %m %d %a\")")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%-d\")")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"ab%\")")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%#\")")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%#E\")")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(\"%E#d\")")]
    [DataRow("[2015,12,5,0,0,0,0,0]|strftime(\"%B\")")]
    [DataRow("[-1,2,5,0,0,0,0,0]|strftime(\"%C\")")]
    [DataRow("[-1,2,5,0,0,0,0,0]|strftime(\"%g\")")]
    [DataRow("[-1,2,5,0,0,0,0,0]|strftime(\"%G\")")]
    [DataRow("[-1,2,5,0,0,0,0,0]|strftime(\"%y\")")]
    [DataRow("[2015,2,5,0,0,0,7,0]|strftime(\"%u\")")]
    [DataRow("[2015,2,5,0,0,0,7,0]|strftime(\"%w\")")]
    [DataRow("[2015,2,5,0,0,0,9,0]|strftime(\"%W\")")]
    [DataRow("[2015,2,5,0,0,0,-1,0]|strftime(\"%A\")")]
    [DataRow("[2015,2,5,-1,0,0,0,0]|strftime(\"%H\")")]
    [DataRow("[2015,2,5,0,-1,0,0,0]|strftime(\"%M\")")]
    [DataRow("[2015,2,5,0,0,-1,0,0]|strftime(\"%S\")")]
    [DataRow("[2015,2,5,0,0,0,0,-1]|strftime(\"%j\")")]
    [DataRow("[2015,2,5,0,0,0,0,-1]|strftime(\"%W\")")]
    [DataRow("[2015,2,5,0,0,0,9,0]|strftime(\"%#c\")")]
    [DataRow("[2015,2,5,24,0,0,0,0]|strftime(\"%c\")")]
    public void Invoke_FieldOutOfRangeOrUnknownConversion_Fails(string program)
    {
        Assert.AreEqual(": strftime/1: unknown system failure", DateProgramRunner.Run(program));
    }

    [TestMethod]
    [DataRow("%c%c%c%c%c x", true)]
    [DataRow("%c%c%c%c%cxxxxxxxxx", true)]
    [DataRow("%c%c%c%c%c%Y%Y%Y%Y%B%#d", true)]
    [DataRow("%c%c%c%c%c%Y%Y%Y%Y%Y", false)]
    [DataRow("%c%c%c%c%c%c", false)]
    public void Invoke_LongResult_FailsPastTheFormatsBytesPlusOneHundred(string format, bool fits)
    {
        string actual = DateProgramRunner.Run($"[2015,2,5,0,0,0,0,0]|strftime(\"{format}\")");
        Assert.AreEqual(fits, !actual.StartsWith(':'), actual);
    }

    [TestMethod]
    [DataRow("1436000000|strftime(\"%c %z %Z\")", "\"7/4/2015 8:53:20 AM -0500 EST\"")]
    public void Invoke_ZoneConversions_NameStandardTimeWhateverTheFields(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, FixedClock.Eastern));
    }

    [TestMethod]
    [DataRow("1425599621|strftime(\"%Y\",\"%m\")", "\"2015\"\n\"03\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strftime(1)", ": strftime/1 requires a string format")]
    [DataRow("\"x\"|strftime(\"%Y\")", ": strftime/1 requires parsed datetime inputs")]
    [DataRow("[2015,\"a\"]|strftime(\"%Y\")", ": strftime/1 requires parsed datetime inputs")]
    [DataRow("1e20|strftime(\"%Y\")", ": error converting number of seconds since epoch to datetime")]
    [DataRow("-1|strftime(\"%H\")", "\"23\"")]
    public void Invoke_OtherInputs_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program));
    }
}

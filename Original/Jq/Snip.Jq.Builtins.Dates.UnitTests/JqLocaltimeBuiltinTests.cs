using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>localtime</c> against jq-1.8.2 on Windows in Arizona (UTC-7, no daylight saving time) and under
/// <c>TZ=EST5EDT</c>, with the C runtime's range of 0 to 3001-01-19T07:59:59Z.
/// </summary>
[TestClass]
public sealed class JqLocaltimeBuiltinTests
{
    [TestMethod]
    [DataRow("1425599621|localtime", "[2015,2,5,16,53,41,4,63]")]
    [DataRow("1425599621.25|localtime", "[2015,2,5,16,53,41.25,4,63]")]
    [DataRow("0|localtime", "[1969,11,31,17,0,0,3,364]")]
    [DataRow("0.5|localtime", "[1969,11,31,17,0,0.5,3,364]")]
    [DataRow("-0.5|localtime", "[1969,11,31,17,0,0.5,3,364]")]
    [DataRow("25200|localtime", "[1970,0,1,0,0,0,4,0]")]
    [DataRow("25199|localtime", "[1969,11,31,23,59,59,3,364]")]
    [DataRow("32535215999|localtime", "[3000,11,31,16,59,59,3,364]")]
    [DataRow("32536799999|localtime", "[3001,0,19,0,59,59,1,18]")]
    [DataRow("-1|localtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("32536800000|localtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("1e20|localtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("\"x\"|localtime", ": localtime requires numeric inputs")]
    public void Invoke_SecondsInArizona_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program));
    }

    [TestMethod]
    [DataRow("1436000000|localtime", "[2015,6,4,4,53,20,6,184]")]
    [DataRow("1436000000|localtime|mktime", "1435985600")]
    public void Invoke_SecondsUnderDaylightSavingTime_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, FixedClock.Eastern));
    }

    [TestMethod]
    public void Invoke_NaN_RaisesTheConversionError()
    {
        JqLocaltimeBuiltin localtime = new(new JqWindowsCLibrary(FixedClock.Arizona));
        JqError error = Assert.ThrowsExactly<JqError>(() => localtime.Invoke(new JqNumber(double.NaN), []));
        Assert.AreEqual("error converting number of seconds since epoch to datetime", error.Message);
    }
}

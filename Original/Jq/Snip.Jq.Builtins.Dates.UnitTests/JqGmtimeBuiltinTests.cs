using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>gmtime</c> against jq-1.8.2 on Windows (<c>jq -nc PROGRAM</c>), including the C runtime's range of
/// 1969-12-31T12:00:00Z to 3001-01-19T21:59:59Z.
/// </summary>
[TestClass]
public sealed class JqGmtimeBuiltinTests
{
    [TestMethod]
    [DataRow("1425599621|gmtime", "[2015,2,5,23,53,41,4,63]")]
    [DataRow("1425599621.123|gmtime", "[2015,2,5,23,53,41.12299990653992,4,63]")]
    [DataRow("0|gmtime", "[1970,0,1,0,0,0,4,0]")]
    [DataRow("-1|gmtime", "[1969,11,31,23,59,59,4,364]")]
    [DataRow("-1.5|gmtime", "[1969,11,31,23,59,59.5,4,364]")]
    [DataRow("-0.5|gmtime", "[1970,0,1,0,0,0.5,4,0]")]
    [DataRow("-43200|gmtime", "[1969,11,31,12,0,0,4,364]")]
    [DataRow("-43200.5|gmtime", "[1969,11,31,12,0,0.5,4,364]")]
    [DataRow("1e10|gmtime", "[2286,10,20,17,46,40,6,323]")]
    [DataRow("1456790400|gmtime", "[2016,2,1,0,0,0,2,60]")]
    [DataRow("32536850399|gmtime", "[3001,0,19,21,59,59,1,18]")]
    [DataRow("-43201|gmtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("-86400.25|gmtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("32536850400|gmtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("1e20|gmtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("\"x\"|gmtime", ": gmtime requires numeric inputs")]
    [DataRow("null|gmtime", ": gmtime requires numeric inputs")]
    public void Invoke_Seconds_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program));
    }

    [TestMethod]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    [DataRow(double.NegativeInfinity)]
    public void Invoke_NaNOrInfinity_RaisesTheConversionError(double seconds)
    {
        JqError error = Assert.ThrowsExactly<JqError>(() => new JqGmtimeBuiltin(new JqWindowsCLibrary(FixedClock.Arizona)).Invoke(new JqNumber(seconds), []));
        Assert.AreEqual("error converting number of seconds since epoch to datetime", error.Message);
    }
}

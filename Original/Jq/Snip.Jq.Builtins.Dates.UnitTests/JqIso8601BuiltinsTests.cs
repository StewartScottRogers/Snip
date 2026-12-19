namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// builtin.jq's <c>todate</c>, <c>todateiso8601</c>, <c>fromdate</c> and <c>fromdateiso8601</c> against jq-1.8.2 on
/// Windows: each name gives the same answers, as jq defines the first two through the others.
/// </summary>
[TestClass]
public sealed class JqIso8601BuiltinsTests
{
    [TestMethod]
    [DataRow("todate")]
    [DataRow("todateiso8601")]
    public void Invoke_ToDate_MatchesJq(string name)
    {
        Assert.AreEqual("\"2015-03-05T23:53:41Z\"", DateProgramRunner.Run($"1425599621|{name}"));
        Assert.AreEqual("\"2015-03-05T23:53:41Z\"", DateProgramRunner.Run($"1425599621.9|{name}"));
        Assert.AreEqual("\"2015-03-05T23:51:47Z\"", DateProgramRunner.Run($"[2015,2,5,23,51,47.5,4,63]|{name}"));
        Assert.AreEqual("\"1970-01-01T00:00:01Z\"", DateProgramRunner.Run($"try (1|{name}) catch ."));
        Assert.AreEqual(": strftime/1 requires parsed datetime inputs", DateProgramRunner.Run($"\"x\"|{name}"));
        Assert.AreEqual(": error converting number of seconds since epoch to datetime", DateProgramRunner.Run($"1e20|{name}"));
    }

    [TestMethod]
    [DataRow("fromdate")]
    [DataRow("fromdateiso8601")]
    public void Invoke_FromDate_MatchesJq(string name)
    {
        Assert.AreEqual("1425599507", DateProgramRunner.Run($"\"2015-03-05T23:51:47Z\"|{name}"));
        Assert.AreEqual("1425599507", DateProgramRunner.Run($"\"2015-03-05T23:51:47Z junk\"|{name}"));
        Assert.AreEqual(
            ": date \"x\" does not match format \"%Y-%m-%dT%H:%M:%SZ\"",
            DateProgramRunner.Run($"\"x\"|{name}"));
        Assert.AreEqual(
            ": date \"2015-03-05T23:51:47\" does not match format \"%Y-%m-%dT%H:%M:%SZ\"",
            DateProgramRunner.Run($"\"2015-03-05T23:51:47\"|{name}"));
        Assert.AreEqual(": strptime/1 requires string inputs and arguments", DateProgramRunner.Run($"1|{name}"));
        Assert.AreEqual(": invalid gmtime representation", DateProgramRunner.Run($"\"1960-01-01T00:00:00Z\"|{name}"));
    }
}

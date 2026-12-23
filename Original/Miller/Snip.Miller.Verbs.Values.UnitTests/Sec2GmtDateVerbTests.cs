using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Values;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class Sec2GmtDateVerbTests
{
    [TestMethod]
    [DataRow("a,b,c,d,e,nosuch,a", "a=1970-01-01,b=2017-07-14,c=,d=x,e=1969-12-31\n")]
    [DataRow("b", "a=1,b=2017-07-14,c=,d=x,e=-3\n")]
    [DataRow("--", "a=1,b=1500000000.5,c=,d=x,e=-3\n")]
    public void Run_FieldNames_GivesDatesForNumbers(string fieldNames, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(Sec2GmtDateVerb.Entry).Run("a=1,b=1500000000.5,c=,d=x,e=-3\n", fieldNames));

    [TestMethod]
    [DataRow(new string[0], "mlr sec2gmtdate: field names required\n", 1)]
    [DataRow(new[] { "-x", "a" }, "mlr sec2gmtdate: option \"-x\" not recognized\n", 1)]
    [DataRow(new[] { "" }, "panic: runtime error: index out of range [0] with length 0\n", 2)]
    public void Parse_WrongArguments_IsRefused(string[] flags, string expectedError, int expectedExitCode)
    {
        VerbParseResult result = new VerbTestRun(Sec2GmtDateVerb.Entry).Parse(flags);

        Assert.AreEqual((expectedError, expectedExitCode), (result.StandardError, result.ExitCode));
    }
}

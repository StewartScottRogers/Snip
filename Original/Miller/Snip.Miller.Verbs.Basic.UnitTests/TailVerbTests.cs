namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class TailVerbTests
{
    [TestMethod]
    public void Parse_NoFlags_PassesLastTen()
    {
        string output = VerbRun.Output(TailVerb.Verb, Fixtures.Abixy);

        Assert.AreEqual(Fixtures.Abixy, output);
    }

    [TestMethod]
    [DataRow(new[] { "-n", "2" }, new[] { 4, 5 })]
    [DataRow(new[] { "-n", "1", "-g", "a" }, new[] { 1, 4, 5 })]
    [DataRow(new[] { "-n", "+3" }, new[] { 3, 4, 5 })]
    [DataRow(new[] { "-n", "+2", "-g", "b" }, new[] { 2, 4, 5 })]
    [DataRow(new[] { "-n", "-2" }, new[] { 4, 5 })]
    [DataRow(new[] { "-n", "+0" }, new[] { 1, 2, 3, 4, 5 })]
    public void Parse_Count_PassesMillersRecords(string[] flags, int[] expectedLines)
    {
        string output = VerbRun.Output(TailVerb.Verb, Fixtures.Abixy, flags);

        Assert.AreEqual(Fixtures.AbixyLines(expectedLines), output);
    }

    [TestMethod]
    [DataRow("-g", "a")]
    [DataRow("-n", "+1")]
    public void Parse_GroupFieldMissing_DropsRecord(string flag, string value)
    {
        string output = VerbRun.Output(TailVerb.Verb, Fixtures.Mixed, "-g", "a", flag, value);

        Assert.AreEqual("a=1,b=2,c=3\n", output);
    }

    [TestMethod]
    // mlr 6.24.0 panics here mid-stream (index out of range [0] with length 0); Snip passes nothing instead (ADR-0124).
    public void Parse_SmallestCount_PassesNothing()
    {
        string output = VerbRun.Output(TailVerb.Verb, Fixtures.Mixed, "-n", "-9223372036854775808");

        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    public void Parse_UnknownFlag_WritesUsageThenMessage()
    {
        VerbParse parse = VerbRun.Failure(TailVerb.Verb, "-q", "abixy");

        Assert.AreEqual(MeasuredHelp.Tail + "mlr tail: option \"-q\" not recognized\n", parse.ErrorText);
    }

    [TestMethod]
    [DataRow(new[] { "-n", "abc" }, "mlr tail: could not scan flag \"abc\" argument \"abc\" as int\n")]
    [DataRow(new[] { "-g" }, "mlr tail: option \"-g\" missing argument(s)\n")]
    [DataRow(new[] { "-n" }, "panic: runtime error: index out of range [3] with length 3\n")]
    public void Parse_BadFlag_GivesMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(TailVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.Tail, TailVerb.Usage);
    }

    // Measured: mlr 6.24.0 with then put -q 'print NR'.
    [TestMethod]
    [DataRow(new[] { "-n", "1", "-g", "k" }, "3,4")]
    [DataRow(new[] { "-n", "3" }, "3,4,5")]
    [DataRow(new[] { "-n", "+4" }, "4,5")]
    public void Parse_GivesTheNextVerbEachRecordsOwnContext(string[] flags, string expected)
    {
        string numbers = VerbRun.RecordNumbers(TailVerb.Verb, Fixtures.Numbered, flags);

        Assert.AreEqual(expected, numbers);
    }
}

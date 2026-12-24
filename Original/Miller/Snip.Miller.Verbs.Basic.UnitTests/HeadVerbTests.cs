using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class HeadVerbTests
{
    [TestMethod]
    public void Parse_NoFlags_PassesFirstTen()
    {
        string output = VerbRun.Output(HeadVerb.Verb, Fixtures.Abixy);

        Assert.AreEqual(Fixtures.Abixy, output);
    }

    [TestMethod]
    [DataRow(new[] { "-n", "2" }, new[] { 1, 2 })]
    [DataRow(new[] { "-n", "1", "-g", "a" }, new[] { 1, 2, 3 })]
    [DataRow(new[] { "-n", "-2" }, new[] { 1, 2, 3 })]
    [DataRow(new[] { "-n", "-1", "-g", "a" }, new[] { 2, 3 })]
    [DataRow(new[] { "-n", "0" }, new int[0])]
    [DataRow(new[] { "-n", "+2" }, new[] { 1, 2 })]
    public void Parse_Count_PassesMillersRecords(string[] flags, int[] expectedLines)
    {
        string output = VerbRun.Output(HeadVerb.Verb, Fixtures.Abixy, flags);

        Assert.AreEqual(Fixtures.AbixyLines(expectedLines), output);
    }

    [TestMethod]
    public void Parse_GroupFieldMissing_DropsRecord()
    {
        string output = VerbRun.Output(HeadVerb.Verb, Fixtures.Mixed, "-g", "a");

        Assert.AreEqual("a=1,b=2,c=3\n", output);
    }

    [TestMethod]
    // mlr 6.24.0 panics here mid-stream (index out of range [0] with length 0); Snip passes every record instead (ADR-0124).
    public void Parse_SmallestCount_PassesEveryRecord()
    {
        string output = VerbRun.Output(HeadVerb.Verb, Fixtures.Mixed, "-n", "-9223372036854775808");

        Assert.AreEqual(Fixtures.Mixed, output);
    }

    [TestMethod]
    public void Parse_UnknownFlag_WritesUsageThenMessage()
    {
        VerbParse parse = VerbRun.Failure(HeadVerb.Verb, "-q", "abixy");

        Assert.AreEqual(MeasuredHelp.Head + "mlr head: option \"-q\" not recognized\n", parse.ErrorText);
        Assert.AreEqual(1, parse.ExitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-n", "x" }, "mlr head: could not scan flag \"x\" argument \"x\" as int\n")]
    [DataRow(new[] { "-n", "--" }, "mlr head: could not scan flag \"--\" argument \"--\" as int\n")]
    [DataRow(new[] { "-n", "99999999999999999999" }, "mlr head: could not scan flag \"99999999999999999999\" argument \"99999999999999999999\" as int\n")]
    [DataRow(new[] { "-g" }, "mlr head: option \"-g\" missing argument(s)\n")]
    public void Parse_BadFlag_GivesMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(HeadVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
    }

    [TestMethod]
    public void Parse_CountMissingAtEnd_PanicsAsMillerDoes()
    {
        VerbParse parse = VerbRun.Failure(HeadVerb.Verb, "-n");

        Assert.AreEqual("panic: runtime error: index out of range [3] with length 3\n", parse.ErrorText);
        Assert.AreEqual(2, parse.ExitCode);
    }

    [TestMethod]
    public void Parse_Help_AsksForHelp()
    {
        VerbParse parse = HeadVerb.Parse(["head", "--help"], 0);

        Assert.AreEqual(VerbParseOutcome.HelpRequested, parse.Outcome);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.Head, HeadVerb.Usage);
    }

    [TestMethod]
    [DataRow(new[] { "-n", "2" }, true)]
    [DataRow(new[] { "-n", "3" }, false, DisplayName = "no record past the count yet")]
    [DataRow(new[] { "-n", "1", "-g", "i" }, false, DisplayName = "grouped")]
    [DataRow(new[] { "-n", "-1" }, false, DisplayName = "all but the last")]
    public void Transform_ThreeRecords_IgnoresFurtherRecordsOnlyPastAnUngroupedCount(string[] flags, bool expected)
    {
        IInputLimitingTransformer head = (IInputLimitingTransformer)HeadVerb.Parse(["head", .. flags], 0).Transformer!;
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "x", FileNumber = 1 };
        for (int count = 0; count < 3; count++)
        {
            MillerMap record = new();
            record.Put("i", MillerValue.FromInt(1));
            head.TransformRecord(record, context, new RecordListSink());
        }

        Assert.AreEqual(expected, head.IgnoresFurtherRecords);
    }

    // Measured: mlr 6.24.0 with then put -q 'print NR'.
    [TestMethod]
    [DataRow(new[] { "-n", "-2" }, "1,2,3")]
    [DataRow(new[] { "-n", "-1", "-g", "k" }, "1,2")]
    [DataRow(new[] { "-n", "2" }, "1,2")]
    public void Parse_GivesTheNextVerbEachRecordsOwnContext(string[] flags, string expected)
    {
        string numbers = VerbRun.RecordNumbers(HeadVerb.Verb, Fixtures.Numbered, flags);

        Assert.AreEqual(expected, numbers);
    }
}

using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class CatVerbTests
{
    [TestMethod]
    public void Parse_NoFlags_PassesRecordsThrough()
    {
        string output = VerbRun.Output(CatVerb.Verb, Fixtures.Abixy);

        Assert.AreEqual(Fixtures.Abixy, output);
    }

    [TestMethod]
    public void Parse_DashN_PrependsCounterNamedN()
    {
        string output = VerbRun.Output(CatVerb.Verb, Fixtures.Mixed, "-n");

        Assert.AreEqual(Fixtures.Lines("n=1,a=1,b=2,c=3", "n=2,b=5,d=6", "n=3,abc=7,Abd=8,c=9"), output);
    }

    [TestMethod]
    public void Parse_NamedCounterGrouped_CountsPerGroup()
    {
        string output = VerbRun.Output(CatVerb.Verb, Fixtures.Abixy, "-N", "idx", "-g", "a");

        Assert.AreEqual(
            Fixtures.Lines(
                "idx=1,a=pan,b=pan,i=1,x=0.3467901443380824,y=0.7268028627434533",
                "idx=1,a=eks,b=pan,i=2,x=0.7586799647899636,y=0.5221511083334797",
                "idx=1,a=wye,b=wye,i=3,x=0.20460330576630303,y=0.33831852551664776",
                "idx=2,a=eks,b=wye,i=4,x=0.38139939387114097,y=0.13418874328430463",
                "idx=2,a=wye,b=pan,i=5,x=0.5732889198020006,y=0.8636244699032729"),
            output);
    }

    [TestMethod]
    public void Parse_GroupedRecordLackingGroupField_CountsUngrouped()
    {
        string output = VerbRun.Output(CatVerb.Verb, Fixtures.Mixed, "-n", "-g", "a");

        Assert.AreEqual(Fixtures.Lines("n=1,a=1,b=2,c=3", "n=1,b=5,d=6", "n=2,abc=7,Abd=8,c=9"), output);
    }

    [TestMethod]
    public void Parse_StartAndStep_LeaveOtherCountersEmpty()
    {
        string output = VerbRun.Output(CatVerb.Verb, Fixtures.Mixed + Fixtures.Mixed, "--start", "2", "--step", "2");

        Assert.AreEqual(
            Fixtures.Lines("n=,a=1,b=2,c=3", "n=2,b=5,d=6", "n=,abc=7,Abd=8,c=9", "n=4,a=1,b=2,c=3", "n=,b=5,d=6", "n=6,abc=7,Abd=8,c=9"),
            output);
    }

    [TestMethod]
    public void Parse_NamedCounterWithStart_NumbersFromStart()
    {
        string output = VerbRun.Output(CatVerb.Verb, Fixtures.Mixed, "-N", "k", "--start", "3");

        Assert.AreEqual(Fixtures.Lines("k=,a=1,b=2,c=3", "k=,b=5,d=6", "k=3,abc=7,Abd=8,c=9"), output);
    }

    [TestMethod]
    public void Parse_FileNameAndNumberWithCounter_PrependsFileNumberFirst()
    {
        string output = VerbRun.Output(CatVerb.Verb, "a=1\n", "-n", "--filename", "--filenum");

        Assert.AreEqual("filenum=1,filename=in,n=1,a=1\n", output);
    }

    [TestMethod]
    public void Parse_GroupWithoutCounter_PassesRecordsThrough()
    {
        string output = VerbRun.Output(CatVerb.Verb, Fixtures.Mixed, "-g", "a");

        Assert.AreEqual(Fixtures.Mixed, output);
    }

    [TestMethod]
    public void Parse_FileNameOverExistingField_ReplacesItInPlace()
    {
        string output = VerbRun.Output(CatVerb.Verb, "a=1,filename=x\n", "--filename");

        Assert.AreEqual("a=1,filename=in\n", output);
    }

    [TestMethod]
    public void Parse_StopsAtFirstNonFlag_EndsBeforeFileName()
    {
        VerbParse parse = CatVerb.Parse(["cat", "-n", "file", "-n"], 0);

        Assert.AreEqual(2, parse.End);
    }

    [TestMethod]
    public void Parse_DoubleDash_EndsBeforeIt()
    {
        VerbParse parse = CatVerb.Parse(["cat", "--", "-n"], 0);

        Assert.AreEqual(1, parse.End);
    }

    [TestMethod]
    [DataRow(new[] { "-q" }, "mlr cat: option \"-q\" not recognized\n")]
    [DataRow(new[] { "-N" }, "mlr cat: option \"-N\" missing argument(s)\n")]
    [DataRow(new[] { "--start", "x" }, "mlr cat: --start requires a positive integer, got \"x\"\n")]
    [DataRow(new[] { "--start", "0" }, "mlr cat: --start requires a positive integer, got \"0\"\n")]
    [DataRow(new[] { "--step", "-1" }, "mlr cat: --step requires a positive integer, got \"-1\"\n")]
    [DataRow(new[] { "--start", "a\"b\\c" }, "mlr cat: --start requires a positive integer, got \"a\\\"b\\\\c\"\n")]
    [DataRow(new[] { "--step", "\t\u0001é" }, "mlr cat: --step requires a positive integer, got \"\\t\\x01é\"\n")]
    public void Parse_BadFlag_GivesMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(CatVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
        Assert.AreEqual(1, parse.ExitCode);
    }

    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public void Parse_Help_AsksForHelp(string flag)
    {
        VerbParse parse = CatVerb.Parse(["cat", flag], 0);

        Assert.AreEqual(VerbParseOutcome.HelpRequested, parse.Outcome);
        Assert.AreEqual(0, parse.ExitCode);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.Cat, CatVerb.Usage);
    }
}

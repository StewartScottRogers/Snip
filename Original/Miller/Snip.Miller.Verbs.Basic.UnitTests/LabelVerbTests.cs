namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class LabelVerbTests
{
    [TestMethod]
    public void Parse_TwoNames_RenamesFirstTwoFields()
    {
        string output = VerbRun.Output(LabelVerb.Verb, Fixtures.Mixed, "x,y");

        Assert.AreEqual("x=1,y=2,c=3\nx=5,y=6\nx=7,y=8,c=9\n", output);
    }

    [TestMethod]
    public void Parse_MoreNamesThanFields_RenamesEveryField()
    {
        string output = VerbRun.Output(LabelVerb.Verb, Fixtures.Abixy, "d,x,f,g,h,i,j");

        Assert.AreEqual(
            Fixtures.Lines(
                "d=pan,x=pan,f=1,g=0.3467901443380824,h=0.7268028627434533",
                "d=eks,x=pan,f=2,g=0.7586799647899636,h=0.5221511083334797",
                "d=wye,x=wye,f=3,g=0.20460330576630303,h=0.33831852551664776",
                "d=eks,x=wye,f=4,g=0.38139939387114097,h=0.13418874328430463",
                "d=wye,x=pan,f=5,g=0.5732889198020006,h=0.8636244699032729"),
            output);
    }

    [TestMethod]
    public void Parse_NameOfLaterField_DropsThatField()
    {
        string output = VerbRun.Output(LabelVerb.Verb, Fixtures.AbixyLines(1), "i,x");

        Assert.AreEqual("i=pan,x=pan,y=0.7268028627434533\n", output);
    }

    [TestMethod]
    [DataRow("", "a=1,b=2,c=3\n")]
    [DataRow("a,", "a=1,=2,c=3\n")]
    public void Parse_EmptyNames_FollowMillersSplit(string names, string expected)
    {
        string output = VerbRun.Output(LabelVerb.Verb, "a=1,b=2,c=3\n", names);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow(new string[0], "mlr label: field names required\n")]
    [DataRow(new[] { "-q", "x" }, "mlr label: option \"-q\" not recognized\n")]
    [DataRow(new[] { "a,a" }, "mlr label: labels must be unique; got duplicate \"a\"\n")]
    [DataRow(new[] { "a,b,b,a" }, "mlr label: labels must be unique; got duplicate \"b\"\n")]
    public void Parse_BadArguments_GiveMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(LabelVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
    }

    [TestMethod]
    public void Parse_NamesBeforeFile_EndsAfterNames()
    {
        VerbParse parse = LabelVerb.Parse(["label", "a,b", "file"], 0);

        Assert.AreEqual(2, parse.End);
    }

    [TestMethod]
    public void Parse_Help_AsksForHelp()
    {
        VerbParse parse = LabelVerb.Parse(["label", "-h"], 0);

        Assert.AreEqual(VerbParseOutcome.HelpRequested, parse.Outcome);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.Label, LabelVerb.Usage);
    }
}

namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class CutVerbTests
{
    [TestMethod]
    [DataRow(new[] { "-f", "y,a" }, "a=1\n\n\n")]
    [DataRow(new[] { "-o", "-f", "c,a" }, "c=3,a=1\n\nc=9\n")]
    [DataRow(new[] { "-x", "-f", "a,c" }, "b=2\nb=5,d=6\nabc=7,Abd=8\n")]
    [DataRow(new[] { "--complement", "-f", "b" }, "a=1,c=3\nd=6\nabc=7,Abd=8,c=9\n")]
    [DataRow(new[] { "-r", "-f", "^a" }, "a=1\n\nabc=7\n")]
    [DataRow(new[] { "-r", "-o", "-f", "c,^a" }, "c=3,a=1\n\nabc=7,c=9\n")]
    [DataRow(new[] { "-r", "-x", "-f", "\"A\"i" }, "b=2,c=3\nb=5,d=6\nc=9\n")]
    [DataRow(new[] { "-r", "-f", "\"^A\"" }, "\n\nAbd=8\n")]
    [DataRow(new[] { "-f", "" }, "\n\n\n")]
    public void Parse_Flags_GiveMillersRecords(string[] flags, string expected)
    {
        string output = VerbRun.Output(CutVerb.Verb, Fixtures.Mixed, flags);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Parse_FieldsInInputOrder_KeepsRecordOrder()
    {
        string output = VerbRun.Output(CutVerb.Verb, Fixtures.Abixy, "-f", "y,a");

        Assert.AreEqual(
            Fixtures.Lines("a=pan,y=0.7268028627434533", "a=eks,y=0.5221511083334797", "a=wye,y=0.33831852551664776", "a=eks,y=0.13418874328430463", "a=wye,y=0.8636244699032729"),
            output);
    }

    [TestMethod]
    [DataRow(new string[0], "mlr cut: -f field names required\n")]
    [DataRow(new[] { "-q" }, "mlr cut: option \"-q\" not recognized\n")]
    [DataRow(new[] { "-f" }, "mlr cut: option \"-f\" missing argument(s)\n")]
    [DataRow(new[] { "-r", "-f", "(" }, "mlr cut: cannot compile regex [(]\n")]
    public void Parse_BadFlag_GivesMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(CutVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.Cut, CutVerb.Usage);
    }
}

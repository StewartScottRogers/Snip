namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class ReorderVerbTests
{
    [TestMethod]
    [DataRow(new[] { "-f", "a,b" }, "a=1,b=2,d=4,c=3\na=6,x=1,c=5\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-e", "-f", "a,b" }, "d=4,c=3,a=1,b=2\nx=1,c=5,a=6\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-r", "^YYY,^XXX" }, "d=4,b=2,a=1,c=3\nx=1,c=5,a=6\nYYY1=3,YYY2=5,XXX1=1,XXX2=4,y=2\n")]
    [DataRow(new[] { "-e", "-r", "^YYY,^XXX" }, "d=4,b=2,a=1,c=3\nx=1,c=5,a=6\ny=2,YYY1=3,YYY2=5,XXX1=1,XXX2=4\n")]
    [DataRow(new[] { "-f", "a,b", "-b", "c" }, "d=4,a=1,b=2,c=3\nx=1,a=6,c=5\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-f", "a,b", "-a", "c" }, "d=4,c=3,a=1,b=2\nx=1,c=5,a=6\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-f", "a,d", "-a", "c" }, "b=2,c=3,a=1,d=4\nx=1,c=5,a=6\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-r", "^[ab]$", "-b", "c" }, "d=4,b=2,a=1,c=3\nx=1,a=6,c=5\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-r", "^[ab]$,c", "-a", "c" }, "d=4,c=3,b=2,a=1\nx=1,c=5,a=6\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-r", "^Y", "-a", "XXX2" }, "d=4,b=2,a=1,c=3\nx=1,c=5,a=6\nXXX1=1,y=2,XXX2=4,YYY1=3,YYY2=5\n")]
    [DataRow(new[] { "-f", "c,c" }, "c=3,d=4,b=2,a=1\nc=5,x=1,a=6\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-a", "c", "-e", "-f", "a" }, "d=4,b=2,c=3,a=1\nx=1,c=5,a=6\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-f", "q" }, "d=4,b=2,a=1,c=3\nx=1,c=5,a=6\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    [DataRow(new[] { "-f", "c", "-b", "c" }, "d=4,b=2,a=1,c=3\nx=1,c=5,a=6\nXXX1=1,y=2,YYY1=3,XXX2=4,YYY2=5\n")]
    public void Parse_Flags_GiveMillersRecords(string[] flags, string expected)
    {
        string output = VerbRun.Output(ReorderVerb.Verb, Fixtures.Reorder, flags);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow(new string[0], "mlr reorder: -f field names required\n")]
    [DataRow(new[] { "-q" }, "mlr reorder: option \"-q\" not recognized\n")]
    [DataRow(new[] { "-f" }, "mlr reorder: option \"-f\" missing argument(s)\n")]
    [DataRow(new[] { "-r", "(" }, "mlr reorder: cannot compile regex [(]\n")]
    public void Parse_BadFlag_GivesMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(ReorderVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.Reorder, ReorderVerb.Usage);
    }
}

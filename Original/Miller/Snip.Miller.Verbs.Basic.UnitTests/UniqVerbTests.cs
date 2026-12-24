namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class UniqVerbTests
{
    [TestMethod]
    [DataRow(new[] { "-g", "a" }, "a=1\na=0x1\n")]
    [DataRow(new[] { "-g", "a,b", "-c" }, "a=1,b=2,count=3\na=1,b=3,count=1\na=0x1,b=2,count=1\n")]
    [DataRow(new[] { "-f", "b", "-c", "-o", "N" }, "b=2,N=5\nb=3,N=1\n")]
    [DataRow(new[] { "-g", "a", "-n" }, "count=2\n")]
    [DataRow(new[] { "-g", "a", "-n", "-o", "N" }, "count=2\n")]
    [DataRow(new[] { "-x", "a" }, "b=2\nb=3\n")]
    [DataRow(new[] { "-x", "a", "-c" }, "b=2,count=5\nb=3,count=1\n")]
    [DataRow(new[] { "-x", "b", "-n" }, "count=3\n")]
    [DataRow(new[] { "-a" }, "a=1,b=2\na=1,b=3\nb=2\nb=2,a=1\n")]
    [DataRow(new[] { "-a", "-c" }, "count=3,a=1,b=2\ncount=1,a=1,b=3\ncount=1,b=2\ncount=1,b=2,a=1\n")]
    [DataRow(new[] { "-a", "-c", "-o", "N" }, "N=3,a=1,b=2\nN=1,a=1,b=3\nN=1,b=2\nN=1,b=2,a=1\n")]
    [DataRow(new[] { "-a", "-n" }, "count=4\n")]
    [DataRow(new[] { "-a", "-n", "-o", "N" }, "N=4\n")]
    public void Parse_Flags_GiveMillersRecords(string[] flags, string expected)
    {
        string output = VerbRun.Output(UniqVerb.Verb, Fixtures.Uniq, flags);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Parse_WholeRecordsWithCounts_TellsRecordsApartByTheirJson()
    {
        string input = "a=0x1\na=1.50\na=1.5\na=abc\na=\na=true\na=\"x\"\na=-0x1\na=1e3\na=1000\na=0b11\na=3\na=1_000\na=007\na=7\n" +
            "a=+1\na=1\na=-0\na=0\na=0o17\na=15\na=0xF\na=+0x1\na=1.\na=.5\na=+.5\na=0x7fffffffffffffff\na=0xffffffffffffffff\na=-1\n";

        string output = VerbRun.Output(UniqVerb.Verb, input, "-a", "-c");

        Assert.AreEqual(
            Fixtures.Lines(
                "count=5,a=0x1", "count=1,a=1.50", "count=1,a=1.5", "count=1,a=abc", "count=1,a=", "count=1,a=true", "count=1,a=\"x\"",
                "count=3,a=-0x1", "count=1,a=1e3", "count=1,a=1000", "count=2,a=0b11", "count=1,a=1_000", "count=1,a=007", "count=1,a=7",
                "count=2,a=-0", "count=3,a=0o17", "count=2,a=.5", "count=1,a=0x7fffffffffffffff"),
            output);
    }

    [TestMethod]
    [DataRow(new string[0], "mlr uniq: -g or -x field names required\n")]
    [DataRow(new[] { "-q" }, "mlr uniq: option \"-q\" not recognized\n")]
    [DataRow(new[] { "-a", "-g", "a" }, "mlr uniq: -a (uniqify entire records) is incompatible with -g/-x\n")]
    [DataRow(new[] { "-a", "-c", "-n" }, "mlr uniq: -c and -n are mutually exclusive with -a\n")]
    [DataRow(new[] { "-g" }, "mlr uniq: option \"-g\" missing argument(s)\n")]
    [DataRow(new[] { "-o" }, "mlr uniq: option \"-o\" missing argument(s)\n")]
    public void Parse_BadFlag_GivesMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(UniqVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.Uniq, UniqVerb.Usage);
    }

    // Measured: mlr 6.24.0 with then put -q 'print NR'.
    [TestMethod]
    [DataRow(new[] { "-a", "-c" }, "1,2,3,4,5")]
    [DataRow(new[] { "-a" }, "1,2,3,4,5")]
    [DataRow(new[] { "-a", "-n" }, "5")]
    public void Parse_GivesTheNextVerbEachRecordsOwnContext(string[] flags, string expected)
    {
        string numbers = VerbRun.RecordNumbers(UniqVerb.Verb, Fixtures.Numbered, flags);

        Assert.AreEqual(expected, numbers);
    }
}

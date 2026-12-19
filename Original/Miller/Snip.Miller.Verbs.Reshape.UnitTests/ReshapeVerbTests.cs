namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class ReshapeVerbTests
{
    // Each row measured on mlr 6.24.0: mlr -n {command line}, its exit code, stdout and stderr.
    [TestMethod]
    [DataRow("reshape", 1, "", "mlr reshape: -i or -r is required for wide-to-long\n")]
    [DataRow("reshape -i x", 1, "", "mlr reshape: -o is required for wide-to-long\n")]
    [DataRow("reshape -i x -o a", 1, "", "mlr reshape: -o must have exactly 2 field names for wide-to-long\n")]
    [DataRow("reshape -i x -o a,b -S", 1, "", "mlr reshape: -S is only for long-to-wide reshape (-s)\n")]
    [DataRow("reshape -n -s a,b", 1, "", "mlr reshape: -n requires -S\n")]
    [DataRow("reshape -s a", 1, "", "mlr reshape: -s must have exactly 2 field names for long-to-wide\n")]
    [DataRow("reshape -q", 1, "", "mlr reshape: option \"-q\" not recognized\n")]
    [DataRow("reshape -i", 1, "", "mlr reshape: option \"-i\" missing argument(s)\n")]
    [DataRow("reshape -r", 1, "", "mlr reshape: option \"-r\" missing argument(s)\n")]
    [DataRow("reshape -o", 1, "", "mlr reshape: option \"-o\" missing argument(s)\n")]
    [DataRow("reshape -s", 1, "", "mlr reshape: option \"-s\" missing argument(s)\n")]
    [DataRow("reshape -s a,b,c", 1, "", "mlr reshape: -s must have exactly 2 field names for long-to-wide\n")]
    [DataRow("reshape -r x -o a,b,c", 1, "", "mlr reshape: -o must have exactly 2 field names for wide-to-long\n")]
    [DataRow("reshape -o a,b", 1, "", "mlr reshape: -i or -r is required for wide-to-long\n")]
    [DataRow("reshape -r ( -o a,b", 1, "", "mlr reshape: cannot compile regex [(]\n")]
    public void Parse_BadFlags_GivesMlrsStderrAndExitOne(string commandLine, int exitCode, string expectedStdout, string expectedStderr)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(expectedStdout, result.StandardOutput);
        Assert.AreEqual(expectedStderr, VerbHarness.StandardError(result));
    }

    [TestMethod]
    [DataRow("reshape -h")]
    [DataRow("reshape --help")]
    public void Parse_Help_GivesUsageOnStdout(string commandLine)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(VerbParseOutcome.HelpRequested, result.Outcome);
        Assert.AreEqual(ReshapeVerb.Usage, result.StandardOutput);
        Assert.AreEqual(string.Empty, result.StandardError);
    }

    [TestMethod]
    public void Parse_GoodFlags_GoesOnAfterThem()
    {
        VerbParseResult result = VerbHarness.Parse("reshape -S -n -s k,v in.dkvp");

        Assert.AreEqual(VerbParseOutcome.Parsed, result.Outcome);
        Assert.AreEqual(5, result.NextArgumentIndex);
    }

    [TestMethod]
    public void Entry_Catalogue_FindsTheVerb()
    {
        ReshapeVerbEntry? entry = ReshapeVerbCatalogue.Find("reshape");

        Assert.AreSame(ReshapeVerb.Entry, entry);
        Assert.AreEqual(ReshapeVerb.Usage, entry!.Usage);
    }
}

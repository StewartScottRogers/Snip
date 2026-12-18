namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class Sec2GmtVerbTests
{
    // Each row measured on mlr 6.24.0: mlr -n {command line}, its exit code, stdout and stderr.
    [TestMethod]
    [DataRow("sec2gmt", 1, "", "mlr sec2gmt: field names required\n")]
    [DataRow("sec2gmt -x", 1, "", "mlr sec2gmt: option \"-x\" not recognized\n")]
    [DataRow("sec2gmt -1", 1, "", "mlr sec2gmt: field names required\n")]
    [DataRow("sec2gmt -0", 1, "", "mlr sec2gmt: option \"-0\" not recognized\n")]
    [DataRow("sec2gmt -10", 1, "", "mlr sec2gmt: option \"-10\" not recognized\n")]
    public void Parse_BadFlags_GivesMlrsStderrAndExitOne(string commandLine, int exitCode, string expectedStdout, string expectedStderr)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(expectedStdout, result.StandardOutput);
        Assert.AreEqual(expectedStderr, VerbHarness.StandardError(result));
    }

    [TestMethod]
    [DataRow("sec2gmt -h")]
    [DataRow("sec2gmt --help")]
    public void Parse_Help_GivesUsageOnStdout(string commandLine)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(VerbParseOutcome.HelpRequested, result.Outcome);
        Assert.AreEqual(Sec2GmtVerb.Usage, result.StandardOutput);
        Assert.AreEqual(string.Empty, result.StandardError);
    }

    [TestMethod]
    public void Parse_GoodFlags_GoesOnAfterThem()
    {
        VerbParseResult result = VerbHarness.Parse("sec2gmt -3 --millis t,u then");

        Assert.AreEqual(VerbParseOutcome.Parsed, result.Outcome);
        Assert.AreEqual(4, result.NextArgumentIndex);
    }

    [TestMethod]
    public void Entry_Catalogue_FindsTheVerb()
    {
        ReshapeVerbEntry? entry = ReshapeVerbCatalogue.Find("sec2gmt");

        Assert.AreSame(Sec2GmtVerb.Entry, entry);
        Assert.AreEqual(Sec2GmtVerb.Usage, entry!.Usage);
    }
}

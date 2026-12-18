namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class FillDownVerbTests
{
    // Each row measured on mlr 6.24.0: mlr -n {command line}, its exit code, stdout and stderr.
    [TestMethod]
    [DataRow("fill-down", 1, "", "mlr fill-down: -f field names or --all required\n")]
    [DataRow("fill-down -f", 1, "", "mlr fill-down: option \"-f\" missing argument(s)\n")]
    [DataRow("fill-down -x", 1, "", "mlr fill-down: option \"-x\" not recognized\n")]
    [DataRow("fill-down -- -f", 1, "", "mlr fill-down: -f field names or --all required\n")]
    public void Parse_BadFlags_GivesMlrsStderrAndExitOne(string commandLine, int exitCode, string expectedStdout, string expectedStderr)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(expectedStdout, result.StandardOutput);
        Assert.AreEqual(expectedStderr, VerbHarness.StandardError(result));
    }

    [TestMethod]
    [DataRow("fill-down -h")]
    [DataRow("fill-down --help")]
    public void Parse_Help_GivesUsageOnStdout(string commandLine)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(VerbParseOutcome.HelpRequested, result.Outcome);
        Assert.AreEqual(FillDownVerb.Usage, result.StandardOutput);
        Assert.AreEqual(string.Empty, result.StandardError);
    }

    [TestMethod]
    public void Parse_GoodFlags_GoesOnAfterThem()
    {
        VerbParseResult result = VerbHarness.Parse("fill-down -f a then cat");

        Assert.AreEqual(VerbParseOutcome.Parsed, result.Outcome);
        Assert.AreEqual(3, result.NextArgumentIndex);
    }

    [TestMethod]
    public void Entry_Catalogue_FindsTheVerb()
    {
        ReshapeVerbEntry? entry = ReshapeVerbCatalogue.Find("fill-down");

        Assert.AreSame(FillDownVerb.Entry, entry);
        Assert.AreEqual(FillDownVerb.Usage, entry!.Usage);
    }
}

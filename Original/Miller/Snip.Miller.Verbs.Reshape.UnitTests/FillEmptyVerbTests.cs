namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class FillEmptyVerbTests
{
    // Each row measured on mlr 6.24.0: mlr -n {command line}, its exit code, stdout and stderr.
    [TestMethod]
    [DataRow("fill-empty -v", 1, "", "mlr fill-empty: option \"-v\" missing argument(s)\n")]
    [DataRow("fill-empty -x", 1, "", "mlr fill-empty: option \"-x\" not recognized\n")]
    [DataRow("fill-empty -", 1, "", "mlr fill-empty: option \"-\" not recognized\n")]
    public void Parse_BadFlags_GivesMlrsStderrAndExitOne(string commandLine, int exitCode, string expectedStdout, string expectedStderr)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(expectedStdout, result.StandardOutput);
        Assert.AreEqual(expectedStderr, VerbHarness.StandardError(result));
    }

    [TestMethod]
    [DataRow("fill-empty -h")]
    [DataRow("fill-empty --help")]
    public void Parse_Help_GivesUsageOnStdout(string commandLine)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(VerbParseOutcome.HelpRequested, result.Outcome);
        Assert.AreEqual(FillEmptyVerb.Usage, result.StandardOutput);
        Assert.AreEqual(string.Empty, result.StandardError);
    }

    [TestMethod]
    public void Parse_GoodFlags_GoesOnAfterThem()
    {
        VerbParseResult result = VerbHarness.Parse("fill-empty -v X -S -- in.dkvp");

        Assert.AreEqual(VerbParseOutcome.Parsed, result.Outcome);
        Assert.AreEqual(4, result.NextArgumentIndex);
    }

    [TestMethod]
    public void Entry_Catalogue_FindsTheVerb()
    {
        ReshapeVerbEntry? entry = ReshapeVerbCatalogue.Find("fill-empty");

        Assert.AreSame(FillEmptyVerb.Entry, entry);
        Assert.AreEqual(FillEmptyVerb.Usage, entry!.Usage);
    }
}

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class UnsparsifyVerbTests
{
    // Each row measured on mlr 6.24.0: mlr -n {command line}, its exit code, stdout and stderr.
    [TestMethod]
    [DataRow("unsparsify -x", 1, "", "mlr unsparsify: option \"-x\" not recognized\n")]
    [DataRow("unsparsify --only-header -f a", 1, "", "mlr unsparsify: --only-header and -f cannot be used together\n")]
    [DataRow("unsparsify -f a --only-header", 1, "", "mlr unsparsify: --only-header and -f cannot be used together\n")]
    [DataRow("unsparsify --fill-with", 1, "", "mlr unsparsify: option \"--fill-with\" missing argument(s)\n")]
    public void Parse_BadFlags_GivesMlrsStderrAndExitOne(string commandLine, int exitCode, string expectedStdout, string expectedStderr)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(expectedStdout, result.StandardOutput);
        Assert.AreEqual(expectedStderr, VerbHarness.StandardError(result));
    }

    [TestMethod]
    [DataRow("unsparsify -h")]
    [DataRow("unsparsify --help")]
    public void Parse_Help_GivesUsageOnStdout(string commandLine)
    {
        VerbParseResult result = VerbHarness.Parse(commandLine);

        Assert.AreEqual(VerbParseOutcome.HelpRequested, result.Outcome);
        Assert.AreEqual(UnsparsifyVerb.Usage, result.StandardOutput);
        Assert.AreEqual(string.Empty, result.StandardError);
    }

    [TestMethod]
    public void Parse_GoodFlags_GoesOnAfterThem()
    {
        VerbParseResult result = VerbHarness.Parse("unsparsify --fill-with X --from-header in.dkvp");

        Assert.AreEqual(VerbParseOutcome.Parsed, result.Outcome);
        Assert.AreEqual(4, result.NextArgumentIndex);
    }

    [TestMethod]
    public void Entry_Catalogue_FindsTheVerb()
    {
        ReshapeVerbEntry? entry = ReshapeVerbCatalogue.Find("unsparsify");

        Assert.AreSame(UnsparsifyVerb.Entry, entry);
        Assert.AreEqual(UnsparsifyVerb.Usage, entry!.Usage);
    }
}

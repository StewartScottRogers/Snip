namespace Snip.Fd.Options;

/// <summary><c>-h</c>, <c>--help</c>, <c>-V</c> and <c>--version</c> among other arguments, each case measured on fd 10.5.2.</summary>
[TestClass]
public sealed class InformationOptionParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    [TestMethod]
    [DataRow(FdInformation.LongHelp, "--help")]
    [DataRow(FdInformation.ShortHelp, "-h")]
    [DataRow(FdInformation.Version, "--version")]
    [DataRow(FdInformation.Version, "-V")]
    [DataRow(FdInformation.ShortHelp, "-H", "x", "somewhere", "-h")]
    [DataRow(FdInformation.LongHelp, "", "--help")]
    [DataRow(FdInformation.LongHelp, "-c", "always", "--help")]
    [DataRow(FdInformation.ShortHelp, "-Hh")]
    [DataRow(FdInformation.ShortHelp, "--changed-within", "nonsense", "-h")]
    public void Parse_InformationOptionAfterValidArguments_AsksForThatText(FdInformation expected, params string[] arguments) =>
        AssertInformation(expected, arguments);

    [TestMethod]
    [DataRow(FdInformation.ShortHelp, "-hV")]
    [DataRow(FdInformation.Version, "-Vh")]
    [DataRow(FdInformation.ShortHelp, "-h", "--help")]
    [DataRow(FdInformation.LongHelp, "--help", "-h")]
    [DataRow(FdInformation.LongHelp, "--help", "--version")]
    [DataRow(FdInformation.Version, "--version", "--help")]
    public void Parse_SeveralInformationOptions_TakesTheFirst(FdInformation expected, params string[] arguments) =>
        AssertInformation(expected, arguments);

    [TestMethod]
    [DataRow(FdInformation.LongHelp, "--help", "--nope")]
    [DataRow(FdInformation.Version, "-V", "--nope")]
    [DataRow(FdInformation.LongHelp, "--help", "-e")]
    [DataRow(FdInformation.LongHelp, "--help", "-d", "x")]
    [DataRow(FdInformation.LongHelp, "--help", "--", "x", "")]
    [DataRow(FdInformation.LongHelp, "--help", "--batch-size", "2", "-x")]
    [DataRow(FdInformation.ShortHelp, "-hz")]
    [DataRow(FdInformation.ShortHelp, "-hd")]
    [DataRow(FdInformation.ShortHelp, "-h=x")]
    public void Parse_InvalidArgumentAfterAnInformationOption_IsNotLookedAt(FdInformation expected, params string[] arguments) =>
        AssertInformation(expected, arguments);

    [TestMethod]
    [DataRow("error: unexpected argument '--nope' found\n\n  tip: a similar argument exists: '--ignore'\n\nUsage: fd [OPTIONS] [pattern] [path]...", "--nope", "--help")]
    [DataRow("error: unexpected argument '-z' found\n\n  tip: to pass '-z' as a value, use '-- -z'\n\nUsage: fd [OPTIONS] [pattern] [path]...", "-zh")]
    [DataRow("error: invalid value 'x' for '--max-depth <depth>': invalid digit found in string", "-d", "x", "--help")]
    [DataRow("error: invalid value 'h' for '--max-depth <depth>': invalid digit found in string", "-dh")]
    [DataRow("error: a value is required for '--extension <ext>' but none was supplied", "-e", "--help")]
    [DataRow("error: a value is required for '--extension <ext>' but none was supplied", "-e", "-h")]
    [DataRow("error: a value is required for '--exec <cmd>...' but none was supplied", "-x", ";", "--help")]
    [DataRow("error: a value is required for '[path]...' but none was supplied", "x", "", "--help")]
    [DataRow("error: unexpected value 'x' for '--help' found; no more were expected\n\nUsage: fd --help [pattern] [path]...", "--help=x")]
    [DataRow("error: unexpected value '' for '--version' found; no more were expected\n\nUsage: fd --version [pattern] [path]...", "--version=")]
    [DataRow("error: unexpected argument '--hel' found\n\n  tip: a similar argument exists: '--help'\n\nUsage: fd --help [pattern] [path]...", "--hel")]
    public void Parse_InvalidArgumentBeforeOrInAnInformationOption_IsReported(string expected, params string[] arguments)
    {
        FdParseResult result = Parse(arguments);

        Assert.AreEqual(expected + Footer, result.ErrorText);
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    public void Parse_InformationOptionAfterDoubleDash_IsAPositional()
    {
        FdParseResult result = Parse(["--", "--help", "-h", "-V"]);

        Assert.IsNull(result.Options!.Information);
        Assert.AreEqual("--help", result.Options.Pattern);
        CollectionAssert.AreEqual(new[] { "-h", "-V" }, result.Options.SearchPaths.ToArray());
    }

    [TestMethod]
    public void Parse_InformationOptionInAnExecCommand_BelongsToTheCommand()
    {
        FdParseResult result = Parse(["-x", "echo", "--help"]);

        Assert.IsNull(result.Options!.Information);
        CollectionAssert.AreEqual(new[] { "echo", "--help" }, result.Options.ExecCommands.Single().ToArray());
    }

    [TestMethod]
    [DataRow("-x", "echo", ";", "-X", "echo", ";", "--help")]
    [DataRow("--batch-size", "2", "--help")]
    public void Parse_OptionsFdRefusesTogetherBeforeHelp_AsksForHelp(params string[] arguments) =>
        AssertInformation(FdInformation.LongHelp, arguments);

    private static void AssertInformation(FdInformation expected, string[] arguments)
    {
        FdParseResult result = Parse(arguments);

        Assert.AreEqual(string.Empty, result.ErrorText);
        Assert.AreEqual(expected, result.Options!.Information);
    }

    private static FdParseResult Parse(string[] arguments) => FdCommandLineParser.Parse(arguments, "fd", unix: true);
}

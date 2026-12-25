namespace Snip.Fd.Options;

/// <summary>
/// fd's <c>--format</c>, <c>--path-separator</c> and <c>--strip-cwd-prefix</c>, with the error texts measured from the pinned
/// fd 10.5.2 binary.
/// </summary>
[TestClass]
public sealed class PrintingOptionParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";
    private const string PossibleValues = "\n  [possible values: auto, always, never]";
    private const string Strip = "--strip-cwd-prefix[=<when>]";

    [TestMethod]
    public void Parse_NoPrintingOption_GivesFdsDefaults()
    {
        FdOptions options = ParseOk("x");

        Assert.IsNull(options.Format);
        Assert.IsNull(options.PathSeparator);
        Assert.AreEqual(FdWhen.Auto, options.StripCwdPrefix);
    }

    [TestMethod]
    [DataRow("{}", new[] { "--format", "{}" })]
    [DataRow("", new[] { "--format=" })]
    [DataRow("a=b", new[] { "--format=a=b" })]
    [DataRow("-x", new[] { "--format", "-x" })]
    [DataRow("--", new[] { "--format", "--" })]
    [DataRow("b", new[] { "--format", "a", "--format", "b" })]
    public void Parse_Format_TakesTheNextArgumentWhateverItIsAndTheLastWins(string expected, string[] arguments)
    {
        FdOptions options = ParseOk(arguments);

        Assert.AreEqual(expected, options.Format);
        Assert.IsNull(options.Pattern);
    }

    [TestMethod]
    [DataRow("/", new[] { "--path-separator", "/" })]
    [DataRow("-", new[] { "--path-separator", "-" })]
    [DataRow("", new[] { "--path-separator", "" })]
    [DataRow("ab=", new[] { "--path-separator=ab=" })]
    [DataRow("+", new[] { "--path-separator", "/", "--path-separator", "+" })]
    public void Parse_PathSeparator_TakesAnyTextAndTheLastWins(string expected, string[] arguments) =>
        Assert.AreEqual(expected, ParseOk(arguments).PathSeparator);

    [TestMethod]
    [DataRow("--format <fmt>", new[] { "--format" })]
    [DataRow("--path-separator <separator>", new[] { "--path-separator" })]
    [DataRow("--path-separator <separator>", new[] { "--path-separator", "-x", "b" })]
    [DataRow("--path-separator <separator>", new[] { "--path-separator", "--", "b" })]
    public void Parse_WithoutItsValue_IsRefused(string usage, string[] arguments) =>
        AssertError($"error: a value is required for '{usage}' but none was supplied{Footer}", arguments);

    [TestMethod]
    [DataRow(FdWhen.Always, new[] { "--strip-cwd-prefix" })]
    [DataRow(FdWhen.Always, new[] { "--strip-cwd-prefix=always" })]
    [DataRow(FdWhen.Never, new[] { "--strip-cwd-prefix=never" })]
    [DataRow(FdWhen.Auto, new[] { "--strip-cwd-prefix=auto" })]
    [DataRow(FdWhen.Never, new[] { "--strip-cwd-prefix", "--strip-cwd-prefix=never" })]
    [DataRow(FdWhen.Always, new[] { "--strip-cwd-prefix=never", "--strip-cwd-prefix" })]
    public void Parse_StripCwdPrefix_TakesOnlyAnAttachedValueAndTheLastWins(FdWhen expected, string[] arguments)
    {
        FdOptions options = ParseOk([.. arguments, "never"]);

        Assert.AreEqual(expected, options.StripCwdPrefix);
        Assert.AreEqual("never", options.Pattern);
    }

    [TestMethod]
    [DataRow("zz", "")]
    [DataRow("alway", "always")]
    [DataRow("nev", "never")]
    [DataRow("Always", "always")]
    [DataRow("always=x", "always")]
    public void Parse_StripCwdPrefixWithAnotherValue_IsRefusedWithTheMostSimilarOne(string value, string similar)
    {
        string tip = similar.Length == 0 ? string.Empty : $"\n\n  tip: a similar value exists: '{similar}'";

        AssertError($"error: invalid value '{value}' for '{Strip}'{PossibleValues}{tip}{Footer}", "--strip-cwd-prefix=" + value, "--nope");
    }

    [TestMethod]
    public void Parse_StripCwdPrefixWithAnEmptyValue_IsRefused() =>
        AssertError($"error: a value is required for '{Strip}' but none was supplied{PossibleValues}{Footer}", "--strip-cwd-prefix=", "b");

    [TestMethod]
    [DataRow("--strip-cwd-prefix[=<when>] <pattern> [path]...", new[] { "--strip-cwd-prefix", "b", "sub" })]
    [DataRow("--strip-cwd-prefix[=<when>] <pattern> [path]...", new[] { "--strip-cwd-prefix=never", "--", "b", "sub" })]
    [DataRow("--strip-cwd-prefix[=<when>] --print0 --type <filetype> <pattern> [path]...", new[] { "--strip-cwd-prefix", "b", "-0", "sub", "-t", "f" })]
    [DataRow("--exec-batch <cmd>... --hidden --batch-size <size> --strip-cwd-prefix[=<when>] <pattern> [path]...", new[] { "-H", "--batch-size", "3", "--strip-cwd-prefix", "p", "q" })]
    [DataRow("--batch-size <size> --strip-cwd-prefix[=<when>] --exec-batch <cmd>... <pattern> [path]...", new[] { "--batch-size", "3", "--strip-cwd-prefix", "p", "q", "-X", "a" })]
    [DataRow("--strip-cwd-prefix[=<when>] --exec <cmd>... --exec-batch <cmd>... <pattern> [path]...", new[] { "--strip-cwd-prefix", "-x", "a", ";", "-X", "b", ";", "p", "q" })]
    public void Parse_StripCwdPrefixThenASearchPath_NamesTheOptionFirst(string usage, string[] arguments) =>
        AssertError($"error: the argument '{Strip}' cannot be used with '[path]...'\n\nUsage: fd {usage}{Footer}", arguments);

    [TestMethod]
    [DataRow("<pattern> <path>...", new[] { ".", "./", "--strip-cwd-prefix" })]
    [DataRow("<pattern> <path>...", new[] { "--strip-cwd-prefix", "p", "q", "--strip-cwd-prefix", "r" })]
    [DataRow("--exec-batch <cmd>... --batch-size <size> <pattern> <path>...", new[] { "p", "q", "--strip-cwd-prefix", "--batch-size", "3" })]
    [DataRow("--exec <cmd>... --exec-batch <cmd>... <pattern> <path>...", new[] { "p", "q", "-x", "a", ";", "--strip-cwd-prefix", "-X", "b" })]
    public void Parse_SearchPathThenStripCwdPrefix_NamesThePathFirst(string usage, string[] arguments) =>
        AssertError($"error: the argument '[path]...' cannot be used with '{Strip}'\n\nUsage: fd {usage}{Footer}", arguments);

    [TestMethod]
    [DataRow(new[] { "-x", "a", ";", "--strip-cwd-prefix", "-X", "b", ";", "p", "q" })]
    [DataRow(new[] { "-x", "a", ";", "p", "q", "--strip-cwd-prefix", "-X", "b" })]
    public void Parse_TwoConflicts_ReportsTheOneOfTheArgumentGivenFirst(string[] arguments) =>
        AssertError(
            $"error: the argument '--exec <cmd>...' cannot be used with '--exec-batch <cmd>...'\n\nUsage: fd --exec <cmd>... {Strip} <pattern> <path>...{Footer}",
            arguments);

    [TestMethod]
    [DataRow("--forma", "--format", "--format <fmt>", new[] { "--format", "{}", "--forma" })]
    [DataRow("--path-separato", "--path-separator", "--path-separator <separator>", new[] { "--path-separator", "/", "--path-separato" })]
    [DataRow("--strip-cwd-prefi", "--strip-cwd-prefix", Strip, new[] { "--strip-cwd-prefix", "--strip-cwd-prefi" })]
    public void Parse_AnOptionSpeltAlmostRight_NamesItInTheTip(string given, string similar, string usage, string[] arguments) =>
        AssertError($"error: unexpected argument '{given}' found\n\n  tip: a similar argument exists: '{similar}'\n\nUsage: fd {usage} [pattern] [path]...{Footer}", arguments);

    private static FdOptions ParseOk(params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.AreEqual(string.Empty, result.ErrorText);
        return result.Options!;
    }

    private static void AssertError(string expected, params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.AreEqual(expected, result.ErrorText);
        Assert.AreEqual(2, result.ExitCode);
        Assert.IsNull(result.Options);
    }
}

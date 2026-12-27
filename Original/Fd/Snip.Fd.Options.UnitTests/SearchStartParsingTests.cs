namespace Snip.Fd.Options;

/// <summary>Parsing of <c>-C</c>, <c>--search-path</c> and <c>--relative-path</c>. Each answer was measured on fd 10.5.2.</summary>
[TestClass]
public sealed class SearchStartParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    [TestMethod]
    [DataRow("-C dir")]
    [DataRow("-Cdir")]
    [DataRow("-C=dir")]
    [DataRow("--base-directory dir")]
    [DataRow("--base-directory=dir")]
    [DataRow("-C other --base-directory dir")]
    public void Parse_BaseDirectory_KeepsTheLastOne(string commandLine) => Assert.AreEqual("dir", ParseOk(commandLine.Split(' ')).BaseDirectory);

    [TestMethod]
    public void Parse_SearchPath_AddsEachOneAndNeedsNoPattern()
    {
        FdOptions options = ParseOk("--search-path", "a", "--search-path=b");

        Assert.IsNull(options.Pattern);
        CollectionAssert.AreEqual(new[] { "a", "b" }, options.SearchPaths.ToArray());
    }

    [TestMethod]
    [DataRow("-a --relative-path", false)]
    [DataRow("--relative-path -a", true)]
    [DataRow("-a --relative-path -a", true)]
    [DataRow("--relative-path", false)]
    public void Parse_RelativePathAndAbsolutePath_TheLastOneGivenWins(string commandLine, bool absolute) =>
        Assert.AreEqual(absolute, ParseOk(commandLine.Split(' ')).AbsolutePath);

    [TestMethod]
    [DataRow(new[] { "-C", "" }, "--base-directory <path>")]
    [DataRow(new[] { "--base-directory=" }, "--base-directory <path>")]
    [DataRow(new[] { "-C" }, "--base-directory <path>")]
    [DataRow(new[] { "-C", "--hidden" }, "--base-directory <path>")]
    [DataRow(new[] { "--search-path", "" }, "--search-path <search-path>")]
    [DataRow(new[] { "--search-path", "", "extra" }, "--search-path <search-path>")]
    [DataRow(new[] { "--search-path", "--hidden" }, "--search-path <search-path>")]
    public void Parse_PathOptionWithoutAPath_IsRefused(string[] arguments, string option) =>
        AssertError($"error: a value is required for '{option}' but none was supplied{Footer}", arguments);

    [TestMethod]
    [DataRow(". other --search-path dir", "'[path]...' cannot be used with '--search-path <search-path>'", "<pattern> <path>...")]
    [DataRow("--search-path dir . other", "'--search-path <search-path>' cannot be used with '[path]...'", "--search-path <search-path> <pattern> [path]...")]
    [DataRow("--search-path dir --strip-cwd-prefix", "'--search-path <search-path>' cannot be used with '--strip-cwd-prefix[=<when>]'", "--search-path <search-path> [pattern] [path]...")]
    [DataRow("--strip-cwd-prefix --search-path dir", "'--strip-cwd-prefix[=<when>]' cannot be used with '--search-path <search-path>'", "--strip-cwd-prefix[=<when>] [pattern] [path]...")]
    [DataRow(". other --strip-cwd-prefix --search-path dir", "'[path]...' cannot be used with:\n  --strip-cwd-prefix[=<when>]\n  --search-path <search-path>", "<pattern> <path>...")]
    public void Parse_SearchPathBesideWhatItRefuses_GivesClapsConflict(string commandLine, string conflict, string usage) =>
        AssertError($"error: the argument {conflict}\n\nUsage: fd {usage}{Footer}", commandLine.Split(' '));

    [TestMethod]
    [DataRow("--relative-path=x", "unexpected value 'x' for '--relative-path' found; no more were expected\n\nUsage: fd --relative-path [pattern] [path]...")]
    [DataRow(
        "--search-path dir --relative-path --nope",
        "unexpected argument '--nope' found\n\n  tip: a similar argument exists: '--ignore'\n\nUsage: fd --search-path <search-path> [pattern] [path]...")]
    [DataRow(
        "-C dir --nope",
        "unexpected argument '--nope' found\n\n  tip: a similar argument exists: '--ignore'\n\nUsage: fd --base-directory <path> [pattern] [path]...")]
    public void Parse_ErrorBesideTheseOptions_ListsThemAsFdDoes(string commandLine, string message) =>
        AssertError($"error: {message}{Footer}", commandLine.Split(' '));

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
    }
}

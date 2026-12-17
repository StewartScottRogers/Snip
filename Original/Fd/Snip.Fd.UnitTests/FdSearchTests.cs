using Snip.Command.Abstractions;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

[TestClass]
public sealed class FdSearchTests
{
    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-search-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Join(root, "one.cs"), "x");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    public void Run_WithAnUnclosedGroup_PrintsFdsRegexParseErrorAndExitsOne()
    {
        (int exitCode, string output, string error) = Run("(");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(
            "[fd error]: regex parse error:\n    (\n    ^\nerror: unclosed group\n\nNote: You can search for literal substrings with '--fixed-strings' or literal strings with '--exact' options (instead of a regular expression). Alternatively, you can also use the '--glob' option to match on a glob pattern.\n",
            error);
    }

    [TestMethod]
    public void Run_WithAnUnmappedRegexError_PrintsDotNetsMessageAfterFdsPrefix()
    {
        (int exitCode, _, string error) = Run("a**");

        Assert.AreEqual(1, exitCode);
        Assert.IsTrue(error.StartsWith("[fd error]: Invalid pattern 'a**'", StringComparison.Ordinal), error);
    }

    [TestMethod]
    public void Run_WithALookAround_PrintsFdsRegexParseErrorAndExitsOne()
    {
        (int exitCode, string output, string error) = Run("ab(?=c)");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(
            "[fd error]: regex parse error:\n    ab(?=c)\n      ^^^\nerror: look-around, including look-ahead and look-behind, is not supported\n\nNote: You can search for literal substrings with '--fixed-strings' or literal strings with '--exact' options (instead of a regular expression). Alternatively, you can also use the '--glob' option to match on a glob pattern.\n",
            error);
    }

    [TestMethod]
    public void Run_WithAPatternTooLargeForNonBacktracking_PrintsDotNetsMessageAfterFdsPrefix()
    {
        (int exitCode, _, string error) = Run("a{99999}");

        Assert.AreEqual(1, exitCode);
        StringAssert.StartsWith(error, "[fd error]: The specified pattern with RegexOptions.NonBacktracking");
    }
    private (int ExitCode, string Output, string Error) Run(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdCommand command = new(new FdSearch(new DiskWalkFileSystem(), new DiskIgnoreFileSystem(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System), () => root);
        int exitCode = command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }
}

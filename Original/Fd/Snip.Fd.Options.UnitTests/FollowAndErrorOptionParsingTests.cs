namespace Snip.Fd.Options;

/// <summary><c>--follow</c>, <c>--show-errors</c> and <c>--one-file-system</c>, measured on fd 10.5.2.</summary>
[TestClass]
public sealed class FollowAndErrorOptionParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    private static FdParseResult Parse(params string[] arguments) => FdCommandLineParser.Parse(arguments, "fd", unix: true);

    [TestMethod]
    [DataRow(new[] { "-L" }, true)]
    [DataRow(new[] { "--follow" }, true)]
    [DataRow(new[] { "--dereference" }, true)]
    [DataRow(new[] { "-LH", "--follow" }, true)]
    [DataRow(new[] { "--no-follow" }, false)]
    [DataRow(new[] { "-L", "--no-follow" }, false)]
    [DataRow(new[] { "--no-follow", "--dereference" }, true)]
    [DataRow(new[] { "-H" }, false)]
    public void Parse_FollowAndNoFollow_TheLastGivenWins(string[] arguments, bool expected)
    {
        Assert.AreEqual(expected, Parse(arguments).Options!.Follow);
    }

    [TestMethod]
    [DataRow("--one-file-system")]
    [DataRow("--mount")]
    [DataRow("--xdev")]
    public void Parse_OneFileSystemAndItsAliases_SetIt(string argument)
    {
        FdOptions options = Parse(argument).Options!;

        Assert.IsTrue(options.OneFileSystem);
        Assert.IsFalse(options.ShowErrors);
    }

    [TestMethod]
    public void Parse_ShowErrors_SetsIt()
    {
        FdOptions options = Parse("--show-errors").Options!;

        Assert.IsTrue(options.ShowErrors);
        Assert.IsFalse(options.OneFileSystem);
    }

    [TestMethod]
    [DataRow("--follow", "--follow")]
    [DataRow("--dereference", "--follow")]
    [DataRow("--no-follow", "--no-follow")]
    [DataRow("--show-errors", "--show-errors")]
    [DataRow("--xdev", "--one-file-system")]
    public void Parse_FlagGivenAValue_NamesTheOptionNotItsAlias(string argument, string shown)
    {
        FdParseResult result = Parse(argument + "=x");

        Assert.AreEqual(
            $"error: unexpected value 'x' for '{shown}' found; no more were expected\n\nUsage: fd {shown} [pattern] [path]..." + Footer,
            result.ErrorText);
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    [DataRow("[OPTIONS] [pattern] [path]...", new[] { "--no-follow", "--nope" })]
    [DataRow("[OPTIONS] [pattern] [path]...", new[] { "--follow", "--no-follow", "--nope" })]
    [DataRow("--follow [pattern] [path]...", new[] { "--no-follow", "--follow", "--nope" })]
    [DataRow("--hidden [pattern] [path]...", new[] { "--no-follow", "-H", "--nope" })]
    [DataRow("--hidden --follow [pattern] [path]...", new[] { "--follow", "--hidden", "--follow", "--nope" })]
    [DataRow("--one-file-system [pattern] [path]...", new[] { "--mount", "--nope" })]
    [DataRow("<pattern> [path]...", new[] { "--no-follow", "foo", "--nope" })]
    public void Parse_UnknownArgumentAfterThem_UsageLineLeavesOutNoFollowAndWhatItUndid(string usage, string[] arguments)
    {
        FdParseResult result = Parse(arguments);

        Assert.AreEqual(
            $"error: unexpected argument '--nope' found\n\n  tip: a similar argument exists: '--ignore'\n\nUsage: fd {usage}" + Footer,
            result.ErrorText);
    }
}

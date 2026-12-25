using Snip.Command.Abstractions;

namespace Snip.Bat.Wildcards;

[TestClass]
public sealed class BatWindowsArgumentsTests
{
    [TestMethod]
    [DataRow("*.txt b.rs", 2, "a.txt|c.txt|b.rs")]
    [DataRow("\"*.txt\" -r *", 3, "*.txt|-r|.\\-n|.\\--pager=x|a.txt|b.rs|c.txt|cache", DisplayName = "a match is never an option")]
    [DataRow("-- *", 2, "--|--pager=x|-n|a.txt|b.rs|c.txt|cache")]
    [DataRow("cach?", 1, ".\\cache", DisplayName = "a match is never the subcommand")]
    [DataRow("-n cach?", 2, "-n|cache")]
    [DataRow("cache --clear", 2, "cache|--clear")]
    [DataRow("--style=*", 1, "--style=*")]
    [DataRow("nomatch* ***", 2, "nomatch*|***")]
    [DataRow("", 0, "")]
    public void Of_CommandLine_PutsTheMatchesInPlaceOfAPattern(string arguments, int count, string expected)
    {
        FakeWildcardFiles files = new("a.txt", "b.rs", "c.txt", "-n", "--pager=x", "cache");

        IReadOnlyList<string> found = BatWindowsArguments.Of(count, "\"C:\\Program Files\\snip.exe\" view " + arguments, files);

        CollectionAssert.AreEquivalent(expected.Length == 0 ? [] : expected.Split('|'), found.ToArray(), string.Join('|', found));
    }

    [TestMethod]
    [DataRow("?", @".\-")]
    [DataRow("-- ?", @"--|.\-")]
    public void Of_FileNamedDash_IsNotStandardInput(string arguments, string expected) =>
        Assert.AreEqual(expected, string.Join('|', BatWindowsArguments.Of(arguments.Split(' ').Length, "snip view " + arguments, new FakeWildcardFiles("-"))));

    [TestMethod]
    [DataRow(true, true, "a\nb\nq")]
    [DataRow(true, false, null, DisplayName = "the .NET API and the MCP server")]
    [DataRow(false, true, null, DisplayName = "off Windows")]
    public void Run_Wildcard_IsExpandedForTheExecutableOnWindowsOnly(bool windows, bool isProcessOutput, string? expected)
    {
        BatSystem system = new BatTestSystem { Windows = windows }.ToSystem() with
        {
            IsProcessOutput = _ => isProcessOutput,
            ReadCommandLine = () => "snip view [aq].txt",
            WildcardFiles = new FakeWildcardFiles("a.txt", "q.txt", "s.txt"),
        };
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new BatCommand(system).Run(new SnipInvocation(["[aq].txt"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual((expected is null ? 1 : 0, expected ?? string.Empty), (exitCode, output.ToString()));
        Assert.AreEqual(expected is null, error.ToString().Contains("'[aq].txt': No such file", StringComparison.Ordinal));
    }
}

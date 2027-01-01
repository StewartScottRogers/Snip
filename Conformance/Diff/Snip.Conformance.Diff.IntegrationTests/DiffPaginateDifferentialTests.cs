using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Diff;

/// <summary><c>-l</c>: through the system's <c>pr</c>; on Windows, where the pinned diff has none, its refusal.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed partial class DiffPaginateDifferentialTests : DiffDifferentialCases
{
    private static FixtureTreeBuilder Tree() => new FixtureTreeBuilder()
        .AddFile("old", "a\nb\nc\n").AddFile("new", "a\nB\nc\n").AddFile("same", "a\nb\nc\n").AddFile("nothing", string.Empty)
        .AddFile("x/f", "1\n").AddFile("y/f", "2\n").AddFile("x/g", "3\n").AddFile("y/g", "4\n").AddFile("x/only", "o\n")
        .AddFile("-h; $(id) 'q'", "1\n");

    [TestMethod]
    [DataRow("-l", "old", "new")]
    [DataRow("--paginate", "-u", "--label=a b", "--label=c", "old", "new")]
    [DataRow("-l", "-y", "old", "same")]
    [DataRow("-l", "-y", "nothing", "nothing")]
    [DataRow("-l", "--line-format=", "old", "new")]
    [DataRow("-l", "--color=always", "old", "new")]
    [DataRow("-l", "-r", "-s", "x", "y")]
    [DataRow("-l", "--", "-h; $(id) 'q'", "old")]
    public async Task PaginatedOutput_MatchesDiff(params string[] arguments)
    {
        // Git Bash's quoting aside, the Windows build reads an apostrophe in an argument as a quote, and dies writing colour.
        if (OperatingSystem.IsWindows() && arguments.Any(word => word.Contains('\'') || word.StartsWith("--color", StringComparison.Ordinal)))
        {
            return;
        }

        DifferentialOutcome outcome = await RunBothAsync(new DiffRunCase(Tree()), arguments);

        // pr heads each page with the time it is run, which can turn a minute between the two runs.
        Assert.AreEqual(
            (outcome.Upstream.ExitCode, Undated(outcome.Upstream.StandardOutput), Undated(outcome.Upstream.StandardError)),
            (outcome.Snip.ExitCode, Undated(outcome.Snip.StandardOutput), Undated(outcome.Snip.StandardError)),
            string.Join(' ', arguments));
    }

    [TestMethod]
    [DataRow("-l", "old", "same")]
    [DataRow("-l", "-s", "old", "same")]
    [DataRow("-l", "-q", "old", "new")]
    [DataRow("-l", "-q", "-r", "x", "y")]
    public async Task WithNothingToPaginate_MatchesDiff(params string[] arguments) =>
        await AssertMatchesDiffAsync(Tree(), arguments);

    private static string Undated(ReadOnlyMemory<byte> output) => Date().Replace(Encoding.Latin1.GetString(output.Span), "DATE");

    [GeneratedRegex(@"\d{4}-\d\d-\d\d \d\d:\d\d(?= )")]
    private static partial Regex Date();
}

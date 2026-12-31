namespace Snip.Conformance.Diff;

/// <summary>
/// Two directories, and the options of a directory comparison. No argument holds an apostrophe: the Windows build would read it as
/// a quote, so the unit tests hold how such a word is written.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffDirectoryDifferentialTests : DiffDifferentialCases
{
    // The same, different, binary, one-sided and nested files, names that must be quoted and a file opposite a directory.
    private static FixtureTreeBuilder Tree() => new FixtureTreeBuilder()
        .AddFile("a/same", "1\n").AddFile("b/same", "1\n")
        .AddFile("a/Zed", "B\n").AddFile("b/Zed", "C\n")
        .AddFile("a/_u", "u\n").AddFile("b/_u", "v\n")
        .AddFile("a/a-c", "u\n").AddFile("b/a-c", "v\n")
        .AddFile("a/a.b", "u\n").AddFile("b/a.b", "v\n")
        .AddFile("a/sp ace", "u\n").AddFile("b/sp ace", "v\n")
        .AddFile("a/it's", "u\n").AddFile("b/it's", "v\n")
        .AddFile("a/caf\u00e9", "u\n").AddFile("b/caf\u00e9", "v\n")
        .AddFile("a/bin", "\0a\n").AddFile("b/bin", "\0b\n")
        .AddFile("a/sub/deeper/g", "x\n").AddFile("b/sub/deeper/g", "y\n")
        .AddFile("a/only", "o\n").AddFile("b/new", "n\n")
        .AddFile("a/gone/h", "o\n").AddFile("b/made/h", "n\n")
        .AddFile("a/kind/k", "f\n").AddFile("b/kind", "file\n")
        .AddFile("a/empty", string.Empty).AddFile("b/empty/x", "1\n")
        .AddFile("skip", "s*\n# not a comment\n\nne?\n");

    [TestMethod]
    [DataRow]
    [DataRow("-r")]
    [DataRow("-rq")]
    [DataRow("-rs")]
    [DataRow("-rN")]
    [DataRow("-rqN")]
    [DataRow("-rqP")]
    [DataRow("-N")]
    [DataRow("-s")]
    [DataRow("-r", "-U1")]
    [DataRow("-rN", "--unidirectional-new-file")]
    [DataRow("-r", "-a")]
    [DataRow("-rq", "-x", "s*", "--exclude=[ab]*")]
    [DataRow("-rq", "-X", "skip")]
    [DataRow("-rq", "--exclude-from=skip", "-x", "*")]
    [DataRow("-r", "-x", "a b", "-x", "it*")]
    [DataRow("-r", "--exclude=a=b", "--")]
    [DataRow("-r", "--label=p q", "--label", "r#")]
    [DataRow("-rs", "-L", "p q", "-L", "r")]
    [DataRow("-rq", "--label", "x")]
    public async Task Directories_MatchDiff(params string[] options) =>
        await AssertMatchesDiffAsync(Tree(), [.. options, "a", "b"]);

    [TestMethod]
    [DataRow("-rq", "a/", "b/sub/")]
    [DataRow("-rq", "a", "a")]
    [DataRow("-rqN", "a", "nothere")]
    [DataRow("-rqN", "nothere", "a")]
    [DataRow("-uN", "nothere", "a/only")]
    [DataRow("-uN", "a/only", "nothere")]
    [DataRow("-ruN", "a", "b")]
    [DataRow("-N", "nothere", "a/only")]
    [DataRow("-N", "a/only", "nothere")]
    [DataRow("-P", "nothere", "a/only")]
    [DataRow("-P", "a/only", "nothere")]
    [DataRow("-N", "a/kind", "b/kind")]
    [DataRow("-s", "a/same", "b/same")]
    [DataRow("-s", "a/same", "a/same")]
    [DataRow("-q", "a/Zed", "b/Zed")]
    [DataRow("-rq", "a", "nothere")]
    [DataRow("-rq", "-X", "nothere", "a", "b")]
    [DataRow("-rq", "-X", "a", "a", "b")]
    [DataRow("--label=1", "--label=2", "--label=3", "a", "b")]
    public async Task DirectoryOperands_MatchDiff(params string[] arguments) => await AssertMatchesDiffAsync(Tree(), arguments);

    [TestMethod]
    [DataRow("-i")]
    [DataRow("-w")]
    [DataRow("-b")]
    [DataRow("-Z")]
    [DataRow("-E")]
    [DataRow("--strip-trailing-cr")]
    [DataRow("-bi")]
    [DataRow("-wq")]
    public async Task IgnoredDifferences_MatchDiff(string option)
    {
        const string Old = "a b\nc  d\ne\t f\nx \ny\nZ\n q\n\tt\nab\tc\nr\r\n s\n\vv\nlast ";
        const string New = "a  b\nc d\ne f\nx\ny \t\nz\nq\n        t\nab      c\nr\ns\nv\nlast\n";

        await AssertMatchesDiffAsync(Files(Old, New), option, "old", "new");
        await AssertMatchesDiffAsync(Files(Old, New), option, "-U1", "-s", "old", "new");
        await AssertMatchesDiffAsync(Files(Old, Old), option, "-s", "old", "new");
    }

    [TestMethod]
    [DataRow("--strip-trailing-cr", "x\r\r\n", "x\n")]
    [DataRow("--strip-trailing-cr", "x\r", "x")]
    [DataRow("-b", "a\u00a0b\n", "a b\n")]
    [DataRow("-i", "\u00c9\n", "\u00e9\n")]
    public async Task EdgesOfWhatIsIgnored_MatchDiff(string option, string old, string @new) =>
        await AssertMatchesDiffAsync(Files(old, @new), option, "old", "new");

    [TestMethod]
    [DataRow("?")]
    [DataRow("??*")]
    [DataRow("[!a]*")]
    [DataRow("[[:upper:]_]*")]
    [DataRow("*[-.]*")]
    public async Task ExcludePatterns_MatchDiff(string pattern) =>
        await AssertMatchesDiffAsync(Tree(), "-rq", "-x", pattern, "a", "b");
}

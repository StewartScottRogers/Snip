namespace Snip.Conformance.Diff;

/// <summary><c>--from-file</c>, <c>--to-file</c>, <c>-S</c> and <c>--ignore-file-name-case</c>.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffManyFileDifferentialTests : DiffDifferentialCases
{
    // Names that differ between the two directories in case alone; no directory holds two such names, so any disk can hold them.
    private static FixtureTreeBuilder Tree() => new FixtureTreeBuilder()
        .AddFile("a/A", "1\n").AddFile("b/A", "2\n")
        .AddFile("a/b", "1\n").AddFile("b/b", "2\n")
        .AddFile("a/_z", "1\n").AddFile("b/_z", "2\n")
        .AddFile("a/Case", "1\n").AddFile("b/case", "2\n")
        .AddFile("a/Sub/f", "1\n").AddFile("b/sub/f", "2\n")
        .AddFile("a/dir/C", "1\n").AddFile("b/dir/C", "2\n")
        .AddFile("a/dir/a", "1\n").AddFile("b/dir/a", "2\n")
        .AddFile("a/only", "o\n")
        .AddFile("one", "1\n3\n").AddFile("two", "1\n4\n").AddFile("three", "5\n");

    [TestMethod]
    [DataRow("-S", "b")]
    [DataRow("-rSb")]
    [DataRow("-r", "--starting-file=Case")]
    [DataRow("-N", "-S", "b")]
    [DataRow("-S", "zz")]
    [DataRow("--ignore-file-name-case")]
    [DataRow("-r", "--ignore-file-name-case")]
    [DataRow("-rN", "--ignore-file-name-case")]
    [DataRow("-r", "--ignore-file-name-case", "--no-ignore-file-name-case")]
    [DataRow("-r", "--ignore-file-name-case", "-S", "B")]
    [DataRow("-r", "--ignore-file-name-case", "-x", "case")]
    [DataRow("-r", "--ignore-file-name-case", "-x", "c*", "-x", "A")]
    [DataRow("-rc")]
    [DataRow("-ru", "-p")]
    public async Task DirectoryOptions_MatchDiff(params string[] options) =>
        await AssertMatchesDiffAsync(Tree(), [.. options, "a", "b"]);

    // Only a directory named as the file of --from-file or --to-file differs from diff 3.12, with more than one operand.
    [TestMethod]
    [DataRow("--from-file=one", "two", "three")]
    [DataRow("--from-file=one")]
    [DataRow("--from-file", "one", "two", "--from-file=one")]
    [DataRow("--to-file=one", "two", "three")]
    [DataRow("--from-file=one", "nofile", "two")]
    [DataRow("--from-file=one", "--", "-u")]
    [DataRow("--from-file=a", "one")]
    [DataRow("--to-file=b", "a/b")]
    [DataRow("--from-file=a", "nothing", "nowhere")]
    [DataRow("-s", "--from-file=one", "one", "two")]
    public async Task OneFileAgainstMany_MatchesDiff(params string[] arguments) => await AssertMatchesDiffAsync(Tree(), arguments);
}

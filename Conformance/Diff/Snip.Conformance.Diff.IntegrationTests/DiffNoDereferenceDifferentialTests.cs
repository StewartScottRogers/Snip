namespace Snip.Conformance.Diff;

/// <summary>Trees with symbolic links, compared with <c>--no-dereference</c> and without.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffNoDereferenceDifferentialTests : DiffDifferentialCases
{
    private static FixtureTreeBuilder Tree() => new FixtureTreeBuilder()
        .AddFile("f", "a\n").AddFile("g", "b\n").AddFile("empty", string.Empty).AddFile("out1/h", "1\n").AddFile("out2/h", "2\n")
        .AddFile("a/kind", "a\n").AddFile("b/mix/h", "2\n").AddFile("a/gone/z", "z\n").AddDirectory("b/kept");

    private static void AddLinks(string root)
    {
        string Under(string path) => Path.Combine(root, path);
        foreach ((string link, string target) in new[]
        {
            ("lf", "f"), ("lf2", "f"), ("lg", "g"), ("dang", "nowhere"), ("dang2", "other"), ("lu", "\u00e9"), ("lq", "it's"),
            ("a/differ", "1"), ("b/differ", "2"), ("a/kind2", "kind"), ("b/kind", "f"), ("a/same", "s"), ("b/same", "s"),
            ("a/only", "f"), ("b/new", "f"), ("a/gone/l", "f"),
        })
        {
            File.CreateSymbolicLink(Under(link), target);
        }

        Directory.CreateSymbolicLink(Under("lout"), "out1");
        Directory.CreateSymbolicLink(Under("a/dl"), Path.Combine("..", "out1"));
        Directory.CreateSymbolicLink(Under("b/dl"), Path.Combine("..", "out2"));
        Directory.CreateSymbolicLink(Under("a/mix"), Path.Combine("..", "out1"));
    }

    [TestMethod]
    [DataRow("lf", "lf2")]
    [DataRow("-s", "lf", "lf2")]
    [DataRow("-s", "lf", "lf")]
    [DataRow("-y", "lf", "lf")]
    [DataRow("-s", "dang", "dang")]
    [DataRow("lf", "lg")]
    [DataRow("-u", "--label=A", "--label=B", "lf", "lg")]
    [DataRow("lu", "lq")]
    [DataRow("dang", "dang2")]
    [DataRow("lf", "f")]
    [DataRow("--label=A", "--label=B", "lf", "f")]
    [DataRow("empty", "lf")]
    [DataRow("lout", "f")]
    [DataRow("lout", "out1")]
    [DataRow("lf", "out1")]
    [DataRow("lf", "nothere")]
    [DataRow("nothere", "lf")]
    [DataRow("-N", "lf", "nothere")]
    [DataRow("-N", "nothere", "lf")]
    [DataRow("-P", "nothere", "lf")]
    [DataRow("-N", "f", "nothere")]
    [DataRow("a", "b")]
    [DataRow("-r", "a", "b")]
    [DataRow("-rs", "a", "b")]
    [DataRow("-rq", "a", "b")]
    [DataRow("-rN", "a", "b")]
    [DataRow("-rN", "--unidirectional-new-file", "b", "a")]
    [DataRow("--from-file=lf", "lf2", "lg", "f")]
    public async Task Links_MatchDiff(params string[] arguments) => await AssertLinksMatchAsync(["--no-dereference", .. arguments]);

    [TestMethod]
    [DataRow("lf", "lg")]
    [DataRow("lout", "f")]
    public async Task FollowedLinks_MatchDiff(params string[] arguments) => await AssertLinksMatchAsync(arguments);

    private async Task AssertLinksMatchAsync(string[] arguments)
    {
        DifferentialOutcome outcome = await RunBothAsync(new DiffRunCase(Tree()), arguments, AddLinks);

        Assert.AreEqual(string.Empty, outcome.DifferenceReport, string.Join(' ', arguments));
    }
}

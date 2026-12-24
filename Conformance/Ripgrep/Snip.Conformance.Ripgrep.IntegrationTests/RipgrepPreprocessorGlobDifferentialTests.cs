namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search</c> with the pinned rg 16.0.0 on which files <c>--pre-glob</c> runs <c>--pre</c> on
/// (<see cref="RipgrepComparer" />). The preprocessor is the platform's <c>sort</c>, so the line numbers printed for a file
/// it ran on differ from those of the file as it is.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepPreprocessorGlobDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("#a.txt")]
    [DataRow("\\#a.txt")]
    [DataRow("a.txt ")]
    [DataRow("a.txt   ")]
    [DataRow("a.txt\\ ")]
    [DataRow("a.txt\t")]
    [DataRow(" a.txt")]
    [DataRow("!")]
    [DataRow("!a.txt ")]
    [DataRow("!#a.txt")]
    [DataRow("\\!a.txt")]
    [DataRow("/a.txt")]
    [DataRow("/data/a.txt")]
    [DataRow("a.txt/")]
    [DataRow("data/")]
    [DataRow("**")]
    [DataRow("{a,b}.txt")]
    [DataRow("A.TXT")]
    [DataRow("a.txt", "!a.txt")]
    [DataRow("!a.txt", "a.txt")]
    [DataRow("a.txt", "#b.txt")]
    public async Task PreGlob_ChoosesTheFilesThePreprocessorRunsOn_MatchesRg(params string[] values) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, Arguments(values));

    [TestMethod]
    public async Task PreGlobWithGlobCaseInsensitive_StillCountsCase_MatchesRg() =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, ["--glob-case-insensitive", .. Arguments("A.TXT")]);

    [TestMethod]
    [DataRow("[")]
    [DataRow("![")]
    [DataRow("![ ")]
    [DataRow("!{a")]
    [DataRow("a}")]
    [DataRow("![z-a]")]
    [DataRow("a.txt", "[", "{a")]
    [DataRow("a.txt", "{a", "[")]
    [DataRow("#[", "[")]
    public async Task PreGlob_InvalidValue_NamesTheFirstAndExitsTwo_MatchesRg(params string[] values) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 2, Arguments(values));

    private static string[] Arguments(params string[] values) =>
        ["--pre", "sort", .. values.SelectMany(value => new[] { "--pre-glob", value }), "-n", "--sort", "path", "alpha", "data/a.txt", "data/b.txt"];
}

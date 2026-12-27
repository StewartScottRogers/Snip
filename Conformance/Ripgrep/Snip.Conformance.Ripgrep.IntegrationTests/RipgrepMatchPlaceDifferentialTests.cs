namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search</c> with the pinned rg 16.0.0 on where it looks for matches beside the line it looks in, what <c>-v</c>
/// reports around <c>-m</c>'s limit and <c>--stop-on-nonmatch</c>, and empty matches between the bytes of a character
/// (<see cref="RipgrepComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepMatchPlaceDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-o", "\\Aalpha")]
    [DataRow("-n", "-r", "<$0>", "(?-m)^\\w+")]
    [DataRow("-P", "--column", "-n", "^")]
    [DataRow("-P", "--vimgrep", "^$")]
    [DataRow("-o", "-b", "x*")]
    [DataRow("--count-matches", "x*")]
    [DataRow("-v", "--stop-on-nonmatch", "-n", "alpha")]
    [DataRow("-v", "--stop-on-nonmatch", "-n", "-C2", "alpha")]
    [DataRow("-v", "-m1", "-B2", "-n", "alpha")]
    [DataRow("-v", "-m2", "-B1", "-n", "alpha")]
    public async Task Search_LinesBesideTheMatch_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun([.. arguments, "data/a.txt"]) { StandardInput = string.Empty });
}

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search</c> with the pinned rg 16.0.0 on repetitions before a word boundary, from which .NET's engine that backtracks does not
/// always give back a character (ADR-0441, <see cref="RipgrepComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepBoundaryDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("[^a-z]+\\b-")]
    [DataRow("[^a-z]+?\\b-")]
    [DataRow("[[:^alpha:]]+\\b{start}")]
    public async Task Search_NegatedClassBeforeABoundary_MatchesRg(string pattern) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun("-on", pattern) { StandardInput = "aa 12-x\n" });

    [TestMethod]
    [DataRow("[^a-z]{1,3}\\b.")]
    [DataRow("([^0-9]+)\\b ")]
    [DataRow("(?:[^a-z])+\\b-")]
    [DataRow("(?i)[^k]+\\b-")]
    [DataRow("(?x)[^a-z] +\\b -")]
    [DataRow("[^\u00E9]+\\b-")]
    [DataRow("[^\u00E8-\u00EA]+\\b-")]
    [DataRow("\\W+\\B")]
    [DataRow("[^\\w]+?\\B")]
    [DataRow("\\D+\\B.")]
    [DataRow("\\P{Nd}{2,}\\B")]
    [DataRow("[^a-z]+\\b{end}-")]
    [DataRow("(?:-+)\\B")]
    [DataRow("(?:-|)-\\B")]
    [DataRow("[-]{1,3}?\\B")]
    [DataRow("\\x2D+\\B")]
    [DataRow(" +\\B")]
    public async Task Search_RepetitionBeforeABoundary_MatchesRg(string pattern) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun("-on", pattern) { StandardInput = "aa 12-x\nab--cd \u00E9-\u00E9\n1 -- K-2\nab---cd  e\n" });
}

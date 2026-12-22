namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvgrep</c> with csvkit 2.2.0's <c>csvgrep</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvgrepDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvgrep", new FixtureTreeBuilder()
        .AddFile("people.csv", "id,name,score\n1,Ann,9.5\n2,\"Bob, Jr\",7\n3,Zoë,\n")
        .AddFile("wanted.txt", "Ann\nZoë\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("Ann")]
    [DataRow("nobody")]
    public async Task Match_KeepsRowsContainingTheText_MatchesCsvkit(string text) =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "name", "-m", text, "people.csv");

    [TestMethod]
    [DataRow("^(Ann|Bob)")]
    [DataRow("(")]
    public async Task Regex_KeepsRowsThePatternMatches_MatchesCsvkit(string pattern) =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "2", "-r", pattern, "people.csv");

    [TestMethod]
    public async Task InvertMatch_KeepsTheOtherRows_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "name", "-m", "Ann", "-i", "people.csv");

    [TestMethod]
    public async Task AnyMatch_KeepsRowsWhereOneColumnMatches_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "id,score", "-m", "7", "-a", "people.csv");

    [TestMethod]
    public async Task File_KeepsRowsEqualToALineOfTheFile_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "name", "-f", "wanted.txt", "people.csv");

    [TestMethod]
    public async Task NoColumns_IsAUsageError_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-m", "Ann", "people.csv");
}

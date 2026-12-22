namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvjoin</c> with csvkit 2.2.0's <c>csvjoin</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvjoinDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvjoin", new FixtureTreeBuilder()
        .AddFile("people.csv", "id,name,score\n1,Ann,9.5\n2,\"Bob, Jr\",7\n3,Zoë,\n")
        .AddFile("cities.csv", "id,city\n1,Oslo\n3,Rome\n4,Lima\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--outer")]
    [DataRow("--left")]
    [DataRow("--right")]
    public async Task JoinKind_KeepsUnmatchedRows_MatchesCsvkit(string kind) =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "id", kind, "people.csv", "cities.csv");

    [TestMethod]
    public async Task Columns_JoinsRowsWithEqualValues_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "id", "people.csv", "cities.csv");

    [TestMethod]
    public async Task NoColumns_JoinsRowsByPosition_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "people.csv", "cities.csv");

    [TestMethod]
    public async Task JoinKind_WithoutColumns_IsAUsageError_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--left", "people.csv", "cities.csv");
}

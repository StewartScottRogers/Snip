namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvstat</c> with csvkit 2.2.0's <c>csvstat</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvstatDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvstat", new FixtureTreeBuilder()
        .AddFile("people.csv", "id,name,score\n1,Ann,9.5\n2,\"Bob, Jr\",7\n3,Zoë,\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--csv")]
    [DataRow("--json")]
    public async Task OutputFormat_WritesEveryStatistic_MatchesCsvkit(string format) =>
        await Comparer.AssertMatchesAsync(TestContext, format, "people.csv");

    [TestMethod]
    public async Task NoOption_DescribesEachColumn_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "people.csv");

    [TestMethod]
    [DataRow("--type")]
    [DataRow("--nulls")]
    [DataRow("--mean")]
    [DataRow("--stdev")]
    [DataRow("--freq")]
    [DataRow("--count")]
    public async Task Operation_PrintsOneStatistic_MatchesCsvkit(string operation) =>
        await Comparer.AssertMatchesAsync(TestContext, operation, "people.csv");

    [TestMethod]
    public async Task DecimalFormat_FormatsNumbers_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "score", "--sum", "--decimal-format", "%.1f", "people.csv");

    [TestMethod]
    public async Task TwoOperations_IsAUsageError_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--min", "--max", "people.csv");
}

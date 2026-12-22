namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvsort</c> with csvkit 2.2.0's <c>csvsort</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvsortDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvsort", new FixtureTreeBuilder()
        .AddFile("mixed.csv", "name,size,day\nbeta,10,2024-02-01\nAlpha,9,2023-12-31\nalpha,,2024-01-15\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("name")]
    [DataRow("size")]
    [DataRow("day")]
    [DataRow("nope")]
    public async Task Columns_SortsByTheColumnsInferredType_MatchesCsvkit(string column) =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", column, "mixed.csv");

    [TestMethod]
    public async Task Reverse_SortsDescending_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "size", "-r", "mixed.csv");

    [TestMethod]
    public async Task IgnoreCase_SortsTextWithoutCase_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "name", "-i", "mixed.csv");

    [TestMethod]
    public async Task NoInference_SortsNumbersAsText_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", "size", "-I", "mixed.csv");
}

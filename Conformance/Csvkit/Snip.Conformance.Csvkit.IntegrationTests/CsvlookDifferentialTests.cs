namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvlook</c> with csvkit 2.2.0's <c>csvlook</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvlookDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvlook", new FixtureTreeBuilder()
        .AddFile("people.csv", "id,name,score\n1,Ann,9.5\n2,\"Bob, Jr\",7\n3,Zoë,\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task NoOption_DrawsATable_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "people.csv");

    [TestMethod]
    [DataRow("--max-rows", "1")]
    [DataRow("--max-columns", "2")]
    [DataRow("--max-column-width", "5")]
    [DataRow("--max-precision", "0")]
    public async Task Limit_CutsTheTable_MatchesCsvkit(string option, string limit) =>
        await Comparer.AssertMatchesAsync(TestContext, option, limit, "people.csv");

    [TestMethod]
    public async Task NoInference_KeepsValuesAsText_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "-I", "people.csv");

    [TestMethod]
    public async Task NoHeaderRow_NamesTheColumnsByLetter_MatchesCsvkit() =>
        await Comparer.AssertMatchesWithInputAsync(TestContext, "1,x\n2,y\n", "-H");
}

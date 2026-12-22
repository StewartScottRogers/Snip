namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvcut</c> with csvkit 2.2.0's <c>csvcut</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvcutDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvcut", new FixtureTreeBuilder()
        .AddFile("people.csv", "id,name,score\n1,Ann,9.5\n2,\"Bob, Jr\",7\n3,Zoë,\n")
        .AddFile("empty-rows.csv", "a,b\n1,2\n,\n3,4\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("name,id")]
    [DataRow("2-3")]
    [DataRow("3,1")]
    [DataRow("nope")]
    [DataRow("9")]
    public async Task Columns_SelectsColumnsInTheOrderGiven_MatchesCsvkit(string columns) =>
        await Comparer.AssertMatchesAsync(TestContext, "-c", columns, "people.csv");

    [TestMethod]
    public async Task NotColumns_LeavesColumnsOut_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-C", "name", "people.csv");

    [TestMethod]
    public async Task Names_ListsTheColumns_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "-n", "people.csv");

    [TestMethod]
    public async Task DeleteEmptyRows_LeavesOutRowsWithNoValue_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-x", "empty-rows.csv");

    [TestMethod]
    public async Task NoFile_ReadsStandardInput_MatchesCsvkit() =>
        await Comparer.AssertMatchesWithInputAsync(TestContext, "a;b\n1;2\n", "-d", ";", "-l");

    [TestMethod]
    public async Task Version_PrintsTheToolAndItsVersion_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "--version");

    [TestMethod]
    public async Task UnknownOption_IsAUsageError_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "--nope");

    [TestMethod]
    public async Task MissingFile_IsAnError_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "no-such-file.csv");
}

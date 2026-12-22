namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvstack</c> with csvkit 2.2.0's <c>csvstack</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvstackDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvstack", new FixtureTreeBuilder()
        .AddFile("first.csv", "a,b\n1,2\n")
        .AddFile("second.csv", "a,b\n3,4\n")
        .AddFile("reordered.csv", "b,c\n5,6\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("second.csv")]
    [DataRow("reordered.csv")]
    public async Task Files_StacksTheirRows_MatchesCsvkit(string secondFile) =>
        await Comparer.AssertMatchesAsync(TestContext, "first.csv", secondFile);

    [TestMethod]
    [DataRow("x,y")]
    [DataRow("x")]
    public async Task Groups_AddsAGroupingColumn_MatchesCsvkit(string groups) =>
        await Comparer.AssertMatchesAsync(TestContext, "-g", groups, "-n", "source", "first.csv", "second.csv");

    [TestMethod]
    public async Task Filenames_GroupsByFileName_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--filenames", "first.csv", "second.csv");

    [TestMethod]
    public async Task NoHeaderRow_StacksEveryRow_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-H", "first.csv", "second.csv");
}

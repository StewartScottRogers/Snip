namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvclean</c> with csvkit 2.2.0's <c>csvclean</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvcleanDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvclean", new FixtureTreeBuilder()
        .AddFile("clean.csv", "a,b\n1,2\n")
        .AddFile("ragged.csv", "a,b,c\n1,2,3\n4,5\n6,7,8,9\n")
        .AddFile("empty-column.csv", "a,b,c\n1,,3\n4,,6\n")
        .AddFile("spaced-header.csv", " a ,\"b\n b\"\n1,2\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("clean.csv")]
    [DataRow("ragged.csv")]
    public async Task LengthMismatch_ReportsRowsOfAnotherLength_MatchesCsvkit(string file) =>
        await Comparer.AssertMatchesAsync(TestContext, "--length-mismatch", file);

    [TestMethod]
    public async Task EmptyColumns_ReportsColumnsWithNoValue_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--empty-columns", "empty-column.csv");

    [TestMethod]
    public async Task OmitErrorRows_LeavesReportedRowsOut_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-a", "--omit-error-rows", "--label", "-", "ragged.csv");

    [TestMethod]
    public async Task FillShortRows_PadsWithTheFillValue_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--fill-short-rows", "--fillvalue", "none", "ragged.csv");

    [TestMethod]
    public async Task HeaderNormalizeSpace_TrimsAndCollapsesHeaderSpace_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--header-normalize-space", "spaced-header.csv");

    [TestMethod]
    public async Task NoCheckOrFix_IsAUsageError_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "clean.csv");
}

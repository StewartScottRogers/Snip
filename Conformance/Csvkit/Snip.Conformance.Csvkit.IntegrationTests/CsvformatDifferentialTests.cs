namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvformat</c> with csvkit 2.2.0's <c>csvformat</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvformatDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvformat", new FixtureTreeBuilder()
        .AddFile("people.csv", "id,name,score\n1,Ann,9.5\n2,\"Bob, Jr\",7\n3,Zoë,\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task OutDelimiter_SeparatesFieldsWithIt_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-D", "|", "people.csv");

    [TestMethod]
    public async Task OutTabs_SeparatesFieldsWithTabs_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "-T", "people.csv");

    [TestMethod]
    public async Task SkipHeader_LeavesOutTheHeaderRow_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "-E", "people.csv");

    [TestMethod]
    public async Task OutQuoting_QuotesEveryFieldWithTheQuoteCharacter_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-U", "1", "-Q", "'", "people.csv");

    [TestMethod]
    public async Task OutQuotingTwo_LeavesInferredNumbersUnquoted_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-U", "2", "people.csv");

    [TestMethod]
    public async Task OutLineTerminator_EndsEachRowWithIt_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-M", ";", "people.csv");

    [TestMethod]
    public async Task OutQuoting_OutsideTheChoices_IsAUsageError_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-U", "9", "people.csv");
}

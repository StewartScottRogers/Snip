namespace Snip.Conformance.Csvkit;

/// <summary>
/// Compares <c>snip csv csvpy</c> with csvkit 2.2.0's <c>csvpy</c> (<see cref="CsvkitToolComparer" />) on the runs that
/// end before the Python shell: <c>snip</c> starts none (ADR-0153), so a file that loads is not compared.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvpyDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvpy", new FixtureTreeBuilder()
        .AddFile("p.csv", "a,b\n1,2\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-h")]
    [DataRow("-V")]
    [DataRow("--nope")]
    [DataRow("missing.csv")]
    public async Task ARunThatStartsNoShell_MatchesCsvkit(string argument) =>
        await Comparer.AssertMatchesAsync(TestContext, argument);

    [TestMethod]
    public async Task StandardInput_IsAUsageError_MatchesCsvkit() =>
        await Comparer.AssertMatchesWithInputAsync(TestContext, "a,b\n1,2\n");
}

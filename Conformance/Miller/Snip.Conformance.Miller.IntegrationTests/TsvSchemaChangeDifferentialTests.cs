namespace Snip.Conformance.Miller;

/// <summary>Compares the error for a record whose names do not match the TSV header with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class TsvSchemaChangeDifferentialTests
{
    private const string ChangedNames = "{\"a\":1,\"n\":null}\n{\"b\":2}\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--ijsonl", "--otsv", "cat")]
    [DataRow("--ijsonl", "--otsv", "--headerless-tsv-output", "cat")]
    [DataRow("--ijsonl", "--ocsv", "cat")]
    public async Task ChangedNames_WritesBothErrorLinesAndExitsOne_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, ChangedNames, arguments)).ExitCode);
}

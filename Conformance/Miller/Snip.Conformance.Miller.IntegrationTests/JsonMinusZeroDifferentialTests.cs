namespace Snip.Conformance.Miller;

/// <summary>Compares how signed zeros and other signed numbers read from data are written with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class JsonMinusZeroDifferentialTests
{
    private const string Fields = "k\n-0\n+0\n-0x0\n-0b0\n-0.0\n+5\n-00\n-0e0\n-5\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--icsv", "--ojsonl", "cat")]
    [DataRow("--icsv", "--ojson", "cat")]
    [DataRow("--icsv", "--ojson", "--jvquoteall", "cat")]
    [DataRow("--icsv", "--ocsv", "cat")]
    [DataRow("--icsv", "--oxtab", "cat")]
    [DataRow("--icsv", "--ojson", "put", "$x = $k . \"x\"; $y = [$k]; $z = -0.0 * 1")]
    public async Task CsvInput_SignedNumbers_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Fields, arguments)).ExitCode);

    [TestMethod]
    [DataRow("--ojson")]
    [DataRow("--ojsonl")]
    [DataRow("--ocsv")]
    public async Task JsonInput_MinusZero_MatchesMlr(string outputFormat) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "{\"n\":-0,\"a\":[-0,{\"b\":-0}]}\n", "--ijson", outputFormat, "cat")).ExitCode);
}

namespace Snip.Conformance.Miller;

/// <summary>Compares the line fmtnum and fmtifnum print on standard output for a format they cannot use with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class UnhandledNumberFormatDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("end{print fmtnum(17,\"abc\"); print fmtnum(18,\"abc\"); print fmtifnum(3,\"abc\")}")]
    [DataRow("end{print fmtnum(17,\"%d%d\"); print fmtnum(1,\"%%\"); print fmtnum(1,\"%d%\")}")]
    [DataRow("end{print fmtnum([1,2,\"x\"],\"abc\"); print fmtifnum({\"a\":1,\"b\":\"y\"},\"%d and %s\")}")]
    [DataRow("end{print fmtnum(\"x\",\"abc\"); print fmtnum(true,\"abc\"); print fmtnum(1,\"\"); print fmtnum(absent,\"abc\")}")]
    public async Task Fmtnum_InEndBlock_MatchesMlr(string program) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", program)).ExitCode);

    [TestMethod]
    public async Task Fmtnum_OfFields_PrintsAheadOfTheRecords_MatchesMlr() =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "--icsv", "--ojson", "put", "print \"p\"; $c=fmtnum($a,\"abc\"); $d=fmtifnum($b,\"xyz\")", "in.csv")).ExitCode);

    [TestMethod]
    public async Task Fmtnum_BeforeAFailedAssertion_KeepsItsLine_MatchesMlr() =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, "--icsv", "--ojson", "put", "$c=fmtnum($a,\"abc\"); $d=asserting_string($a)", "in.csv")).ExitCode);
}

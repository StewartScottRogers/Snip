namespace Snip.Conformance.Miller;

/// <summary>Compares the float results of <c>**</c>, to the last digit, with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class PowerOperatorDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("5**70")]
    [DataRow("7**80")]
    [DataRow("1.1**10")]
    [DataRow("0.1**7")]
    [DataRow("1.7**33.3")]
    [DataRow("7** -3")]
    [DataRow("1.7** -33.8")]
    [DataRow("(-1.1)**7")]
    [DataRow("(-1.1)**0.3")]
    [DataRow("1e-310**0.3")]
    [DataRow("1.5** -1800")]
    [DataRow("10.5**400")]
    [DataRow("(-0.0)** -3")]
    [DataRow("(-1/0)**3")]
    [DataRow("(1/0)** -1.5")]
    [DataRow("sqrt(-1)**0")]
    [DataRow("2**sqrt(-1)")]
    public async Task Put_PowerExpression_MatchesMlr(string expression) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", $"end{{print {expression}}}")).ExitCode);
}

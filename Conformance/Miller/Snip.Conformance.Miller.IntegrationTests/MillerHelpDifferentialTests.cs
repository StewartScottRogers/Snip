namespace Snip.Conformance.Miller;

/// <summary>
/// Compares Miller's help flags and <c>help</c> topics with the pinned mlr 6.24.0. <c>-L</c> and <c>help file-formats</c> are
/// compared by unit tests only, until every verb and format they describe is ported (ADR-0269).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerHelpDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-l")]
    [DataRow("-f")]
    [DataRow("-F")]
    [DataRow("-k")]
    [DataRow("-K")]
    [DataRow("-f", "extra")]
    [DataRow("--icsv", "-k")]
    [DataRow("--list-color-codes")]
    [DataRow("--list-color-names")]
    [DataRow("--list-color-names", "extra")]
    public async Task Run_InformationFlag_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("topics")]
    [DataRow("topics", "extra")]
    [DataRow("basic-examples")]
    [DataRow("mlrrc")]
    [DataRow("mlrrc", "x", "y")]
    [DataRow("type-arithmetic-info")]
    [DataRow("type-arithmetic-info-extended")]
    [DataRow("list-verbs")]
    [DataRow("list-verbs", "x")]
    [DataRow("verb")]
    [DataRow("verb", "nosuch", "cat")]
    [DataRow("list-functions")]
    [DataRow("list-function-classes")]
    [DataRow("list-functions-in-class")]
    [DataRow("list-functions-in-class", "math", "nosuch", "higher-order-functions")]
    [DataRow("usage-functions")]
    [DataRow("usage-functions-by-class")]
    [DataRow("function")]
    [DataRow("function", "strptime", "nosuch", "+", "?:")]
    [DataRow("list-keywords")]
    [DataRow("usage-keywords")]
    [DataRow("keyword")]
    [DataRow("keyword", "emit", "nosuch", "ENV")]
    public async Task Run_HelpTopic_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, ["help", .. arguments])).ExitCode);
}

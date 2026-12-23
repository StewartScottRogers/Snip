namespace Snip.Conformance.Miller;

/// <summary>Compares the <c>gen</c> pseudo-format, which generates records in place of reading them, with the pinned mlr 6.24.0.</summary>
/// <remarks>A step of 0 generates without end, so every test has a time limit, whose cancellation stops both programs.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerGenDifferentialTests
{
    private const int TimeLimitMilliseconds = 120_000;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("--igen", "cat")]
    [DataRow("-i", "gen", "--gen-stop", "2", "cat")]
    [DataRow("--gen-stop", "3", "cat")]
    [DataRow("--gen-start", "98", "cat")]
    [DataRow("--gen-step", "40", "cat")]
    [DataRow("--gen-field-name", "k", "--ojson", "head", "-n", "2")]
    [DataRow("--gen-field-name", "", "--gen-stop", "2", "--ojson", "cat")]
    [DataRow("--gen-start", "5", "--gen-step", "-2", "--gen-stop", "1", "cat")]
    [DataRow("--gen-step", "0.1", "--gen-stop", "1.35", "cat")]
    [DataRow("--gen-start", "0x10", "--gen-stop", "18", "cat")]
    [DataRow("--gen-start", "1.50", "--gen-step", "0.25", "--gen-stop", "2", "cat")]
    [DataRow("--gen-start", "9223372036854775806", "--gen-stop", "9223372036854775807", "head", "-n", "4")]
    [DataRow("-O", "--gen-start", "010", "--gen-stop", "012", "cat")]
    [DataRow("--gen-stop", "0", "--ojson", "cat")]
    [DataRow("--gen-stop", "1200", "tail", "-n", "1")]
    [DataRow("--gen-stop", "3", "put", "$a=NR.\":\".FNR.\":\".FILENAME.\":\".FILENUM;end{print NR.\":\".FILENAME}")]
    public async Task Gen_Numbers_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("--igen", "--gen-stop", "2", "cat", "nosuch.csv")]
    [DataRow("-n", "--igen", "--gen-stop", "2", "cat")]
    [DataRow("--igen", "--gen-stop", "2", "cat")]
    public async Task Gen_AnyInputNamedOrGiven_IsNotRead_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "i=7\n", arguments)).ExitCode);

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("--igen", "--gen-step", "0", "--gen-stop", "3", "head", "-n", "2")]
    [DataRow("--igen", "--gen-step", "0", "--gen-stop", "3", "cat", "then", "put", "$z=NR", "then", "head", "-n", "2", "then", "put", "end{print \"x\"}")]
    public async Task Gen_StepZeroIntoHead_Ends_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("--gen-start", "x", "cat")]
    [DataRow("--gen-step", "y", "--gen-stop", "z", "--ojson", "cat")]
    [DataRow("--gen-stop", "", "cat")]
    [DataRow("--gen-start", "007", "cat")]
    [DataRow("--gen-stop", "true", "put", "-q", "end{print FILENAME.NR.FILENUM}")]
    [DataRow("--io", "gen", "cat")]
    public async Task Gen_Refused_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);
}

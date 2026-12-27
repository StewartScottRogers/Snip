namespace Snip.Conformance.Miller;

/// <summary>Compares command-line errors written as JSON (<c>--errors-json</c>, <c>MLR_ERRORS_JSON</c>) with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerErrorsJsonDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--icvs", "cat", "in.csv", DisplayName = "unknown flag")]
    [DataRow("--c2jsn", "cat", "in.csv", DisplayName = "unknown flag near format keystroke savers")]
    [DataRow("--<&>é\t\u0001\"\\", "cat", DisplayName = "unknown flag with characters JSON escapes")]
    [DataRow("nosuch", DisplayName = "unknown verb")]
    [DataRow("-n", "flitre", DisplayName = "unknown verb with near matches")]
    [DataRow("-n", "head", "-x", "3", DisplayName = "unknown verb flag, after the usage")]
    [DataRow("-n", "cat", "--foo", DisplayName = "unknown verb flag with nothing near")]
    [DataRow("-n", "nothing", "--x", DisplayName = "unknown flag of a verb without flags")]
    [DataRow("-n", "head", "-n", "x")]
    [DataRow("-n", "cut")]
    [DataRow("-n", "put")]
    [DataRow("-n", "seqgen", "-f")]
    [DataRow("-n", "step", "-a", "nosuch", "-f", "x")]
    [DataRow("-n", "stats1", "-a", "nosuch", "-f", "x")]
    [DataRow("-n", "case")]
    [DataRow("-n", "step", DisplayName = "fault mlr finds while building the verb")]
    [DataRow("-n", "merge-fields", "-a", "nosuch", "-f", "x", "-o", "y")]
    [DataRow("-n", "label", "a,a")]
    [DataRow("-n", "rename", "a")]
    [DataRow("-n", "--files", "nosuch", "cat", DisplayName = "file of names that is not there")]
    [DataRow("-n", "seqgen", "--step", "0")]
    [DataRow("-n", "put", "$x=", DisplayName = "DSL parse error")]
    [DataRow("-n", "put", "$x = \"abc", DisplayName = "DSL lexer error")]
    [DataRow("-n", "put", "-f", "nosuch.mlr", DisplayName = "DSL file that is not there")]
    [DataRow("-n", "put", "strlen(1,2)", DisplayName = "wrong argument count")]
    [DataRow("-n", "put", "begin{@x=nosuchf(1)}", DisplayName = "unknown function, which stays text")]
    [DataRow("-n", "put", "func f(a){return 1} func f(a){return 1}")]
    [DataRow("-n", "put", "break")]
    [DataRow("--icsv", "--ifs", ";;", "cat", "in.csv", DisplayName = "error while records are read, which stays text")]
    [DataRow("cat", "nosuch.csv", DisplayName = "missing input file, which stays text")]
    [DataRow("-n", "join", "-f", "nosuch.csv", "-j", "a", DisplayName = "missing left file, which stays text")]
    [DataRow("-n", "-o", "nosuch", "cat", DisplayName = "unknown output format, which stays text")]
    [DataRow("-n", "-i", "nosuch", "cat")]
    [DataRow("-n", "--io", "nosuch", "cat")]
    [DataRow("-n", "--ifs")]
    [DataRow("-n", "--nr-progress-mod", "x", "cat")]
    [DataRow("-n", "--mfrom", "in.csv", "cat")]
    [DataRow("-n", "-I", "cat")]
    [DataRow("-n", "cat", "then")]
    [DataRow("-n", "--norc", "--profile", "x", "cat")]
    [DataRow("-n", "--ofmt", "%s%s", "cat", DisplayName = "unusable --ofmt, after its line on stdout")]
    [DataRow("-n", "--tz", "nosuch", "cat")]
    [DataRow("--version", DisplayName = "information flag, which has no error")]
    public async Task Run_ErrorsJsonFlag_WritesWhatMlrWrites(params string[] arguments) =>
        await MillerComparer.AssertMatchesAsync(this.TestContext, ["--errors-json", .. arguments]);

    [TestMethod]
    [DataRow("-n", "nosuch", "then", "cat", "--errors-json", DisplayName = "after the bad verb")]
    [DataRow("--nosuch", "--errors-json", DisplayName = "after a bad flag")]
    public async Task Run_ErrorsJsonFlagAfterTheError_CountsAsMlr(params string[] arguments) =>
        await MillerComparer.AssertMatchesAsync(this.TestContext, arguments);

    [TestMethod]
    [DataRow("1")]
    [DataRow("true")]
    [DataRow("True")]
    [DataRow("TRUE")]
    [DataRow("yes")]
    [DataRow("Yes")]
    [DataRow("YES")]
    [DataRow("on")]
    [DataRow("0")]
    [DataRow("")]
    public async Task Run_ErrorsJsonVariable_CountsTheValuesMlrCounts(string value) =>
        await MillerComparer.AssertMatchesInEnvironmentAsync(
            this.TestContext, new Dictionary<string, string?> { ["MLR_ERRORS_JSON"] = value }, "-n", "nosuch");
}

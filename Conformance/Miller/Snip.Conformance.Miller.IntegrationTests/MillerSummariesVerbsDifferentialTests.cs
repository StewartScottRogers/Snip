using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>Compares <c>summary</c> and <c>describe</c> with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerSummariesVerbsDifferentialTests
{
    // Ints, a float column with an int in it, text, empty values, mixed types, and columns some records lack.
    private const string Table =
        "i=3,f=0.5,t=pan,e=,m=1\n" +
        "i=1,f=1.25,t=eks,e=5,m=x\n" +
        "i=4,f=-3,t=pan,e=,late=7\n" +
        "i=10,f=2e2,t=wye,e=7,m=0x1F\n" +
        "i=5,f=0.5,t=zee,e=,m=2.50,late=007\n";

    private const string NestedJson =
        "{\"a\":3,\"b\":\"x\",\"n\":null}\n" +
        "{\"a\":16,\"m\":{\"q\":1}}\n" +
        "{\"a\":\"\",\"b\":true,\"m\":{\"q\":1},\"arr\":[1,{\"z\":2}]}\n" +
        "{\"a\":4.10,\"b\":\"y\",\"c\":7,\"arr\":[]}\n" +
        "{\"a\":4.1,\"m\":5,\"b\":\"true\"}\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("summary", "--help")]
    [DataRow("summary", "-h")]
    [DataRow("help", "verb", "summary")]
    [DataRow("describe", "--help")]
    [DataRow("describe", "-h")]
    [DataRow("help", "verb", "describe")]
    [DataRow("summary")]
    [DataRow("summary", "--transpose")]
    [DataRow("describe")]
    public async Task Run_WithoutInput_MatchesMlr(params string[] arguments) => await this.AssertSucceedsAsync(string.Empty, arguments);

    [TestMethod]
    [DataRow("summary")]
    [DataRow("summary", "--transpose")]
    [DataRow("summary", "--all")]
    [DataRow("summary", "--all", "--transpose")]
    [DataRow("--opprint", "summary")]
    [DataRow("--opprint", "summary", "--all", "--transpose")]
    [DataRow("--ojson", "summary", "--all")]
    [DataRow("--oxtab", "summary", "--all")]
    [DataRow("--ocsv", "summary", "--all")]
    [DataRow("-O", "summary", "--all")]
    [DataRow("summary", "-a", "")]
    [DataRow("summary", "-a", "", "--transpose")]
    [DataRow("summary", "-a", "uof,mean,mean,count")]
    [DataRow("summary", "-x", "")]
    [DataRow("summary", "-x", "mean,p25,field_type")]
    [DataRow("summary", "-x", "mean,p25,field_type", "--transpose")]
    [DataRow("summary", "--all", "-a", "mean")]
    [DataRow("summary", "-a", "mean", "-x", "mean")]
    [DataRow("summary", "then", "put", "$n=NR.\":\".FILENAME.\":\".typeof($mean)")]
    [DataRow("rename", "i,field_name", "then", "summary", "--transpose")]
    public async Task Summary_OfATable_MatchesMlr(params string[] arguments) => await this.AssertSucceedsAsync(Table, arguments);

    [TestMethod]
    [DataRow("field_type")]
    [DataRow("count")]
    [DataRow("null_count")]
    [DataRow("distinct_count")]
    [DataRow("mode")]
    [DataRow("sum")]
    [DataRow("mean")]
    [DataRow("stddev")]
    [DataRow("var")]
    [DataRow("skewness")]
    [DataRow("minlen")]
    [DataRow("maxlen")]
    [DataRow("min")]
    [DataRow("p25")]
    [DataRow("median")]
    [DataRow("p75")]
    [DataRow("max")]
    [DataRow("iqr")]
    [DataRow("lof")]
    [DataRow("lif")]
    [DataRow("uif")]
    [DataRow("uof")]
    public async Task Summary_OfOneSummarizer_MatchesMlr(string summarizer)
    {
        await this.AssertSucceedsAsync(Table, "summary", "-a", summarizer);
        await this.AssertSucceedsAsync(Table, "summary", "-x", summarizer);
        await this.AssertSucceedsAsync(Table, "summary", "-a", summarizer, "--transpose");
    }

    [TestMethod]
    [DataRow("--ojson", "describe")]
    [DataRow("--ojson", "describe", "-n", "4")]
    [DataRow("--ojson", "describe", "-n", "3")]
    [DataRow("--ojson", "describe", "--max-values", "0")]
    [DataRow("--ocsvlite", "describe")]
    [DataRow("--ocsvlite", "describe", "-n", "3")]
    [DataRow("--ocsv", "cut", "-f", "i", "then", "describe")]
    [DataRow("--ocsv", "cut", "-f", "i", "then", "describe", "-n", "4")]
    [DataRow("--oxtab", "--flatsep", ":", "describe")]
    [DataRow("--ojson", "describe", "then", "put", "$k=typeof($types).typeof($values).NR")]
    public async Task Describe_OfATable_MatchesMlr(params string[] arguments) => await this.AssertSucceedsAsync(Table, arguments);

    [TestMethod]
    [DataRow("describe")]
    [DataRow("describe", "then", "unsparsify")]
    public async Task Describe_ToCsvWithTypesThatDiffer_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, Table, ["--ocsv", .. arguments])).ExitCode);

    [TestMethod]
    [DataRow("--ijsonl", "--ojson", "summary", "--all")]
    [DataRow("--ijsonl", "--ojson", "summary", "--all", "--transpose")]
    [DataRow("--ijsonl", "--oxtab", "summary", "--all")]
    [DataRow("--ijsonl", "--ojson", "describe")]
    [DataRow("--ijsonl", "--oxtab", "describe")]
    public async Task Run_OnNestedJson_MatchesMlr(params string[] arguments) => await this.AssertSucceedsAsync(NestedJson, arguments);

    [TestMethod]
    [DataRow("summary", "-a", "nosuch")]
    [DataRow("summary", "-a", "mean,,")]
    [DataRow("summary", "-x", "nosuch")]
    [DataRow("summary", "-a")]
    [DataRow("summary", "-x")]
    [DataRow("summary", "-q")]
    [DataRow("describe", "-n", "x")]
    [DataRow("describe", "-n", "1.5")]
    [DataRow("describe", "-n", "-1")]
    [DataRow("describe", "--max-values", "-1")]
    [DataRow("describe", "-q")]
    public async Task Run_BadFlag_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(this.TestContext, arguments)).ExitCode);

    /// <summary>mlr panics here: all but its goroutine trace, whose addresses differ on every run (ADR-0124), is compared.</summary>
    [TestMethod]
    [DataRow("-n")]
    [DataRow("--max-values")]
    public async Task Describe_MissingMaximumValues_MatchesMlrsPanicLineAndExitCode(string flag)
    {
        string? mlrPath = UpstreamEnvironment.Find("Miller", Environment.GetEnvironmentVariable);
        if (mlrPath is null)
        {
            Assert.Inconclusive($"The pinned mlr is not installed: set {UpstreamEnvironment.VariableName("Miller")} with Set-DifferentialEnvironment.ps1.");
        }

        string snipPath = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-miller-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), mlrPath, snipPath)
                .RunAsync(new DifferentialCase(["data"], ["describe", flag]), new FixtureTreeBuilder(), Path.Combine(temporary.FullName, "fixture"), this.TestContext.CancellationToken);

            Assert.AreEqual(2, outcome.Upstream.ExitCode);
            Assert.AreEqual(outcome.Upstream.ExitCode, outcome.Snip.ExitCode);
            Assert.IsTrue(outcome.Upstream.StandardOutput.Span.SequenceEqual(outcome.Snip.StandardOutput.Span));
            Assert.AreEqual(FirstLine(outcome.Upstream), Encoding.UTF8.GetString(outcome.Snip.StandardError.Span));
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static string FirstLine(ProcessResult result)
    {
        string text = Encoding.UTF8.GetString(result.StandardError.Span);
        return text[..(text.IndexOf('\n', StringComparison.Ordinal) + 1)];
    }

    private async Task AssertSucceedsAsync(string standardInput, params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, standardInput, arguments)).ExitCode);
}

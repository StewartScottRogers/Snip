namespace Snip.Conformance.Miller;

/// <summary>
/// Compares what <c>snip data</c> and the pinned mlr 6.24.0 keep of JSON and YAML input that ends in an error: the whole batches before it, while the records of
/// the batch in hand are lost but counted (ADR-0455).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerJsonInputErrorDifferentialTests
{
    private const string EndNumbers = "$n=NR.\":\".FNR;end{print NR.\":\".FNR.\":\".FILENAME}";

    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("bad.json", "{\"a\":1}\n{\"a\":2}\n{\"a\":")
        .AddFile("list.json", "[{\"a\":1},{\"a\":2},3,{\"a\":4}]\n")
        .AddFile("number.json", "{\"a\":1}\n{\"a\":2}\n7\n{\"a\":4}\n")
        .AddFile("many.json", string.Concat(Enumerable.Range(1, 1408).Select(number => $"{{\"a\":{number}}}\n")) + "{\"a\":")
        .AddFile("bad.yaml", "a: 1\n---\na: 2\n---\n3\n")
        .AddFile("good.json", "{\"a\":9}\n")
        .AddFile("right.csv", "a,c\n1,x\n4,y\n")
        .AddFile("one-right.csv", "a,c\n4,y\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--ijson", "bad.json")]
    [DataRow("--ijson", "list.json")]
    [DataRow("--ijson", "number.json")]
    [DataRow("--ijson", "many.json")]
    [DataRow("--ijsonl", "bad.json")]
    [DataRow("--ijsonl", "list.json")]
    [DataRow("--ijsonl", "number.json")]
    [DataRow("--ijsonl", "many.json")]
    [DataRow("--iyaml", "bad.yaml")]
    public async Task Data_InputEndsInAnError_MatchesMlr(string format, string file)
    {
        foreach (string batchSize in new[] { "500", "1", "2" })
        {
            string[] flags = [format, "--records-per-batch", batchSize];
            await this.CompareAsync([.. flags, "--ojsonl", "cat", file]);
            await this.CompareAsync([.. flags, "--ojson", "cat", file]);
            await this.CompareAsync([.. flags, "--ojsonl", "put", EndNumbers, file, "good.json"]);
            await this.CompareAsync([.. flags, "--ojsonl", "put", "-q", "@c+=1;end{emit @c}", file]);
        }
    }

    /// <summary>
    /// <c>join -s</c> reads a main input of one record: with more, mlr 6.24.0 itself differs from run to run in how many it counts in <c>NR</c> before the left
    /// file's error ends it (BL-984).
    /// </summary>
    [TestMethod]
    [DataRow("join", "--np", "--ul", "--ur", "-i", "json", "-j", "a", "-f", "bad.json", "then", "put", "end{print NR}", "right.csv")]
    [DataRow("join", "-s", "--np", "--ul", "--ur", "-i", "json", "-j", "a", "-f", "bad.json", "then", "put", "end{print NR}", "one-right.csv")]
    public Task Data_JoinsLeftFileEndsInAnError_MatchesMlr(params string[] arguments) => this.CompareAsync(["--icsv", "--ojsonl", .. arguments]);

    private Task CompareAsync(string[] arguments) => MillerComparer.AssertMatchesOnFilesAsync(TestContext, Files, [], arguments);
}

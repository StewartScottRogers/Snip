using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares what <c>snip data</c> and the pinned mlr 6.24.0 keep of an input with rows of the wrong length: the rest of the batch is lost and the next batch is read
/// (ADR-0455). Good rows follow the last wrong one wherever there are several, because mlr may end before it has taken the last of several errors at the very end.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerRowLengthErrorDifferentialTests
{
    private const string EndNumbers = "$n=NR.\":\".FNR;end{print NR.\":\".FNR.\":\".FILENAME}";

    private static readonly string[] BatchSizes = ["500", "1"];

    private static readonly FixtureTreeBuilder Files = CreateFiles();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--icsv", "csv")]
    [DataRow("--icsvlite", "csv")]
    [DataRow("--itsv", "tsv")]
    [DataRow("--ipprint", "pprint")]
    [DataRow("--imd", "md")]
    [DataRow("--ipprint --barred-input", "md")]
    public async Task Data_WrongRowInOneBatchOrSeveral_MatchesMlr(string format, string extension)
    {
        foreach (string place in new[] { "first", "middle", "last", "many" })
        {
            foreach (string batchSize in BatchSizes)
            {
                await this.CompareAsync([.. format.Split(' '), "--ojsonl", "--records-per-batch", batchSize, "cat", $"{place}.{extension}"]);
            }
        }
    }

    [TestMethod]
    [DataRow("--icsv")]
    [DataRow("--icsvlite")]
    public async Task Data_WrongRowsAmongComments_MatchesMlr(string format)
    {
        foreach (string batchSize in new[] { "1", "2", "3", "4", "5", "6", "500" })
        {
            await this.CompareAsync([format, "--ojsonl", "--records-per-batch", batchSize, "--pass-comments", "cat", "comments.csv"]);
            await this.CompareAsync([format, "--ojsonl", "--records-per-batch", batchSize, "--skip-comments", "cat", "comments.csv"]);
        }
    }

    [TestMethod]
    [DataRow("--icsv", "--ojsonl", "put", EndNumbers, "many.csv", "first.csv")]
    [DataRow("--icsv", "--ojson", "tac", "many.csv")]
    [DataRow("--icsv", "--ojsonl", "--implicit-csv-header", "cat", "many.csv")]
    [DataRow("--icsv", "--ojsonl", "skip-trivial-records", "many.csv")]
    [DataRow("--icsv", "--ojsonl", "cat", "nosuch.csv", "first.csv")]
    [DataRow("--icsv", "--ojsonl", "cat", "first.csv", "nosuch.csv")]
    [DataRow("--icsv", "--ojsonl", "join", "-j", "a", "-f", "right.csv", "then", "put", EndNumbers, "many.csv")]
    public async Task Data_VerbsAndFilesAroundTheError_MatchesMlr(params string[] arguments)
    {
        foreach (string batchSize in BatchSizes)
        {
            await this.CompareAsync(["--records-per-batch", batchSize, .. arguments]);
        }
    }

    /// <summary>mlr reads the left file a record at a time and stops at its first error, whatever the size of a batch.</summary>
    [TestMethod]
    [DataRow("join", "--np", "--ul", "--ur", "-j", "a", "-f", "left.csv", "then", "put", "end{print NR}", "right.csv")]
    [DataRow("join", "-s", "--np", "--ul", "--ur", "-j", "a", "-f", "left.csv", "then", "put", "end{print NR}", "right.csv")]
    public async Task Data_JoinsLeftFileWithSeveralWrongRows_MatchesMlr(params string[] arguments)
    {
        foreach (string batchSize in BatchSizes)
        {
            await this.CompareAsync(["--icsv", "--ojsonl", "--records-per-batch", batchSize, .. arguments]);
        }
    }

    /// <summary>
    /// An empty line that is lost starts no new header, and lost lines have no numbers. A file of good rows follows, because mlr may end before it has
    /// taken the last error and then names an earlier line: on Linux it did so in up to 105 runs of 500 without that file.
    /// </summary>
    [TestMethod]
    [DataRow("2")]
    [DataRow("3")]
    [DataRow("4")]
    public Task Data_EmptyLineAfterTheWrongRow_MatchesMlr(string batchSize) =>
        this.CompareAsync(["--icsvlite", "--ojsonl", "--records-per-batch", batchSize, "cat", "blocks.csv", "good.csv"]);

    [TestMethod]
    public Task Data_QuoteThatDoesNotParse_MatchesMlr() => this.CompareAsync(["--icsv", "--ojsonl", "cat", "quote.csv", "right.csv"]);

    /// <summary>
    /// mlr splits a whole batch into rows first, so the wrong length is the later of two errors in one batch and nearly always the one reported. A run of
    /// mlr that reports the quote instead is repeated (ADR-0585).
    /// </summary>
    [TestMethod]
    public async Task Data_WrongRowThenQuoteInOneBatch_ReportsTheWrongRowAsMlrNearlyAlwaysDoes()
    {
        ProcessResult result = await MillerComparer.AssertMatchesRepeatingOtherMlrAnswersAsync(
            TestContext,
            Files,
            string.Empty,
            mlr => MillerComparer.IsFailure(
                mlr, "{\"a\": 1, \"c\": \"x\"}\n{\"a\": 4, \"c\": \"y\"}\n", "mlr: parse error on line 4, column 3: extraneous or missing \" in quoted-field\n"),
            "--icsv", "--ojsonl", "cat", "wrongthenquote.csv", "right.csv");

        Assert.AreEqual(
            "mlr: CSV header/data length mismatch 2 != 1 at filename wrongthenquote.csv row 2\n",
            Encoding.UTF8.GetString(result.StandardError.Span));
    }

    private static FixtureTreeBuilder CreateFiles()
    {
        FixtureTreeBuilder files = new FixtureTreeBuilder()
            .AddFile("comments.csv", "a,b\n#c1\n#c2\n1,2\n3\n4,5\n#c3\n6,7\n8,9\n")
            .AddFile("left.csv", "a,b\n1,2\n3\n4,5,6\n4,5\n")
            .AddFile("right.csv", "a,c\n1,x\n4,y\n")
            .AddFile("blocks.csv", "a,b\n1\n\nc\n3\n4,5\n6,7\n")
            .AddFile("good.csv", "d\n" + string.Concat(Enumerable.Repeat("8\n", 2500)))
            .AddFile("quote.csv", "a,b\n2,3\n\"x\"y,4\n5,6\n")
            .AddFile("wrongthenquote.csv", "a,b\n1\n2,3\n\"x\"y,4\n5,6\n");
        foreach ((string place, int[] wrong) in new[] { ("first", new[] { 3 }), ("middle", [1200]), ("last", [2495]), ("many", [3, 4, 700, 1200, 1201]) })
        {
            files.AddFile(place + ".csv", Rows("a,b\n", wrong, ",", string.Empty, string.Empty));
            files.AddFile(place + ".tsv", Rows("a\tb\n", wrong, "\t", string.Empty, string.Empty));
            files.AddFile(place + ".pprint", Rows("a b\n", wrong, " ", string.Empty, string.Empty));
            files.AddFile(place + ".md", Rows("| a | b |\n| --- | --- |\n", wrong, " | ", "| ", " |"));
        }

        return files;
    }

    private static string Rows(string header, int[] wrong, string separator, string start, string end)
    {
        StringBuilder text = new(header);
        for (int row = 1; row <= 2500; row++)
        {
            string extra = wrong.Contains(row) ? separator + "x" : string.Empty;
            text.Append(start).Append(row).Append(separator).Append('y').Append(extra).Append(end).Append('\n');
        }

        return text.ToString();
    }

    private Task CompareAsync(string[] arguments) => MillerComparer.AssertMatchesOnFilesAsync(TestContext, Files, [], arguments);
}

using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares what <c>skip-trivial-records</c> does to the reading of CSV and TSV with the pinned mlr 6.24.0: which lines are passed over,
/// which stay the length mismatch error, the row that error names, and the record numbers. Also compares TSV's byte order mark, and its empty
/// lines under an implicit header.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerTrivialInputLinesDifferentialTests
{
    private const string ByteOrderMark = "\uFEFF";

    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("blank.csv", "a,b\n1,2\n\n3,4\n")
        .AddFile("whole.csv", "a,b\n5,6\n")
        .AddFile("bad.csv", "a,b\n\n1,2\n,,\n3,4,5\n6,7\n")
        .AddFile("blank.tsv", "a\tb\n1\t2\n\n\t\t\n3\t4\n")
        .AddFile("comments.csv", "#x\na,b\n1,2\n#,,\n\n#y\n3,4\n");

    private static readonly FixtureTreeBuilder TsvFiles = new FixtureTreeBuilder()
        .AddFile("mark.tsv", ByteOrderMark + "a\tb\n1\t2\n")
        .AddFile("plain.tsv", "a\tb\n5\t6\n")
        .AddFile("blocks.tsv", "a\tb\n\nx\ty\tz\n1\t2\t3\n\n");

    private static readonly string[] TsvTexts =
    [
        ByteOrderMark + "a\tb\n1\t2\n",
        ByteOrderMark + "a\tb\r\n1\t2\r\n",
        ByteOrderMark + ByteOrderMark + "a\tb\n1\t2\n",
        ByteOrderMark,
        ByteOrderMark + "\n",
        ByteOrderMark + "\na\tb\n1\t2\n",
        ByteOrderMark + "\r\n1\t2\r\n",
        ByteOrderMark + "#c\na\tb\n1\t2\n",
        "#c\n" + ByteOrderMark + "a\tb\n1\t2\n",
        "\n" + ByteOrderMark + "a\tb\n1\t2\n",
        "a\tb\n" + ByteOrderMark + "1\t2\n",
        "a\tb\n\nx\ty\tz\n",
        "a\tb\r\n\r\nx\ty\tz\r\n",
        "\n\na\tb\n\n\nx\ty\tz\n1\t2\t3\n\n",
        "a\tb\n\nx\ty\n1\t2\t3\n",
        "a\tb\n \nx\ty\tz\n",
        "a\tb\n#c\n1\t2\n\n#c\nx\n",
    ];

    private static readonly string[] Verb = ["skip-trivial-records", "then", "put", "$n=NR.\":\".FNR.\":\".FILENAME"];

    private static IEnumerable<object[]> TsvInputs => TsvTexts.Select(text => new object[] { text });

    private static IEnumerable<object[]> TsvInputsWithFlags =>
        from text in TsvTexts
        from flag in new[] { string.Empty, "--ragged", "--pass-comments", "--skip-comments" }
        select new object[] { text, flag };

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("a,b\n1,2\n\n3,4\n", 0)]
    [DataRow("a,b\n1,2\n\n\n\n", 0)]
    [DataRow("a,b\n1,2\n,,\n3,4\n", 0)]
    [DataRow("a,b,c\n1,2,3\n,\n4,5,6\n", 0)]
    [DataRow("a,b\n,\n1,2\n", 0)]
    [DataRow("a,b\n1,2\n\"\"\n\"\",\"\",\"\"\n3,4\n", 0)]
    [DataRow("a,b\r\n1,2\r\n\r\n,,\r\n3,4\r\n", 0)]
    [DataRow(ByteOrderMark + "a,b\n1,2\n\n3,4\n", 0)]
    [DataRow("a\n\n1\n", 0)]
    [DataRow("\n\n1\n", 0)]
    [DataRow("a,b\n1,2\n\n,", 0)]
    [DataRow("", 0)]
    [DataRow("\n", 0)]
    [DataRow("a,b\n1,2\n , , \n3,4\n", 1)]
    [DataRow("a,b\n1,2\n \n3,4\n", 1)]
    [DataRow("a,b\n1,2\n\"\",\"\",\" \"\n", 1)]
    [DataRow("a,b\n1,2\n\"\",\"\n\"\n", 0)]
    [DataRow("a,b\n1,2\n\"\n\"\n3,4\n", 1)]
    [DataRow("a,b\n1,2\n,,\u00A0\n", 1)]
    [DataRow("a,b\n1,2\n\n,,\n3\n4,5\n", 1)]
    [DataRow("a,b\n1,2\n\n3,4,5\n", 1)]
    [DataRow("\na,b\n1,2\n", 1)]
    [DataRow(",\n,,\n1,2\n", 0)]
    public async Task Read_Csv_MatchesMlr(string input, int expectedExitCode)
    {
        Assert.AreEqual(expectedExitCode, await this.ExitCodeAsync(input, ["--icsv", "--ojson", .. Verb]));
        Assert.AreEqual(expectedExitCode, await this.ExitCodeAsync(input, ["--icsv", "--ojson", "cat", "then", .. Verb]));
    }

    [TestMethod]
    [DataRow("a\tb\n1\t2\n\n3\t4\n", 0)]
    [DataRow("a\tb\n1\t2\n\t\t\n3\t4\n\n", 0)]
    [DataRow("a\tb\n\t\n1\t2\n", 0)]
    [DataRow("a\tb\r\n1\t2\r\n\r\n\t\t\r\n3\t4\r\n", 0)]
    [DataRow("\n\n\t\n", 0)]
    [DataRow("a\tb\n1\t2\n\"\"\n", 1)]
    [DataRow("a\tb\n1\t2\n\t\t \n", 1)]
    [DataRow("a\tb\n1\t2\n\\t\n", 1)]
    [DataRow("a\tb\n1\t2\n\n\t\t\n3\n", 1)]
    [DataRow("\na\tb\n1\t2\n", 1)]
    public async Task Read_Tsv_MatchesMlr(string input, int expectedExitCode)
    {
        Assert.AreEqual(expectedExitCode, await this.ExitCodeAsync(input, ["--itsv", "--ojson", .. Verb]));
        Assert.AreEqual(expectedExitCode, await this.ExitCodeAsync(input, ["--itsv", "--ojson", "cat", "then", .. Verb]));
    }

    /// <summary>Few comparisons a case: each starts two processes, and the whole suite runs at once.</summary>
    [TestMethod]
    [Timeout(120_000)]
    [DynamicData(nameof(TsvInputsWithFlags))]
    public async Task Read_TsvMarkOrEmptyLine_MatchesMlr(string input, string flag)
    {
        string[] flags = flag.Length == 0 ? [] : [flag];
        await this.ExitCodeAsync(input, ["--itsv", "--ojsonl", .. flags, "cat"]);
        await this.ExitCodeAsync(input, ["--itsv", "--ojsonl", "--implicit-csv-header", .. flags, "cut", "-f", "1", "then", "unsparsify", "--from-header"]);
    }

    [TestMethod]
    [Timeout(120_000)]
    [DynamicData(nameof(TsvInputs))]
    public async Task Read_TsvMarkOrEmptyLine_EndsWithTheHeaderMlrHas(string input) =>
        await this.ExitCodeAsync(input, ["--itsv", "--ojsonl", "--implicit-csv-header", "count", "then", "unsparsify", "--from-header"]);

    /// <summary>Bytes that only start like a mark, or are another encoding's, are data.</summary>
    [TestMethod]
    [DataRow(new byte[] { 0xEF, 0xBB })]
    [DataRow(new byte[] { 0xEF, 0xBB, (byte)'a', (byte)'\n', (byte)'1', (byte)'\n' })]
    [DataRow(new byte[] { 0xEF, 0xBB, 0xBE, (byte)'a', (byte)'\n', (byte)'1', (byte)'\n' })]
    [DataRow(new byte[] { 0xFF, 0xFE, (byte)'a', (byte)'\n', (byte)'1', (byte)'\n' })]
    public async Task Read_TsvStartingLikeAMark_MatchesMlr(byte[] input)
    {
        await MillerComparer.AssertMatchesOnFilesAsync(this.TestContext, TsvFiles, input, "--itsv", "--ojsonl", "cat");
        await MillerComparer.AssertMatchesOnFilesAsync(this.TestContext, TsvFiles, input, "--itsv", "--ojsonl", "--implicit-csv-header", "cat");
    }

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("cat", "plain.tsv", "mark.tsv", "blocks.tsv", "mark.tsv")]
    [DataRow("--implicit-csv-header", "--records-per-batch", "1", "put", "$n=NR.\":\".FNR.\":\".FILENAME", "mark.tsv", "blocks.tsv")]
    [DataRow("--prepipe", "cat", "cat", "mark.tsv")]
    [DataRow("join", "--np", "--ul", "-j", "a", "-f", "mark.tsv", "plain.tsv")]
    [DataRow("join", "-s", "--np", "--ul", "-j", "a", "-f", "mark.tsv", "plain.tsv")]
    [DataRow("join", "--np", "--ul", "-j", "1", "-f", "blocks.tsv", "then", "cut", "-f", "1", "then", "unsparsify", "--from-header", "mark.tsv")]
    public async Task Run_TsvFilesWithMarkOrEmptyLine_MatchMlr(params string[] arguments)
    {
        await MillerComparer.AssertMatchesOnFilesAsync(this.TestContext, TsvFiles, [], ["--itsv", "--ojsonl", .. arguments]);
        await MillerComparer.AssertMatchesOnFilesAsync(this.TestContext, TsvFiles, [], ["--itsv", "--ojsonl", "--implicit-csv-header", .. arguments]);
    }

    [TestMethod]
    [DataRow("--icsv", "--implicit-csv-header")]
    [DataRow("--icsv", "--allow-ragged-csv-input")]
    [DataRow("--icsv", "--implicit-csv-header", "--allow-ragged-csv-input")]
    [DataRow("--csv", "--headerless-csv-output")]
    [DataRow("--csv", "--quote-original")]
    [DataRow("--csv", "--quote-all")]
    [DataRow("--icsv", "--lazy-quotes")]
    [DataRow("--icsv", "--csv-trim-leading-space")]
    [DataRow("--icsv", "--ifs", ";")]
    [DataRow("--icsv", "--ifs", ";;")]
    [DataRow("--icsv", "--no-dedupe-field-names")]
    [DataRow("--icsvlite")]
    [DataRow("--icsvlite", "--allow-ragged-csv-input")]
    [DataRow("--icsvlite", "--ifs", ";;")]
    [DataRow("--c2p", "-S")]
    public async Task Read_CsvWithOtherFlags_MatchesMlr(params string[] flags)
    {
        await this.ExitCodeAsync("a,b\n1,2\n\n3,4\n", [.. flags, .. Verb]);
        await this.ExitCodeAsync("a,b\n1,2\n,,\n3,4\n", [.. flags, .. Verb]);
        await this.ExitCodeAsync("a,b\n1,2\n , , \n3,4\n", [.. flags, .. Verb]);
        await this.ExitCodeAsync("a;b\n1;2\n;;\n3;4\n", [.. flags, .. Verb]);
        await this.ExitCodeAsync("a;;b\n1;;2\n;;;;\n3;;4\n", [.. flags, .. Verb]);
    }

    [TestMethod]
    [DataRow("--implicit-csv-header")]
    [DataRow("--allow-ragged-csv-input")]
    [DataRow("--repifs")]
    public async Task Read_TsvWithOtherFlags_MatchesMlr(string flag) =>
        await this.ExitCodeAsync("a\tb\n1\t2\n\t\t\n3\t4\n", ["--itsv", "--ojson", flag, .. Verb]);

    [TestMethod]
    [DataRow(0, "--icsv", "skip-trivial-records", "then", "put", "$n=NR.\":\".FNR.\":\".FILENAME", "whole.csv", "blank.csv", "whole.csv")]
    [DataRow(1, "--icsv", "skip-trivial-records", "whole.csv", "bad.csv")]
    [DataRow(1, "--icsv", "cat", "blank.csv")]
    [DataRow(0, "--itsv", "head", "-n", "9", "then", "skip-trivial-records", "blank.tsv")]
    [DataRow(0, "--icsv", "nothing", "then", "skip-trivial-records", "blank.csv")]
    [DataRow(0, "--icsv", "--records-per-batch", "1", "skip-trivial-records", "blank.csv", "blank.csv")]
    [DataRow(0, "--icsv", "head", "-n", "1", "then", "skip-trivial-records", "blank.csv")]
    [DataRow(0, "--icsv", "skip-trivial-records", "then", "tac", "then", "skip-trivial-records", "blank.csv")]
    [DataRow(0, "-n", "--icsv", "skip-trivial-records", "blank.csv")]
    [DataRow(0, "--icsv", "--skip-comments", "skip-trivial-records", "comments.csv")]
    [DataRow(0, "--icsv", "--from", "blank.csv", "skip-trivial-records", "then", "tee", "out.txt")]
    [DataRow(0, "--icsv", "skip-trivial-records", "then", "join", "-j", "a", "-f", "blank.csv", "blank.csv")]
    [DataRow(0, "--icsv", "skip-trivial-records", "then", "join", "-s", "-j", "a", "-f", "blank.csv", "blank.csv")]
    [DataRow(0, "--icsv", "skip-trivial-records", "then", "join", "-i", "tsv", "-j", "a", "-f", "blank.tsv", "blank.csv")]
    [DataRow(1, "--icsv", "join", "-j", "a", "-f", "blank.csv", "then", "skip-trivial-records", "blank.csv")]
    [DataRow(0, "--icsv", "join", "-j", "a", "-f", "whole.csv", "--ul", "--ur", "then", "skip-trivial-records", "blank.csv")]
    [DataRow(1, "--icsv", "--skip-trivial-records", "cat", "blank.csv")]
    public async Task Run_Files_MatchMlr(int expectedExitCode, params string[] arguments) =>
        Assert.AreEqual(expectedExitCode, (await MillerComparer.AssertMatchesOnFilesAsync(TestContext, Files, [], arguments)).ExitCode);

    [TestMethod]
    public async Task Run_InPlace_RewritesTheFilesAsMlr() =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, Files, new ChildProcessRunner(), "-I", "--csv", "skip-trivial-records", "blank.csv", "whole.csv")).ExitCode);

    private async Task<int> ExitCodeAsync(string input, string[] arguments) =>
        (await MillerComparer.AssertMatchesOnFilesAsync(TestContext, Files, Encoding.UTF8.GetBytes(input), arguments)).ExitCode;
}

namespace Snip.Miller;

/// <summary>
/// Where the comments <c>--pass-comments</c> passes on come out, through <see cref="MillerCommand"/>; every expectation measured from the
/// pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class MillerPassedCommentOutputTests
{
    private const string InternalError = "Internal coding error detected at file record_reader_csv.go line 420\n";

    [TestMethod]
    [DataRow("--icsv", "a,b\n1,2\n#x\n3,4\n")]
    [DataRow("--icsvlite", "a,b\n1,2\n#x\n3,4\n")]
    [DataRow("--itsv", "a\tb\n1\t2\n#x\n3\t4\n")]
    [DataRow("--idkvp", "a=1,b=2\n#x\na=3,b=4\n")]
    [DataRow("--ixtab", "a 1\nb 2\n\n#x\na 3\nb 4\n")]
    public void Write_CommentBetweenRecords_StaysBetweenThem(string format, string input) =>
        Assert.AreEqual((0, "{\"a\": 1, \"b\": 2}\n#x\n{\"a\": 3, \"b\": 4}\n", string.Empty), RunOn(input, format, "--ojsonl", "cat"));

    [TestMethod]
    [DataRow(new[] { "--ojsonl", "tac" }, "#x\n{\"a\": 3, \"b\": 4}\n{\"a\": 1, \"b\": 2}\n", DisplayName = "tac")]
    [DataRow(new[] { "--opprint", "cat" }, "#x\na b\n1 2\n3 4\n", DisplayName = "PPRINT output")]
    [DataRow(new[] { "--ojson", "cat" }, "[\n{\n  \"a\": 1,\n  \"b\": 2\n}#x\n,\n{\n  \"a\": 3,\n  \"b\": 4\n}\n]\n", DisplayName = "JSON output")]
    [DataRow(new[] { "--ojson", "put", "-q", "print NR" }, "1\n#x\n2\n", DisplayName = "print")]
    [DataRow(new[] { "--ojsonl", "nothing", "then", "put", "end{print \"e\"}" }, "#x\ne\n", DisplayName = "nothing")]
    [DataRow(new[] { "--ojsonl", "head", "-n", "1" }, "{\"a\": 1, \"b\": 2}\n#x\n", DisplayName = "head")]
    [DataRow(new[] { "--ojsonl", "cat", "then", "seqgen", "--stop", "2" }, "{\"i\": 1}\n{\"i\": 2}\n", DisplayName = "seqgen takes no input")]
    [DataRow(new[] { "--ojsonl", "-n", "cat" }, "", DisplayName = "no input")]
    public void Write_CsvComment_PassesTheVerbsAndTheWriter(string[] arguments, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), RunOn("a,b\n1,2\n#x\n3,4\n", ["--icsv", .. arguments]));

    [TestMethod]
    [DataRow("500", "#x\n#y\n{\"a\": 1}\n{\"a\": 3}\n#x\n#y\n{\"a\": 1}\n{\"a\": 3}\n", DisplayName = "one batch a file")]
    [DataRow("2", "#x\n{\"a\": 1}\n{\"a\": 3}\n#y\n#x\n{\"a\": 1}\n{\"a\": 3}\n#y\n", DisplayName = "batches of two")]
    [DataRow("1", "{\"a\": 1}\n#x\n{\"a\": 3}\n#y\n{\"a\": 1}\n#x\n{\"a\": 3}\n#y\n", DisplayName = "batches of one")]
    public void Write_JsonComment_ComesBeforeTheRecordsOfItsBatch(string batchSize, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["c.json"] = "{\"a\":1}\n#x\n{\"a\":3}\n#y\n";

        Assert.AreEqual(
            (0, expected, string.Empty),
            FakeMillerSystem.RunWith(system, string.Empty, "--pass-comments", "--ijson", "--ojsonl", "--records-per-batch", batchSize, "cat", "c.json", "c.json"));
        Assert.AreEqual(
            (0, expected, string.Empty),
            FakeMillerSystem.RunWith(system, string.Empty, "--pass-comments", "--ijsonl", "--ojsonl", "--records-per-batch", batchSize, "cat", "c.json", "c.json"));
    }

    [TestMethod]
    public void Write_JsonThatEndsInAnError_LosesTheRecordsOfItsBatchButNotTheComments() =>
        Assert.AreEqual((1, "#x\n", "mlr: JSON parser: unexpected premature EOF\n"), RunOn("{\"a\":1}\n#x\n{\"a\":", "--ijson", "--ojsonl", "cat"));

    [TestMethod]
    [DataRow(new[] { "cat" }, DisplayName = "cat")]
    [DataRow(new[] { "put", "-q", "print NR" }, DisplayName = "print")]
    public void Write_CsvCommentWithMoreThanOneField_LosesTheBatchAndReadsNoFurther(string[] verb)
    {
        FakeMillerSystem system = new();
        system.Files.Files["lead.csv"] = "a,b\n1,2\n   #x,y\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(
            system, string.Empty, ["--pass-comments", "--icsv", "--ojsonl", "--csv-trim-leading-space", .. verb, "lead.csv", "in.csv"]);

        Assert.AreEqual((1, string.Empty, InternalError), (exitCode, output, error));
    }

    [TestMethod]
    public void Write_CommentOfJoinsLeftFile_IsDropped()
    {
        FakeMillerSystem system = new();
        system.Files.Files["left.csv"] = "#l\na,c\n1,5\n#m\n";

        Assert.AreEqual(
            (0, "#x\n{\"a\": 1, \"c\": 5, \"b\": 2}\n", string.Empty),
            FakeMillerSystem.RunWith(system, "#x\na,b\n1,2\n", "--pass-comments", "--icsv", "--ojsonl", "join", "-j", "a", "-f", "left.csv"));
    }

    [TestMethod]
    public void Write_JoinsLeftFileFails_KeepsWhatCameBefore()
    {
        (int exitCode, string output, string error) = RunOn(
            "#c0\na,b\n1,2\n#c1\n3,4\n", "--icsv", "--ojsonl", "put", "print \"p\"", "then", "join", "-j", "a", "-f", "nosuch", "then", "put", "end{print \"e\"}");

        Assert.AreEqual((1, "#c0\np\ne\n", "mlr: open nosuch: The system cannot find the file specified.\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Write_JoinsLeftFileHasACommentWithMoreThanOneField_LosesTheOutput()
    {
        FakeMillerSystem system = new();
        system.Files.Files["lead.csv"] = "a,b\n1,2\n   #x,y\n";

        Assert.AreEqual(
            (1, string.Empty, InternalError),
            FakeMillerSystem.RunWith(
                system, string.Empty, "--icsv", "--ojsonl", "--csv-trim-leading-space", "join", "--pass-comments", "-j", "a", "-f", "lead.csv", "then", "put", "end{print \"e\"}", "in.csv"));
    }

    /// <summary>The <c>tee</c> has the rest of the batch read although a later verb has failed; the comments in it are dropped with its records.</summary>
    [TestMethod]
    public void Write_AfterALaterVerbFailed_IsDropped()
    {
        FakeMillerSystem system = new();
        system.Files.Files["left.csv"] = "a,b\n1\n";

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(
            system, "#c0\na,b\n1,2\n#c1\n3,4\n", "--pass-comments", "--icsv", "--ojsonl", "tee", "copy.csv", "then", "join", "-j", "a", "-f", "left.csv");

        Assert.AreEqual((1, "#c0\n"), (exitCode, output));
    }

    [TestMethod]
    public void Write_MoreCommentsThanMayBeHeld_AreWrittenBeforeTheInputEnds()
    {
        using StringWriter written = new();
        using StringWriter error = new();
        MillerOutput output = new(written, error);
        using MillerPassedCommentOutput comments = new(output, new MillerChain([], new NoRecords()));

        comments.Write(new string('#', MillerOutput.LargestHeldLength));
        comments.Write((string?)null);
        comments.Write('\n');

        Assert.AreEqual(MillerOutput.LargestHeldLength, written.GetStringBuilder().Length);
        Assert.AreEqual("\n", output.Held.ToString());
        Assert.AreEqual("utf-8", comments.Encoding.WebName);
    }

    private static (int ExitCode, string Output, string Error) RunOn(string input, params string[] arguments) =>
        FakeMillerSystem.RunWith(new FakeMillerSystem(), input, ["--pass-comments", .. arguments]);

    private sealed class NoRecords : Snip.Miller.Records.IRecordSink
    {
        public void Emit(Snip.Miller.Records.MillerMap record) => throw new InvalidOperationException("No record was expected.");
    }
}

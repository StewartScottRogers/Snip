using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// Whole runs of join, each measured with mlr 6.24.0 on the same fixture:
/// <c>mlr join FLAGS -j id -f left.dkvp right.dkvp</c>, where both files are unsorted.
/// </summary>
[TestClass]
public sealed class JoinVerbTests
{
    private static readonly string[] Left = ["id=3,lv=c", "id=1,lv=a", "noid=9", "id=2,lv=b", "id=1,lv=a2", "id=5,lv=e"];

    private static readonly string[] Right = ["id=1,rv=x", "id=4,rv=y", "id=2,rv=z", "noid=8", "id=1,rv=w"];

    private static string[] RunOnFixture(params string[] flags) => JoinRun.Run([.. flags, "-j", "id", "-f", "left.dkvp"], Left, Right);

    [TestMethod]
    public void Run_Paired_MatchesMlr()
    {
        string[] output = RunOnFixture();

        CollectionAssert.AreEqual(new[] { "id=1,lv=a,rv=x", "id=1,lv=a2,rv=x", "id=2,lv=b,rv=z", "id=1,lv=a,rv=w", "id=1,lv=a2,rv=w" }, output);
    }

    [TestMethod]
    public void Run_NoPairsUnpairedLeft_MatchesMlr()
    {
        string[] output = RunOnFixture("--np", "--ul");

        CollectionAssert.AreEqual(new[] { "id=3,lv=c", "id=5,lv=e", "noid=9" }, output);
    }

    [TestMethod]
    public void Run_NoPairsUnpairedRight_MatchesMlr()
    {
        string[] output = RunOnFixture("--np", "--ur");

        CollectionAssert.AreEqual(new[] { "id=4,rv=y", "noid=8" }, output);
    }

    [TestMethod]
    public void Run_PairedAndBothUnpaired_MatchesMlr()
    {
        string[] output = RunOnFixture("--ul", "--ur");

        CollectionAssert.AreEqual(
            new[] { "id=1,lv=a,rv=x", "id=1,lv=a2,rv=x", "id=4,rv=y", "id=2,lv=b,rv=z", "noid=8", "id=1,lv=a,rv=w", "id=1,lv=a2,rv=w", "id=3,lv=c", "id=5,lv=e", "noid=9" },
            output);
    }

    [TestMethod]
    public void Run_SortedOnUnsortedInput_PairsNothingAsMlrDoes()
    {
        string[] output = RunOnFixture("-s");

        Assert.IsEmpty(output);
    }

    [TestMethod]
    public void Run_SortedNoPairsUnpairedLeftOnUnsortedInput_MatchesMlr()
    {
        string[] output = RunOnFixture("-s", "--np", "--ul");

        CollectionAssert.AreEqual(new[] { "id=3,lv=c", "id=1,lv=a", "noid=9", "id=2,lv=b", "id=1,lv=a2", "id=5,lv=e" }, output);
    }

    [TestMethod]
    public void Run_SortedNoPairsUnpairedRightOnUnsortedInput_MatchesMlr()
    {
        string[] output = RunOnFixture("-s", "--np", "--ur");

        CollectionAssert.AreEqual(new[] { "id=1,rv=x", "id=4,rv=y", "id=2,rv=z", "noid=8", "id=1,rv=w" }, output);
    }

    [TestMethod]
    public void Run_SortedBothUnpairedOnUnsortedInput_MatchesMlr()
    {
        string[] output = RunOnFixture("--sorted-input", "--ul", "--ur");

        CollectionAssert.AreEqual(
            new[] { "id=1,rv=x", "id=3,lv=c", "id=1,lv=a", "noid=9", "id=2,lv=b", "id=1,lv=a2", "id=4,rv=y", "id=2,rv=z", "noid=8", "id=1,rv=w", "id=5,lv=e" },
            output);
    }

    [TestMethod]
    public void Run_UnsortedAfterSorted_LastFlagWins()
    {
        string[] output = RunOnFixture("-s", "-u");

        Assert.HasCount(5, output);
    }

    [TestMethod]
    public void Parse_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JoinVerb.Parse(null!, 0, new FakeLeftFileFormat()));
        Assert.ThrowsExactly<ArgumentNullException>(() => JoinVerb.Parse(["join"], 0, null!));
    }

    [TestMethod]
    public void CreateTransformer_NullArguments_Throws()
    {
        JoinOptions options = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => JoinVerb.CreateTransformer(null!, new FakeLeftRecordSource()));
        Assert.ThrowsExactly<ArgumentNullException>(() => JoinVerb.CreateTransformer(options, null!));
    }

    [TestMethod]
    public void CreateTransformer_ByMode_GivesUnsortedOrSortedJoin()
    {
        JoinOptions unsorted = new();
        JoinOptions sorted = new() { AllowUnsortedInput = false };

        Assert.IsInstanceOfType<UnsortedJoinTransformer>(JoinVerb.CreateTransformer(unsorted, new FakeLeftRecordSource()));
        Assert.IsInstanceOfType<SortedJoinTransformer>(JoinVerb.CreateTransformer(sorted, new FakeLeftRecordSource()));
    }

    [TestMethod]
    public void Name_IsJoin()
    {
        Assert.AreEqual("join", JoinVerb.Name);
    }

    [TestMethod]
    public void CreateTransformer_LeftFileAndFlags_ReachTheRecordSource()
    {
        JoinParse parse = JoinVerb.Parse(["join", "-i", "csv", "-f", "left.csv", "-j", "id"], 0, new FakeLeftFileFormat());
        FakeLeftRecordSource source = new("id=1");
        IRecordTransformer transformer = JoinVerb.CreateTransformer(parse.Options!, source);

        transformer.EndOfStream(new RecordContext { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 }, new RecordListSink());

        Assert.HasCount(1, source.Requests);
        Assert.AreEqual("left.csv", source.Requests[0].FileName);
        CollectionAssert.AreEqual(new[] { "-i", "csv" }, source.Requests[0].FormatFlags.ToArray());
    }

    // Measured: mlr 6.24.0 with then put -q 'print NR.":".FNR.":".FILENAME.":".FILENUM'.
    [TestMethod]
    public void Run_PairedAndBothUnpaired_GivesUnpairedLeftRecordsTheirPlaceInTheLeftFile()
    {
        string[] contexts = JoinRun.Contexts(["--ul", "--ur", "-j", "id", "-f", "left.dkvp"], Left, Right);

        CollectionAssert.AreEqual(
            new[]
            {
                "1:1:right.dkvp:1", "1:1:right.dkvp:1", "2:2:right.dkvp:1", "3:3:right.dkvp:1", "4:4:right.dkvp:1", "5:5:right.dkvp:1",
                "5:5:right.dkvp:1", "1:1:left.dkvp:2", "6:6:left.dkvp:2", "3:3:left.dkvp:2",
            },
            contexts);
    }

    // Measured with CSV files: then unsparsify --from-header fills an unpaired left record from the left file's header, and any other from the right one's.
    [TestMethod]
    [DataRow(new string[0], "id,rv|id,rv|id,lv", DisplayName = "unsorted")]
    [DataRow(new[] { "-s" }, "id,lv|id,rv|id,rv", DisplayName = "sorted")]
    public void Run_UnpairedLeftRecord_ComesOutWithTheLeftFilesHeader(string[] sorted, string expected)
    {
        string[] headers = JoinRun.Headers([.. sorted, "--ul", "--ur", "-j", "id", "-f", "left.dkvp"], ["id=1,lv=a", "id=2,lv=b"], ["id=2,rv=x", "id=3,rv=y"]);

        Assert.AreEqual(expected, string.Join('|', headers));
    }
}

using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// The sorted join, <c>-s</c>, on sorted input: measured with mlr 6.24.0 as
/// <c>mlr join -s FLAGS -j id -f sl.dkvp sr.dkvp</c>.
/// </summary>
[TestClass]
public sealed class SortedJoinTransformerTests
{
    private static readonly string[] Left = ["id=1,lv=a", "id=1,lv=a2", "noid=7", "id=2,lv=b", "id=3,lv=c", "id=3,lv=c2", "id=5,lv=e", "id=6,lv=f"];

    private static readonly string[] Right = ["id=0,rv=o", "id=1,rv=x", "id=1,rv=w", "noid=8", "id=3,rv=z", "id=4,rv=y", "id=6,rv=v"];

    private static string[] RunSorted(params string[] flags) => JoinRun.Run(["-s", .. flags, "-j", "id", "-f", "sl.dkvp"], Left, Right);

    [TestMethod]
    public void Run_Paired_MatchesMlr()
    {
        string[] output = RunSorted();

        CollectionAssert.AreEqual(new[] { "id=1,lv=a,rv=x", "id=1,lv=a2,rv=x", "id=1,lv=a,rv=w", "id=1,lv=a2,rv=w", "id=3,lv=c,rv=z", "id=3,lv=c2,rv=z", "id=6,lv=f,rv=v" }, output);
    }

    [TestMethod]
    public void Run_NoPairsUnpairedLeft_MatchesMlr()
    {
        string[] output = RunSorted("--np", "--ul");

        CollectionAssert.AreEqual(new[] { "noid=7", "id=2,lv=b", "id=5,lv=e" }, output);
    }

    [TestMethod]
    public void Run_NoPairsUnpairedRight_MatchesMlr()
    {
        string[] output = RunSorted("--np", "--ur");

        CollectionAssert.AreEqual(new[] { "id=0,rv=o", "noid=8", "id=4,rv=y" }, output);
    }

    [TestMethod]
    public void Run_PairedAndBothUnpaired_InterleavesAsMlr()
    {
        string[] output = RunSorted("--ul", "--ur");

        CollectionAssert.AreEqual(
            new[] { "noid=7", "id=0,rv=o", "id=1,lv=a,rv=x", "id=1,lv=a2,rv=x", "id=1,lv=a,rv=w", "id=1,lv=a2,rv=w", "noid=8", "id=2,lv=b", "id=3,lv=c,rv=z", "id=3,lv=c2,rv=z", "id=4,rv=y", "id=5,lv=e", "id=6,lv=f,rv=v" },
            output);
    }

    [TestMethod]
    public void Run_PairedAndUnpairedLeft_MatchesMlr()
    {
        string[] output = RunSorted("--ul");

        CollectionAssert.AreEqual(
            new[] { "noid=7", "id=1,lv=a,rv=x", "id=1,lv=a2,rv=x", "id=1,lv=a,rv=w", "id=1,lv=a2,rv=w", "id=2,lv=b", "id=3,lv=c,rv=z", "id=3,lv=c2,rv=z", "id=5,lv=e", "id=6,lv=f,rv=v" },
            output);
    }

    /// <summary>Measured: <c>printf '' | mlr join -s --ul -j id -f sl.dkvp</c>.</summary>
    [TestMethod]
    public void Run_EmptyRightInput_EveryLeftRecordIsUnpaired()
    {
        string[] output = JoinRun.Run(["-s", "--ul", "-j", "id", "-f", "sl.dkvp"], Left);

        CollectionAssert.AreEqual(new[] { "noid=7", "id=1,lv=a", "id=1,lv=a2", "id=2,lv=b", "id=3,lv=c", "id=3,lv=c2", "id=5,lv=e", "id=6,lv=f" }, output);
    }

    /// <summary>Measured: <c>mlr join -s --ul --ur -j id -f empty.dkvp sr.dkvp</c> gives every right record.</summary>
    [TestMethod]
    public void Run_EmptyLeftFile_EveryRightRecordIsUnpaired()
    {
        string[] output = JoinRun.Run(["-s", "--ul", "--ur", "-j", "id", "-f", "empty.dkvp"], [], Right);

        CollectionAssert.AreEqual(Right, output);
    }

    /// <summary>Measured: left <c>noid=1</c>, <c>noid=2</c>; right <c>id=1</c>; <c>-s --ul --ur</c>.</summary>
    [TestMethod]
    public void Run_LeftHasOnlyKeylessRecords_TheyComeOutUnpaired()
    {
        string[] output = JoinRun.Run(["-s", "--ul", "--ur", "-j", "id", "-f", "l"], ["noid=1", "noid=2"], ["id=1"]);

        CollectionAssert.AreEqual(new[] { "noid=1", "noid=2", "id=1" }, output);
    }

    /// <summary>Measured: <c>mlr join -s -j out -l k -r id --ignore-empty --ul --ur -f l2.dkvp r2.dkvp</c>.</summary>
    [TestMethod]
    public void Run_IgnoreEmpty_MatchesMlr()
    {
        string[] output = JoinRun.Run(["-s", "-j", "out", "-l", "k", "-r", "id", "--ignore-empty", "--ul", "--ur", "-f", "l2.dkvp"], ["k=1,v=L1,x=lx", "k=2,v=L2", "k=,v=Lempty"], ["id=1,v=R1,x=rx", "id=3,v=R3", "id=,v=Rempty"]);

        CollectionAssert.AreEqual(new[] { "out=1,v=R1,x=rx", "out=2,v=L2", "out=,v=Lempty", "out=3,v=R3", "out=,v=Rempty" }, output);
    }

    /// <summary>Measured: <c>mlr join -s -j "" -f l2.dkvp r3.dkvp</c>, the same as without <c>-s</c>.</summary>
    [TestMethod]
    public void Run_NoJoinFields_PairsEveryRecordWithEvery()
    {
        string[] output = JoinRun.Run(["-s", "-j", "", "-f", "l2.dkvp"], ["k=1,v=L1,x=lx", "k=2,v=L2", "k=,v=Lempty"], ["id=2,v=S2", "id=1,v=S1"]);

        CollectionAssert.AreEqual(new[] { "k=1,v=S2,x=lx,id=2", "k=2,v=S2,id=2", "k=,v=S2,id=2", "k=1,v=S1,x=lx,id=1", "k=2,v=S1,id=1", "k=,v=S1,id=1" }, output);
    }

    /// <summary>Measured: left <c>id=1,lv=a</c>, <c>id=2,lv=b</c>; right <c>id=3</c>, <c>id=4</c>; <c>-s --ul --ur</c>.</summary>
    [TestMethod]
    public void Run_LeftRunsOutWhileStepping_LaterRightRecordsAreUnpaired()
    {
        string[] output = JoinRun.Run(["-s", "--ul", "--ur", "-j", "id", "-f", "l"], ["id=1,lv=a", "id=2,lv=b"], ["id=3", "id=4"]);

        CollectionAssert.AreEqual(new[] { "id=1,lv=a", "id=2,lv=b", "id=3", "id=4" }, output);
    }

    /// <summary>Measured: left <c>id=1,lv=a</c>, <c>id=2,lv=b</c>; right <c>id=1,rv=x</c>, <c>id=1,rv=y</c>, <c>id=9</c>; <c>-s --ul</c>.</summary>
    [TestMethod]
    public void Run_RightRepeatsAPairedKey_BucketStaysPaired()
    {
        string[] output = JoinRun.Run(["-s", "--ul", "-j", "id", "-f", "l"], ["id=1,lv=a", "id=2,lv=b"], ["id=1,rv=x", "id=1,rv=y", "id=9"]);

        CollectionAssert.AreEqual(new[] { "id=1,lv=a,rv=x", "id=1,lv=a,rv=y", "id=2,lv=b" }, output);
    }

    [TestMethod]
    public void Transform_LeftFile_IsReadOnlyAsFarAsNeeded()
    {
        FakeLeftRecordSource source = new("id=1", "id=2", "id=3", "id=4");
        JoinOptions options = new() { LeftFileName = "l", OutputJoinFieldNames = ["id"], LeftJoinFieldNames = ["id"], RightJoinFieldNames = ["id"], AllowUnsortedInput = false };
        SortedJoinTransformer transformer = new(options, source);
        RecordListSink sink = new();
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "r", FileNumber = 1 };

        Assert.IsEmpty(source.Requests);
        transformer.TransformRecord(Dkvp.Parse("id=1,rv=x"), context, sink);

        Assert.AreEqual(2, source.RecordsEnumerated);
        Assert.AreEqual("id=1,rv=x", Dkvp.Show(sink.Records.Single()));
    }

    /// <summary>Measured: <c>mlr --json join -s -j k -f lj.json rj.json</c> pairs only the first record, since a map's text sorts after an array's and a string's.</summary>
    [TestMethod]
    public void Run_MapAndArrayKeys_CompareByTheirJsonText()
    {
        MillerMap map = new();
        map.Put("a", MillerValue.FromInt(1));
        MillerValue[] keys = [MillerValue.FromMap(map), MillerValue.FromArray([MillerValue.FromInt(3)]), MillerValue.FromString("s")];
        FakeMapSource source = new(keys);
        JoinOptions options = new() { LeftFileName = "l", OutputJoinFieldNames = ["k"], LeftJoinFieldNames = ["k"], RightJoinFieldNames = ["k"], AllowUnsortedInput = false };
        SortedJoinTransformer transformer = new(options, source);
        RecordListSink sink = new();
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "r", FileNumber = 1 };

        foreach (JoinLeftRecord right in FakeMapSource.Records(keys))
        {
            transformer.TransformRecord(right.Record, context, sink);
        }

        transformer.EndOfStream(context, sink);

        Assert.HasCount(1, sink.Records);
    }

    // Measured: mlr 6.24.0 with then put -q 'print NR.":".FNR.":".FILENAME.":".FILENUM'.
    [TestMethod]
    public void Run_PairedAndBothUnpaired_GivesUnpairedLeftRecordsTheirPlaceInTheLeftFile()
    {
        string[] contexts = JoinRun.Contexts(["-s", "--ul", "--ur", "-j", "id", "-f", "sl.dkvp"], Left, Right);

        CollectionAssert.AreEqual(
            new[]
            {
                "3:3:sl.dkvp:2", "1:1:right.dkvp:1", "2:2:right.dkvp:1", "2:2:right.dkvp:1", "3:3:right.dkvp:1", "3:3:right.dkvp:1", "4:4:right.dkvp:1",
                "4:4:sl.dkvp:2", "5:5:right.dkvp:1", "5:5:right.dkvp:1", "6:6:right.dkvp:1", "7:7:sl.dkvp:2", "7:7:right.dkvp:1",
            },
            contexts);
    }

    private sealed class FakeMapSource(MillerValue[] keys) : IJoinLeftRecordSource
    {
        public static IEnumerable<JoinLeftRecord> Records(MillerValue[] keys)
        {
            foreach (MillerValue key in keys)
            {
                MillerMap record = new();
                record.Put("k", key);
                yield return new JoinLeftRecord(record, null);
            }
        }

        public IEnumerable<JoinLeftRecord> ReadLeftRecords(JoinLeftFile leftFile) => Records(keys);
    }
}

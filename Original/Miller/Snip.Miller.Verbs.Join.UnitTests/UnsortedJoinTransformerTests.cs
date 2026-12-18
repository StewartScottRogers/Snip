using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>The default unsorted join; each expectation is measured with mlr 6.24.0.</summary>
[TestClass]
public sealed class UnsortedJoinTransformerTests
{
    private static readonly RecordContext EndContext = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 };

    /// <summary>Measured: <c>mlr join -j out -l k -r id --ignore-empty --ul --ur -f l2.dkvp r2.dkvp</c>.</summary>
    [TestMethod]
    public void Run_IgnoreEmpty_EmptyKeysNeverPair()
    {
        string[] output = JoinRun.Run(["-j", "out", "-l", "k", "-r", "id", "--ignore-empty", "--ul", "--ur", "-f", "l2.dkvp"], ["k=1,v=L1,x=lx", "k=2,v=L2", "k=,v=Lempty"], ["id=1,v=R1,x=rx", "id=3,v=R3", "id=,v=Rempty"]);

        CollectionAssert.AreEqual(new[] { "out=1,v=R1,x=rx", "out=3,v=R3", "out=,v=Rempty", "out=2,v=L2", "out=,v=Lempty" }, output);
    }

    /// <summary>Measured: <c>mlr join -j "" -f l2.dkvp r3.dkvp</c> pairs every right record with every left one.</summary>
    [TestMethod]
    public void Run_NoJoinFields_PairsEveryRecordWithEvery()
    {
        string[] output = JoinRun.Run(["-j", "", "-f", "l2.dkvp"], ["k=1,v=L1,x=lx", "k=2,v=L2", "k=,v=Lempty"], ["id=2,v=S2", "id=1,v=S1"]);

        CollectionAssert.AreEqual(new[] { "k=1,v=S2,x=lx,id=2", "k=2,v=S2,id=2", "k=,v=S2,id=2", "k=1,v=S1,x=lx,id=1", "k=2,v=S1,id=1", "k=,v=S1,id=1" }, output);
    }

    [TestMethod]
    public void Run_EmptyRightInput_UnpairedLeftStillComesOut()
    {
        string[] output = JoinRun.Run(["--ul", "-j", "id", "-f", "l"], ["id=1,lv=a", "noid=7"]);

        CollectionAssert.AreEqual(new[] { "id=1,lv=a", "noid=7" }, output);
    }

    [TestMethod]
    public void Transform_LeftFile_IsReadOnceAtTheFirstRecord()
    {
        FakeLeftRecordSource source = new("id=1,lv=a");
        JoinOptions options = new() { LeftFileName = "l", OutputJoinFieldNames = ["id"], LeftJoinFieldNames = ["id"], RightJoinFieldNames = ["id"] };
        UnsortedJoinTransformer transformer = new(options, source);
        RecordListSink sink = new();
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "r", FileNumber = 1 };

        Assert.IsEmpty(source.Requests);
        transformer.TransformRecord(Dkvp.Parse("id=1,rv=x"), context, sink);
        transformer.TransformRecord(Dkvp.Parse("id=1,rv=y"), context, sink);
        transformer.EndOfStream(EndContext, sink);

        Assert.HasCount(1, source.Requests);
        Assert.HasCount(2, sink.Records);
    }

    [TestMethod]
    public void EndOfStream_WithoutUnpairedLeft_EmitsNothing()
    {
        FakeLeftRecordSource source = new("id=1,lv=a");
        JoinOptions options = new() { LeftFileName = "l", OutputJoinFieldNames = ["id"], LeftJoinFieldNames = ["id"], RightJoinFieldNames = ["id"] };
        UnsortedJoinTransformer transformer = new(options, source);
        RecordListSink sink = new();

        transformer.EndOfStream(EndContext, sink);

        Assert.IsEmpty(sink.Records);
        Assert.HasCount(1, source.Requests);
    }
}

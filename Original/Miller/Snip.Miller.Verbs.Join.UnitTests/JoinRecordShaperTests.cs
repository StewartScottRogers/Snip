using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// Output field names and prefixes, measured with mlr 6.24.0 on
/// <c>l2.dkvp</c> = <c>k=1,v=L1,x=lx</c>, <c>k=2,v=L2</c>, <c>k=,v=Lempty</c> and
/// <c>r2.dkvp</c> = <c>id=1,v=R1,x=rx</c>, <c>id=3,v=R3</c>, <c>id=,v=Rempty</c>
/// (and <c>r3.dkvp</c> = <c>id=2,v=S2</c>, <c>id=1,v=S1</c>).
/// </summary>
[TestClass]
public sealed class JoinRecordShaperTests
{
    private static readonly string[] Left = ["k=1,v=L1,x=lx", "k=2,v=L2", "k=,v=Lempty"];

    private static readonly string[] Right = ["id=1,v=R1,x=rx", "id=3,v=R3", "id=,v=Rempty"];

    private static readonly string[] SecondRight = ["id=2,v=S2", "id=1,v=S1"];

    private static string[] Run(params string[] flags) => JoinRun.Run(["-l", "k", "-r", "id", "--ul", "--ur", .. flags], Left, Right);

    [TestMethod]
    public void Pair_NoPrefixes_RightValuesReplaceLeftOnesInPlace()
    {
        string[] output = Run("-j", "id", "-f", "l2.dkvp");

        CollectionAssert.AreEqual(new[] { "id=1,v=R1,x=rx", "id=3,v=R3", "id=,v=Rempty", "id=2,v=L2" }, output);
    }

    [TestMethod]
    public void Unpaired_OutputNameDiffers_JoinFieldsAreRenamed()
    {
        string[] output = Run("-j", "out", "-f", "l2.dkvp");

        CollectionAssert.AreEqual(new[] { "out=1,v=R1,x=rx", "out=3,v=R3", "out=,v=Rempty", "out=2,v=L2" }, output);
    }

    [TestMethod]
    public void PairAndUnpaired_BothPrefixes_PrefixNonJoinFields()
    {
        string[] output = Run("-j", "out", "--lp", "L_", "--rp", "R_", "-f", "l2.dkvp");

        CollectionAssert.AreEqual(new[] { "out=1,L_v=L1,L_x=lx,R_v=R1,R_x=rx", "out=3,R_v=R3", "out=,L_v=Lempty,R_v=Rempty", "out=2,L_v=L2" }, output);
    }

    [TestMethod]
    public void PairAndUnpaired_LeftPrefixOnly_KeepsRightNames()
    {
        string[] output = Run("-j", "out", "--lp", "L_", "-f", "l2.dkvp");

        CollectionAssert.AreEqual(new[] { "out=1,L_v=L1,L_x=lx,v=R1,x=rx", "out=3,v=R3", "out=,L_v=Lempty,v=Rempty", "out=2,L_v=L2" }, output);
    }

    [TestMethod]
    public void Pair_RightPrefixList_PrefixesByFile()
    {
        string[] output = JoinRun.Run(["-l", "k", "-r", "id", "--ul", "--ur", "-j", "out", "--rp-list", "A_,B_", "-f", "l2.dkvp"], Left, Right, SecondRight);

        CollectionAssert.AreEqual(new[] { "out=1,v=L1,x=lx,A_v=R1,A_x=rx", "out=3,A_v=R3", "out=,v=Lempty,A_v=Rempty", "out=2,v=L2,B_v=S2", "out=1,v=L1,x=lx,B_v=S1" }, output);
    }

    [TestMethod]
    public void Pair_RightPrefixAfterList_OnePrefixForEveryFile()
    {
        string[] output = JoinRun.Run(["-l", "k", "-r", "id", "-j", "out", "--rp-list", "A_", "--rp", "Z_", "-f", "l2.dkvp"], Left, Right, SecondRight);

        CollectionAssert.AreEqual(new[] { "out=1,v=L1,x=lx,Z_v=R1,Z_x=rx", "out=,v=Lempty,Z_v=Rempty", "out=2,v=L2,Z_v=S2", "out=1,v=L1,x=lx,Z_v=S1" }, output);
    }

    [TestMethod]
    public void KeepLeftFields_NamedField_KeepsItAndTheJoinFields()
    {
        string[] output = JoinRun.Run(["-l", "k", "-r", "id", "-j", "out", "--lk", "v", "--ul", "-f", "l2.dkvp"], Left, Right);

        CollectionAssert.AreEqual(new[] { "out=1,v=R1,x=rx", "out=,v=Rempty", "out=2,v=L2" }, output);
    }

    [TestMethod]
    public void KeepLeftFields_EmptyList_KeepsOnlyTheJoinFields()
    {
        string[] output = JoinRun.Run(["-l", "k", "-r", "id", "-j", "out", "--lk", "", "--ul", "-f", "l2.dkvp"], Left, Right);

        CollectionAssert.AreEqual(new[] { "out=1,v=R1,x=rx", "out=,v=Rempty", "out=2" }, output);
    }

    /// <summary>Measured: <c>mlr join --lk lw -j id -f lk.dkvp right.dkvp</c> with <c>id=1,lv=a,lw=b,lx=c</c> gives <c>id=1,lw=b,rv=x</c>.</summary>
    [TestMethod]
    public void KeepLeftFields_KeepsLeftFieldOrder()
    {
        JoinRecordShaper shaper = new(new JoinOptions { OutputJoinFieldNames = ["id"], LeftJoinFieldNames = ["id"], RightJoinFieldNames = ["id"], LeftKeepFieldNames = ["lw"] });

        MillerMap kept = shaper.KeepLeftFields(Dkvp.Parse("id=1,lv=a,lw=b,lx=c"));

        Assert.AreEqual("id=1,lw=b", Dkvp.Show(kept));
    }

    [TestMethod]
    public void KeepLeftFields_NoKeepList_GivesTheSameRecord()
    {
        JoinRecordShaper shaper = new(new JoinOptions());
        MillerMap left = Dkvp.Parse("a=1");

        Assert.AreSame(left, shaper.KeepLeftFields(left));
    }

    [TestMethod]
    public void Pair_LeftLacksAJoinField_LeavesItOut()
    {
        JoinRecordShaper shaper = new(new JoinOptions { OutputJoinFieldNames = ["o"], LeftJoinFieldNames = ["k"], RightJoinFieldNames = ["id"] });
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "r", FileNumber = 1 };

        MillerMap paired = shaper.Pair(Dkvp.Parse("a=1"), Dkvp.Parse("id=1,b=2"), context);

        Assert.AreEqual("a=1,b=2", Dkvp.Show(paired));
    }

    [TestMethod]
    public void Pair_MapValues_AreCopied()
    {
        JoinRecordShaper shaper = new(new JoinOptions { OutputJoinFieldNames = ["id"], LeftJoinFieldNames = ["id"], RightJoinFieldNames = ["id"] });
        MillerMap inner = new();
        inner.Put("x", MillerValue.FromInt(1));
        MillerMap left = new();
        left.Put("id", MillerValue.FromMap(inner));
        left.Put("m", MillerValue.FromMap(inner));
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "r", FileNumber = 1 };

        MillerMap paired = shaper.Pair(left, Dkvp.Parse("id=1"), context);

        Assert.AreNotSame(inner, paired.Get("id").MapValue);
        Assert.AreNotSame(inner, paired.Get("m").MapValue);
    }

    [TestMethod]
    public void Unpaired_NoRenameNoPrefix_GivesTheSameRecord()
    {
        JoinRecordShaper shaper = new(new JoinOptions { OutputJoinFieldNames = ["id"], LeftJoinFieldNames = ["id"], RightJoinFieldNames = ["id"] });
        MillerMap left = Dkvp.Parse("id=1,a=2");

        Assert.AreSame(left, shaper.LeftUnpaired(left));
    }

    [TestMethod]
    [DataRow(0L, "A_")]
    [DataRow(1L, "A_")]
    [DataRow(2L, "B_")]
    [DataRow(3L, "B_")]
    public void RightPrefixFor_FileNumber_ClampsToTheList(long fileNumber, string expected)
    {
        JoinRecordShaper shaper = new(new JoinOptions { RightPrefixes = ["A_", "B_"] });

        Assert.AreEqual(expected, shaper.RightPrefixFor(fileNumber));
    }

    [TestMethod]
    public void RightPrefixFor_NoPrefixes_IsEmpty()
    {
        JoinRecordShaper shaper = new(new JoinOptions());

        Assert.AreEqual(string.Empty, shaper.RightPrefixFor(1));
    }
}

using System.Text;

namespace Snip.Gdu.Scanner.Archives;

[TestClass]
public sealed class PaxRecordsTests
{
    [TestMethod]
    public void Parse_KnownKeys_ReplaceWhatTheHeaderSays()
    {
        PaxRecords records = Parse("path=ü/long", "size=12345678901", "mtime=1577934244.5", "comment=\0any");

        Assert.AreEqual("ü/long", records.Path);
        Assert.AreEqual(12345678901, records.Size);
        Assert.AreEqual(ArchiveBytes.Modified.AddMilliseconds(500), records.ModificationTime);
        Assert.IsFalse(records.IsSparse);
    }

    [TestMethod]
    public void Parse_EmptyOrAbsentValues_LeaveTheHeaders()
    {
        PaxRecords records = Parse("path=", "size=");

        Assert.IsNull(records.Path);
        Assert.IsNull(records.Size);
        Assert.IsNull(records.ModificationTime);
        Assert.IsNull(records.SparsePath);
        Assert.IsNull(records.SparseSize);
    }

    [TestMethod]
    [DataRow("-1.5", -1500)]
    [DataRow("-0.25", -250)]
    [DataRow("2.", 2000)]
    [DataRow("1.123999999999", 1124)]
    public void ModificationTime_Fraction_GoesTheWayOfTheSign(string text, int milliseconds)
    {
        DateTimeOffset? time = Parse("mtime=" + text).ModificationTime;

        Assert.AreEqual(milliseconds, Math.Round((time!.Value - DateTimeOffset.UnixEpoch).TotalMilliseconds));
    }

    [TestMethod]
    [DataRow("junk")]
    [DataRow("x a=b\n")]
    [DataRow("4 a=\n")]
    [DataRow("99 a=b\n")]
    [DataRow("6 a=bc\n")]
    [DataRow("7 abcd\n")]
    [DataRow("6 =bc\n")]
    [DataRow("000006 a=b\n")]
    [DataRow("11 path=a\0b\n")]
    [DataRow("8 a\0b=c\n")]
    public void Parse_MalformedRecord_IsRefused(string text)
    {
        Assert.ThrowsExactly<UnreadableArchiveException>(() => PaxRecords.Parse(Encoding.UTF8.GetBytes(text)));
    }

    [TestMethod]
    [DataRow("uid=x")]
    [DataRow("gid=x")]
    [DataRow("atime=1.x")]
    [DataRow("ctime=.5")]
    public void CheckUnusedNumbers_NotANumber_IsRefused(string record)
    {
        PaxRecords records = Parse(record);

        Assert.ThrowsExactly<UnreadableArchiveException>(records.CheckUnusedNumbers);
    }

    [TestMethod]
    [DataRow(true, "GNU.sparse.major=1", "GNU.sparse.minor=0")]
    [DataRow(true, "GNU.sparse.major=0", "GNU.sparse.minor=0")]
    [DataRow(true, "GNU.sparse.major=0", "GNU.sparse.minor=1")]
    [DataRow(true, "GNU.sparse.map=0,5")]
    [DataRow(true, "GNU.sparse.offset=0", "GNU.sparse.numbytes=5")]
    [DataRow(false, "GNU.sparse.major=2", "GNU.sparse.minor=0")]
    [DataRow(false, "GNU.sparse.major=1", "GNU.sparse.minor=1")]
    [DataRow(false, "GNU.sparse.name=x")]
    public void IsSparse_OnlyInTheFormatsGnuTarWrites_IsTrue(bool expected, params string[] records)
    {
        bool isSparse = Parse(records).IsSparse;

        Assert.AreEqual(expected, isSparse);
    }

    [TestMethod]
    [DataRow("GNU.sparse.numbytes=5")]
    [DataRow("GNU.sparse.offset=0", "GNU.sparse.offset=0")]
    [DataRow("GNU.sparse.offset=0,1")]
    public void Parse_SparseRecordsOutOfTurn_AreRefused(params string[] records)
    {
        Assert.ThrowsExactly<UnreadableArchiveException>(() => Parse(records));
    }

    [TestMethod]
    public void SparseSize_EitherKey_IsTheSizeWithHoles()
    {
        Assert.AreEqual(7, Parse("GNU.sparse.size=7", "GNU.sparse.realsize=9").SparseSize);
        Assert.AreEqual(9, Parse("GNU.sparse.realsize=9").SparseSize);
    }

    private static PaxRecords Parse(params string[] records) =>
        PaxRecords.Parse(Encoding.UTF8.GetBytes(string.Concat(records.Select(ArchiveBytes.PaxRecord))));
}

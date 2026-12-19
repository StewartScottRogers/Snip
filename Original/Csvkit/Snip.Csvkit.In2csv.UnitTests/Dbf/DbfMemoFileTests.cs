using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Dbf;

namespace Snip.Csvkit.In2csv.UnitTests.Dbf;

/// <summary>dbfread 2.0.7's <c>memo.py</c>: <c>VFPMemoFile</c>, <c>DB3MemoFile</c> and <c>DB4MemoFile</c>.</summary>
[TestClass]
public sealed class DbfMemoFileTests
{
    private static byte[] FoxPro(params byte[] blocks)
    {
        byte[] header = new byte[512];
        header[7] = 8;
        return [.. header, .. blocks];
    }

    [TestMethod]
    public void Get_FoxProText_IsNotBinary()
    {
        DbfMemoFile memos = DbfMemoFile.Open("t.fpt", FoxPro(0, 0, 0, 1, 0, 0, 0, 2, (byte)'h', (byte)'i'), 0x30);

        DbfMemo memo = memos.Get(64)!;

        CollectionAssert.AreEqual("hi"u8.ToArray(), memo.Bytes);
        Assert.IsFalse(memo.IsBinary);
        Assert.IsNull(memos.Get(0));
        Assert.IsNull(memos.Get(-1));
    }

    [TestMethod]
    public void Get_FoxProPastTheEnd_RaisesOSError()
    {
        DbfMemoFile memos = DbfMemoFile.Open("t.fpt", FoxPro(0, 0, 0, 1, 0, 0, 0, 9, 1), 0x30);

        Assert.AreEqual("EOF reached while reading memo", Assert.ThrowsExactly<PythonException>(() => memos.Get(64)).Message);
        Assert.AreEqual("unpack requires a buffer of 8 bytes", Assert.ThrowsExactly<PythonException>(() => memos.Get(99)).Message);
    }

    [TestMethod]
    public void Open_ShortFoxProFile_RaisesStructError()
    {
        Assert.AreEqual("unpack requires a buffer of 512 bytes", Assert.ThrowsExactly<PythonException>(() => DbfMemoFile.Open("t.fpt", new byte[10], 0x30)).Message);
    }

    [TestMethod]
    public void Get_Dbase3_ReadsBlocksToTheEndMarker()
    {
        byte[] second = [.. Enumerable.Repeat((byte)'a', 512), (byte)'b', 0x1A, (byte)'c'];
        DbfMemoFile memos = DbfMemoFile.Open("t.dbt", [.. new byte[512], .. second], 0x83);
        DbfMemoFile unterminated = DbfMemoFile.Open("t.dbt", [.. new byte[512], (byte)'x'], 0x83);

        Assert.HasCount(513, memos.Get(1)!.Bytes);
        CollectionAssert.AreEqual("x"u8.ToArray(), unterminated.Get(1)!.Bytes);
    }

    [TestMethod]
    public void Get_Dbase4_ReadsItsLengthAndCutsAtTheFieldTerminator()
    {
        byte[] memo = [0xFF, 0xFF, 0x08, 0x00, 5, 0, 0, 0, (byte)'a', (byte)'b', 0x1F, (byte)'c', (byte)'d'];
        byte[] plain = [0xFF, 0xFF, 0x08, 0x00, 2, 0, 0, 0, (byte)'a', (byte)'b'];

        CollectionAssert.AreEqual("ab"u8.ToArray(), DbfMemoFile.Open("t.dbt", [.. new byte[512], .. memo], 0x8B).Get(1)!.Bytes);
        CollectionAssert.AreEqual("ab"u8.ToArray(), DbfMemoFile.Open("t.dbt", [.. new byte[512], .. plain], 0x8B).Get(1)!.Bytes);
    }
}

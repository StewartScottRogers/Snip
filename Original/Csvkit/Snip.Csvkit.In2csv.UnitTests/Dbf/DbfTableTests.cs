using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Dbf;

namespace Snip.Csvkit.In2csv.UnitTests.Dbf;

/// <summary>dbfread 2.0.7's <c>DBF</c> (<c>dbfread/dbf.py</c>): the header, the fields, their checks, the memo file and the records.</summary>
[TestClass]
public sealed class DbfTableTests
{
    private static byte[]? NoFiles(string path) => null;

    [TestMethod]
    public void Read_People_SkipsTheDeletedRecord()
    {
        DbfTable table = DbfTable.Read("people.dbf", DbfFixture.People, NoFiles);

        CollectionAssert.AreEqual(new[] { "NAME", "AGE", "BORN", "PAID", "RATE" }, table.FieldNames.ToArray());
        Assert.HasCount(2, table.Records);
        Assert.AreEqual("Zo\u00e9", table.Records[1][0]);
    }

    [TestMethod]
    public void Read_FieldsEndingAtNewlineOrTheEnd_AreRead()
    {
        byte[] withNewline = [.. DbfFixture.Header(0x03, 0x99, 1, 0, 2), .. DbfFixture.Field("ABCDEFGHIJK", 'C', 1, 0), (byte)'\n'];
        byte[] atTheEnd = [.. DbfFixture.Header(0x03, 0, 1, 0, 2), .. DbfFixture.Field("A", 'C', 1, 0)];

        Assert.AreEqual("ABCDEFGHIJK", DbfTable.Read("t.dbf", withNewline, NoFiles).FieldNames[0]);
        Assert.IsEmpty(DbfTable.Read("t.dbf", atTheEnd, NoFiles).Records);
    }

    [TestMethod]
    public void Read_LongCharacterField_TakesItsDecimalCountAsTheHighByte()
    {
        byte[] bytes = DbfFixture.Table(0x03, 0x03, [("T", 'C', 1, 1)], [" " + new string('x', 257)]);

        Assert.HasCount(257, (string)DbfTable.Read("t.dbf", bytes, NoFiles).Records[0][0]!);
    }

    [TestMethod]
    [DataRow('I', 3, "Field type I must have length 4 (was 3)")]
    [DataRow('L', 2, "Field type L must have length 1 (was 2)")]
    [DataRow('Z', 1, "Unknown field type: 'Z'")]
    public void Read_BadField_RaisesValueError(char type, int length, string expected)
    {
        byte[] bytes = DbfFixture.Table(0x03, 0x03, [("A", type, length, 0)], Array.Empty<string>());

        PythonException error = Assert.ThrowsExactly<PythonException>(() => DbfTable.Read("t.dbf", bytes, NoFiles));

        Assert.AreEqual(("ValueError", expected), (error.TypeName, error.Message));
    }

    [TestMethod]
    public void Read_ShortHeader_RaisesStructError()
    {
        Assert.AreEqual("unpack requires a buffer of 32 bytes", Assert.ThrowsExactly<PythonException>(() => DbfTable.Read("t.dbf", new byte[5], NoFiles)).Message);
    }

    [TestMethod]
    public void Read_MemoField_FindsTheMemoFileInEitherCase()
    {
        byte[] bytes = DbfFixture.Table(0x83, 0x03, [("NOTE", 'M', 10, 0)], ["          1"]);
        List<string> asked = [];
        byte[]? Files(string path)
        {
            asked.Add(path);
            return path == "dir/t.DBT" ? [.. new byte[512], .. "note"u8, 0x1A] : null;
        }

        DbfTable table = DbfTable.Read("dir/t.dbf", bytes, Files);

        Assert.AreEqual("note", table.Records[0][0]);
        CollectionAssert.AreEqual(new[] { "dir/t.fpt", "dir/t.FPT", "dir/t.dbt", "dir/t.DBT" }, asked);
    }

    [TestMethod]
    public void Read_NoMemoFile_RaisesMissingMemoFile()
    {
        byte[] bytes = DbfFixture.Table(0x83, 0x03, [("NOTE", 'M', 10, 0)], Array.Empty<string>());

        PythonException error = Assert.ThrowsExactly<PythonException>(() => DbfTable.Read("t.dbf", bytes, NoFiles));

        Assert.AreEqual(("MissingMemoFile", "missing memo file for t.dbf"), (error.TypeName, error.Message));
    }

    [TestMethod]
    public void Read_RecordLengthZero_SkipsOneByteAtATime()
    {
        byte[] header = DbfFixture.Header(0x03, 0x03, 0, 0, 0);
        byte[] bytes = [.. header, (byte)'\r', (byte)'*', (byte)'*', (byte)' ', 0x1A];

        DbfTable table = DbfTable.Read("t.dbf", bytes, NoFiles);

        Assert.HasCount(1, table.Records);
        Assert.IsEmpty(table.Records[0]);
    }

    [TestMethod]
    public void Read_NoEndMarker_StopsAtTheEnd()
    {
        byte[] bytes = DbfFixture.Table(0x03, 0x03, [("A", 'C', 1, 0)], [" a"]);

        Assert.AreEqual("a", DbfTable.Read("t.dbf", bytes[..^1], NoFiles).Records[0][0]);
    }
}

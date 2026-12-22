using static Snip.Csvkit.Sqlite.UnitTests.Reading.DatabaseFiles;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>
/// The database header (fileformat2.html 1.3). Messages the page does not give are observed from the sqlite3 3.50.4 shell
/// on files patched the same way, except those this reader words itself.
/// </summary>
[TestClass]
public sealed class SqliteDatabaseHeaderTests
{
    private const string Malformed = "database disk image is malformed";
    private const string NotADatabase = "file is not a database";

    // 1.3.2: a power of two from 512 to 32768, or 1 for 65536; 1.3.4: up to 480 usable bytes at the least.
    [TestMethod]
    [DataRow(512, 0)]
    [DataRow(512, 32)]
    [DataRow(1024, 255)]
    [DataRow(32768, 0)]
    [DataRow(65536, 0)]
    public void Read_EveryPageSizeAndReservedBytes_ReadsRows(int pageSize, int reservedBytes)
    {
        string text = new('x', 2000);
        byte[] file = new SqliteFileBuilder(pageSize, reservedBytes).Table("t", "CREATE TABLE t(a)", ["one"], [text]).Build();

        string[] rows = Query(Read(file), "SELECT a FROM t");

        CollectionAssert.AreEqual(new[] { "text:one", "text:" + text }, rows);
    }

    [TestMethod]
    public void Read_FileOfAnotherKind_IsNotADatabase()
    {
        Assert.AreEqual(NotADatabase, ErrorOf([.. Enumerable.Repeat("a,b\n1,2\n"u8.ToArray(), 100).SelectMany(row => row)]));
        Assert.AreEqual(NotADatabase, ErrorOf("a,b\n"u8.ToArray()));
        Assert.AreEqual(NotADatabase, ErrorOf(new byte[600]));
    }

    [TestMethod]
    [DataRow(17, 1, DisplayName = "Page size 4097")]
    [DataRow(16, 1, DisplayName = "Page size 256")]
    [DataRow(16, 0, DisplayName = "Page size 0")]
    [DataRow(21, 65, DisplayName = "Maximum payload fraction")]
    [DataRow(22, 31, DisplayName = "Minimum payload fraction")]
    [DataRow(23, 0, DisplayName = "Leaf payload fraction")]
    [DataRow(19, 3, DisplayName = "Read version past 2")]
    public void Read_HeaderFieldOutOfRange_IsNotADatabase(int offset, int value)
    {
        Assert.AreEqual(NotADatabase, ErrorOf(Patch(OneRow(), offset, (byte)value)));
    }

    [TestMethod]
    public void Read_FewerThan480UsableBytes_IsNotADatabase()
    {
        byte[] file = new SqliteFileBuilder(512).Table("t", "CREATE TABLE t(a)").Build();

        Assert.AreEqual(NotADatabase, ErrorOf(Patch(file, 20, 33)));
    }

    // 1.3.3: both versions are 2 for write-ahead logging. Version 2 in either is refused.
    [TestMethod]
    [DataRow(2, 2)]
    [DataRow(2, 1)]
    [DataRow(1, 2)]
    public void Read_WriteAheadLogMode_IsRefused(int writeVersion, int readVersion)
    {
        string message = ErrorOf(Patch(OneRow(), 18, (byte)writeVersion, (byte)readVersion));

        Assert.AreEqual("database is in write-ahead log (WAL) mode, which is not supported; run PRAGMA journal_mode=DELETE on it with sqlite3 first", message);
    }

    // 1.3.3: a write version past 2 only makes the file read-only.
    [TestMethod]
    public void Read_WriteVersionPast2_ReadsRows()
    {
        Assert.HasCount(1, Query(Read(Patch(OneRow(), 18, 3)), "SELECT a FROM t"));
    }

    [TestMethod]
    public void Read_SchemaFormatPast4_IsUnsupported()
    {
        Assert.AreEqual("unsupported file format", ErrorOf(Patch(OneRow(), 47, 5)));
    }

    // 1.3.13.
    [TestMethod]
    [DataRow(1u)]
    [DataRow(2u)]
    [DataRow(3u)]
    public void Read_EachTextEncoding_ReadsText(uint encoding)
    {
        byte[] file = new SqliteFileBuilder(textEncoding: encoding).Table("t", "CREATE TABLE t(a)", ["h\u00E9 \U0001F600"], [string.Empty]).Build();

        CollectionAssert.AreEqual(new[] { "text:h\u00E9 \U0001F600", "text:" }, Query(Read(file), "SELECT a FROM t"));
    }

    // Observed: sqlite3 new.db "PRAGMA user_version=5" writes a file with no tables whose text encoding is 0.
    [TestMethod]
    public void Read_NoTablesAndTextEncodingZero_IsAnEmptyDatabase()
    {
        byte[] file = Patch(new SqliteFileBuilder().Build(), 56, 0, 0, 0, 0);

        Assert.IsEmpty(Read(file).NotLoaded);
    }

    [TestMethod]
    public void Read_UnknownTextEncoding_IsRefused()
    {
        Assert.AreEqual("unsupported text encoding: 4", ErrorOf(Patch(OneRow(), 59, 4)));
    }

    [TestMethod]
    [DataRow(16, DisplayName = "Only the magic string")]
    [DataRow(99, DisplayName = "Part of the header")]
    [DataRow(100, DisplayName = "Only the header")]
    [DataRow(4095, DisplayName = "Part of page 1")]
    [DataRow(4096, DisplayName = "Without page 2")]
    [DataRow(8191, DisplayName = "Without the last byte")]
    public void Read_FileCutShort_IsMalformed(int length)
    {
        byte[] file = OneRow();
        Assert.HasCount(8192, file);

        Assert.AreEqual(Malformed, ErrorOf(file[..length]));
    }

    // 1.3.7: the header's page count is not valid when it is zero or version-valid-for is not the change counter.
    [TestMethod]
    [DataRow(31, DisplayName = "Page count 0")]
    [DataRow(95, DisplayName = "Version-valid-for 0")]
    public void Read_PageCountNotValid_UsesTheFilesLength(int offset)
    {
        byte[] file = new SqliteFileBuilder(512).Table("t", "CREATE TABLE t(a)", ["x"]).Build();
        byte[] unused = new byte[512];

        Assert.HasCount(1, Query(Read(Patch([.. file, .. unused], offset, 0)), "SELECT a FROM t"));
        Assert.AreEqual(Malformed, ErrorOf(Patch(file[..512], offset, 0)));
    }

    private static byte[] OneRow() => new SqliteFileBuilder().Table("t", "CREATE TABLE t(a)", ["x"]).Build();
}

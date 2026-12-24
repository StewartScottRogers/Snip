using System.IO.Compression;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Reading;
using static Snip.Csvkit.Sqlite.UnitTests.Reading.DatabaseFiles;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>Reading a whole file: its arguments, the empty file, and files damaged anywhere.</summary>
[TestClass]
public sealed class SqliteDatabaseReaderTests
{
    [TestMethod]
    public void Read_MissingArgument_Throws()
    {
        using MemoryStream file = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => SqliteDatabaseReader.Read(null!, TimeProvider.System));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqliteDatabaseReader.Read(file, null!));
    }

    [TestMethod]
    public void Read_StreamThatCannotSeek_Throws()
    {
        using DeflateStream file = new(new MemoryStream(), CompressionMode.Decompress);

        Assert.ThrowsExactly<ArgumentException>(() => SqliteDatabaseReader.Read(file, TimeProvider.System));
    }

    // Observed: the shell opens a file of no bytes as an empty database.
    [TestMethod]
    public void Read_EmptyFile_IsAnEmptyDatabaseThatTakesTables()
    {
        SqliteDatabase database = Read([]);

        database.Session.Execute("CREATE TABLE t(a)");
        Assert.IsEmpty(database.NotLoaded);
        Assert.IsEmpty(Query(database, "SELECT * FROM t"));
    }

    [TestMethod]
    public void Read_StreamNotAtItsStart_ReadsTheFileAndLeavesItOpen()
    {
        using MemoryStream file = new(new SqliteFileBuilder().Table("t", "CREATE TABLE t(a)", [1L]).Build());
        file.Position = 50;

        SqliteDatabase database = SqliteDatabaseReader.Read(file, TimeProvider.System);

        Assert.HasCount(1, Query(database, "SELECT a FROM t"));
        Assert.IsTrue(file.CanRead);
    }

    // Whatever byte is wrong, the answer is a database or a SqlException: never another exception, a hang or a crash.
    [TestMethod]
    [DataRow((byte)0x00)]
    [DataRow((byte)0x01)]
    [DataRow((byte)0x7F)]
    [DataRow((byte)0xFF)]
    public void Read_AnyOneByteReplaced_ReadsOrRaisesASqlException(byte replacement)
    {
        byte[] file = SmallDatabase();

        for (int offset = 0; offset < file.Length; offset++)
        {
            ReadOrRefuse(Patch(file, offset, replacement));
        }
    }

    [TestMethod]
    public void Read_CutShortAnywhere_RaisesASqlException()
    {
        byte[] file = SmallDatabase();

        for (int length = 1; length < file.Length; length++)
        {
            Assert.IsFalse(ReadOrRefuse(file[..length]), $"The first {length} bytes were read as a whole database.");
        }
    }

    private static bool ReadOrRefuse(byte[] file)
    {
        try
        {
            Read(file);
            return true;
        }
        catch (SqlException)
        {
            return false;
        }
    }

    // An interior page, two leaves, an overflow chain, an index and a STRICT table, on 512-byte pages.
    private static byte[] SmallDatabase()
    {
        SqliteFileBuilder builder = new(512);
        int left = builder.AddLeaf((1, builder.Record(1L, "one", 1.5)), (2, builder.Record(null, new byte[600], null)));
        int right = builder.AddLeaf((3, builder.Record(3L, "three")));
        int root = builder.AddInterior(right, (left, 2));
        return builder.Schema("table", "t", "t", (long)root, "CREATE TABLE t(a UNIQUE, b, c DEFAULT 1)")
            .Schema("index", "i", "t", 9L, "CREATE INDEX i ON t(b)")
            .Table("s", "CREATE TABLE s(a INT, r REAL DEFAULT 5, f ANY) STRICT", [1L, 1.5, "x"], [2L])
            .Build();
    }
}

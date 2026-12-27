using System.Buffers.Binary;
using System.Globalization;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>Rewriting an auto-vacuum or incremental-vacuum file (fileformat2.html 1.3.12, 1.8).</summary>
[TestClass]
public sealed class SqliteAutoVacuumRewriteTests
{
    private const string Path = "/db/x.db";

    [TestMethod]
    [DataRow(1u, 512, 0, DisplayName = "auto_vacuum")]
    [DataRow(2u, 512, 0, DisplayName = "incremental_vacuum")]
    [DataRow(1u, 512, 32, DisplayName = "reserved bytes")]
    [DataRow(2u, 1024, 12)]
    public void Save_AutoVacuumFile_KeepsTheSettingAndWritesEveryPointerMapEntry(uint autoVacuum, int pageSize, int reservedBytes)
    {
        SqliteAutoVacuum mode = (SqliteAutoVacuum)autoVacuum;
        SqliteFileSettings settings = new() { PageSize = pageSize, ReservedBytes = (byte)reservedBytes, AutoVacuum = mode };
        MemorySqliteFileStore files = new() { Files = { [Path] = Written(Schema(), settings) } };
        SqliteDatabaseFile database = SqliteDatabaseFile.Open("x.db", TimeProvider.System, files);
        database.Session.Execute("INSERT INTO many VALUES ('added', 'added')");
        database.Session.Commit();

        database.Save();

        byte[] rewritten = files.Files[Path];
        Assert.AreEqual(mode == SqliteAutoVacuum.Incremental ? 1u : 0u, BinaryPrimitives.ReadUInt32BigEndian(rewritten.AsSpan(64)), "offset 64");
        Assert.IsGreaterThan(2, PointerMapWalker.Check(rewritten), "pointer-map pages");
        CollectionAssert.AreEquivalent(
            SqliteDatabaseWriterTests.Listed(database.Session),
            SqliteDatabaseWriterTests.Listed(DatabaseFiles.Read(rewritten).Session));
    }

    /// <summary>Observed: a file whose tables have all been dropped names page 1 as its largest root.</summary>
    [TestMethod]
    [DataRow(1u)]
    [DataRow(2u)]
    public void Write_AutoVacuumWithNoTables_IsOnePageWhoseLargestRootIsPageOne(uint autoVacuum)
    {
        byte[] file = Written(SqliteDatabaseWriterTests.SessionOf(string.Empty), new SqliteFileSettings { AutoVacuum = (SqliteAutoVacuum)autoVacuum });

        Assert.HasCount(4096, file);
        Assert.AreEqual(0, PointerMapWalker.Check(file));
    }

    [TestMethod]
    public void Write_WithoutAutoVacuum_HasNoPointerMap()
    {
        byte[] file = Written(SqliteDatabaseWriterTests.SessionOf("CREATE TABLE t(a)"), new SqliteFileSettings());

        Assert.AreEqual(0u, BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan(52)));
        Assert.AreEqual(2 * 4096, file.Length);
    }

    // More roots than one pointer-map page covers, a view, which has no root, a WITHOUT ROWID table, and rows and index entries with overflow chains,
    // on leaves and on interior pages.
    private static SqlSession Schema()
    {
        SqlSession session = SqliteDatabaseWriterTests.SessionOf(
            string.Concat(Enumerable.Range(0, 120).Select(number => $"CREATE TABLE t{number}(a);"))
            + "CREATE TABLE many(a TEXT, b TEXT); CREATE INDEX i ON many(b); CREATE TABLE w(k TEXT PRIMARY KEY, v) WITHOUT ROWID;"
            + "CREATE VIEW seen AS SELECT a FROM many");
        SqlValue[][] rows = [.. Enumerable.Range(0, 600).Select(row => (SqlValue[])[SqlValue.FromText(LongText(row)), SqlValue.FromText(LongText(row))])];
        session.InsertRows(new(null, "many"), ["a", "b"], rows);
        session.InsertRows(new(null, "w"), ["k", "v"], rows);
        session.Commit();
        return session;
    }

    // Every tenth is long enough to overflow a page more than once.
    private static string LongText(int row) => row.ToString("D4", CultureInfo.InvariantCulture) + new string('x', row % 10 == 0 ? 1500 : row % 90);

    private static byte[] Written(SqlSession session, SqliteFileSettings settings)
    {
        MemoryStream file = new();
        SqliteDatabaseWriter.Write(session.Catalogue, SqliteKeptObjects.None, settings, file);
        return file.ToArray();
    }
}

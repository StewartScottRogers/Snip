using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Reading;
using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>Whole files (fileformat2.html), read back with the library's reader and, for indexes, <see cref="IndexTreeWalker"/>.</summary>
[TestClass]
public sealed class SqliteDatabaseWriterTests
{
    private const string EveryKind = """
        CREATE TABLE t(id INTEGER PRIMARY KEY, a, b TEXT UNIQUE, c REAL);
        INSERT INTO t VALUES (-5, NULL, 'x', 1.5), (3, x'00FF', 'é😀', -0.0), (4, 'text', NULL, 9e300), (9000000000, 77, '', 2), (72057594037927936, 1, 'big', 0), (9223372036854775807, 0, 'largest', 0), (-9223372036854775808, 1, 'smallest', 0);
        CREATE TABLE "empty one"(a);
        CREATE INDEX i ON t(a DESC, c);
        CREATE INDEX unfilled ON "empty one"(a);
        CREATE TABLE s(id INTEGER PRIMARY KEY AUTOINCREMENT, v);
        INSERT INTO s(v) VALUES ('a'), ('b');
        DELETE FROM s WHERE id = 2;
        """;

    /// <summary>1.3: the fields at their offsets, on page 1 of a file that is a whole number of pages.</summary>
    [TestMethod]
    public void Write_NewDatabase_StartsWithTheDatabaseHeader()
    {
        byte[] file = Written(SessionOf(EveryKind));

        Assert.AreEqual("SQLite format 3\0", Encoding.ASCII.GetString(file, 0, 16));
        Assert.AreEqual(4096, BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(16)), "page size");
        Assert.AreEqual(1u, UInt32At(file, 24), "change counter");
        Assert.AreEqual((uint)(file.Length / 4096), UInt32At(file, 28), "pages");
        Assert.AreEqual(4u, UInt32At(file, 44), "schema format");
        Assert.AreEqual(1u, UInt32At(file, 56), "text encoding");
        Assert.AreEqual(1u, UInt32At(file, 92), "version-valid-for");
        Assert.AreEqual(0, file.Length % 4096);
    }

    [TestMethod]
    [DataRow(512, 1u)]
    [DataRow(512, 2u)]
    [DataRow(4096, 1u)]
    [DataRow(4096, 3u)]
    [DataRow(65536, 1u)]
    public void Write_EveryKindOfValue_ReadsBackTheSame(int pageSize, uint textEncoding)
    {
        SqlSession session = SessionOf(EveryKind);

        byte[] file = Written(session, new SqliteFileSettings { PageSize = pageSize, TextEncodingNumber = textEncoding });

        SqliteDatabase read = DatabaseFiles.Read(file);
        Assert.IsEmpty(read.NotLoaded);
        CollectionAssert.AreEquivalent(Listed(session), Listed(read.Session));
    }

    [TestMethod]
    public void Write_NoTables_IsOnePage()
    {
        byte[] file = Written(SessionOf(string.Empty));

        Assert.HasCount(4096, file);
        Assert.IsEmpty(DatabaseFiles.Read(file).Session.Catalogue.MainObjects);
    }

    /// <summary>Interior pages (1.6) over many leaves, and overflow chains (1.7) of rows longer than a page.</summary>
    [TestMethod]
    [DataRow(512, 0)]
    [DataRow(512, 32, DisplayName = "The least room a page may have, 480 bytes")]
    [DataRow(1024, 12)]
    [DataRow(4096, 0)]
    public void Write_TableOverManyPagesWithOverflow_ReadsBackTheSame(int pageSize, int reservedBytes)
    {
        SqlSession session = SessionOf("CREATE TABLE t(a INTEGER, b TEXT); CREATE INDEX i ON t(b, a DESC)");
        SqlValue[][] rows = [.. Enumerable.Range(0, 4000).Select(row => (SqlValue[])[SqlValue.FromInteger(row * 7919L % 4001), SqlValue.FromText(LongText(row))])];
        session.InsertRows(new(null, "t"), ["a", "b"], rows);
        session.Commit();

        byte[] file = Written(session, new SqliteFileSettings { PageSize = pageSize, ReservedBytes = (byte)reservedBytes });

        CollectionAssert.AreEqual(Listed(session), Listed(DatabaseFiles.Read(file).Session));
        SqlSchemaIndex index = (SqlSchemaIndex)session.Catalogue.MainObjects[1];
        string[] expected = [.. index.Entries.Select(entry => string.Create(CultureInfo.InvariantCulture, $"text:{entry.Values[0].Text}|integer:{entry.Values[1].Integer}|integer:{entry.Values[2].Integer}"))];
        CollectionAssert.AreEqual(expected, IndexTreeWalker.EntriesOf(file, "i", pageSize));
    }

    /// <summary>1.6 and 2.6: page 1 has 100 bytes less, so one row may fit any page but that one, which is then left with one child.</summary>
    [TestMethod]
    [DataRow(3000, 0x0D)]
    [DataRow(3950, 0x05)]
    [DataRow(20000, 0x0D)]
    public void Write_LongCreateText_ReadsBackTheSame(int commentLength, int pageOneType)
    {
        SqlSession session = SessionOf($"CREATE TABLE t(a /*{new string('x', commentLength)}*/); INSERT INTO t VALUES (1)");

        byte[] file = Written(session);

        Assert.AreEqual((byte)pageOneType, file[100]);
        CollectionAssert.AreEqual(Listed(session), Listed(DatabaseFiles.Read(file).Session));
    }

    [TestMethod]
    public void Write_SchemaOverManyPages_ReadsBackTheSame()
    {
        SqlSession session = SessionOf(string.Concat(Enumerable.Range(0, 200).Select(number => $"CREATE TABLE t{number}(a, b UNIQUE);")));

        byte[] file = Written(session, new SqliteFileSettings { PageSize = 512 });

        Assert.AreEqual(0x05, file[100]);
        CollectionAssert.AreEquivalent(Listed(session), Listed(DatabaseFiles.Read(file).Session));
    }

    /// <summary>2.3: the rowid stands for an INTEGER PRIMARY KEY, whose own value is written NULL; 2.4: an index holds it.</summary>
    [TestMethod]
    public void Write_IntegerPrimaryKey_IsNullInItsRecord()
    {
        byte[] file = Written(SessionOf("CREATE TABLE t(id INTEGER PRIMARY KEY, a); INSERT INTO t VALUES (7, 'x'); CREATE INDEX i ON t(id)"));

        // A record of 4 bytes with rowid 7: header length 3, NULL, one character of text.
        Assert.AreEqual("04" + "07" + "03" + "00" + "0F" + "78", Convert.ToHexString(file.AsSpan((2 * 4096) - 6, 6)));
        CollectionAssert.AreEqual(new[] { "integer:7|integer:7" }, IndexTreeWalker.EntriesOf(file, "i"));
    }

    [TestMethod]
    public void Write_TempTable_IsLeftOut()
    {
        byte[] file = Written(SessionOf("CREATE TABLE t(a); CREATE TEMP TABLE u(a)"));

        CollectionAssert.AreEqual(new[] { "table t t CREATE TABLE t(a)" }, Listed(DatabaseFiles.Read(file).Session));
    }

    /// <summary>
    /// Observed: BINARY orders a UTF-16 file's text by its UTF-16 bytes, and NOCASE and RTRIM any file's by its UTF-8 bytes.
    /// The rows are U+0101, U+0100, U+0003, U+1F600, U+FFFD and U+0003 again.
    /// </summary>
    [TestMethod]
    [DataRow(1u, "BINARY", "3 6 2 1 5 4")]
    [DataRow(2u, "BINARY", "2 1 3 6 4 5")]
    [DataRow(3u, "BINARY", "3 6 2 1 4 5")]
    [DataRow(2u, "BINARY DESC", "5 4 3 6 1 2")]
    [DataRow(2u, "NOCASE", "3 6 2 1 5 4")]
    [DataRow(2u, "RTRIM", "3 6 2 1 5 4")]
    public void Write_Index_IsInTheOrderOfTheFilesTextEncoding(uint textEncoding, string collation, string rowIds)
    {
        SqlSession session = SessionOf($"CREATE TABLE t(a); INSERT INTO t VALUES ('\u0101'), ('\u0100'), ('\u0003'), ('\U0001F600'), ('\uFFFD'), ('\u0003'), (5), (NULL), (x'00'); CREATE INDEX i ON t(a COLLATE {collation})");
        SqliteFileSettings settings = new() { TextEncodingNumber = textEncoding };

        byte[] file = Written(session, settings);

        string[] entries = IndexTreeWalker.EntriesOf(file, "i", text: settings.TextEncoding);
        string[] textRowIds = [.. entries.Select(entry => entry[(entry.LastIndexOf(':') + 1)..]).Where(rowId => int.Parse(rowId, CultureInfo.InvariantCulture) <= 6)];
        Assert.AreEqual(rowIds, string.Join(' ', textRowIds));
        Assert.HasCount(9, entries);
    }

    /// <summary>What the reader refuses is not written: limits.html 2 allows 2,000 columns, and SqlNesting 400 levels.</summary>
    [TestMethod]
    public void Write_TextTheReaderWouldRefuse_IsRefused()
    {
        string columns = string.Join(',', Enumerable.Range(0, 2001).Select(number => $"c{number}"));

        SqlException error = Assert.ThrowsExactly<SqlException>(() => Written(SessionOf($"CREATE TABLE t({columns})")));

        Assert.AreEqual("cannot write table t: too many columns on t", error.Message);
    }

    /// <summary>A database of the statements given, committed.</summary>
    internal static SqlSession SessionOf(string statements)
    {
        SqlSession session = new(TimeProvider.System);
        foreach (string statement in statements.Split(';'))
        {
            session.Execute(statement);
        }

        session.Commit();
        return session;
    }

    /// <summary>Every object's schema row, and for a table its rows with their rowids and types.</summary>
    internal static string[] Listed(SqlSession session) =>
        [.. session.Catalogue.MainObjects.Select(schemaObject => $"{schemaObject.Type} {schemaObject.Name} {schemaObject.TableName} {schemaObject.Sql}{RowsOf(schemaObject)}")];

    private static byte[] Written(SqlSession session, SqliteFileSettings? settings = null)
    {
        MemoryStream file = new();
        SqliteDatabaseWriter.Write(session.Catalogue, SqliteKeptObjects.None, settings ?? new SqliteFileSettings(), file);
        return file.ToArray();
    }

    // From nothing to several pages of 512 bytes.
    private static string LongText(int row) => new string((char)('a' + (row % 26)), row % 97 == 0 ? 3000 : row % 130) + row.ToString(CultureInfo.InvariantCulture);

    private static string RowsOf(SqlSchemaObject schemaObject) =>
        schemaObject is SqlSchemaTable table
            ? string.Concat(table.Rows.Select(row => $"\n{row.RowId.ToString(CultureInfo.InvariantCulture)}: {string.Join('|', row.Values.Select(DatabaseFiles.Show))}"))
            : string.Empty;

    private static uint UInt32At(byte[] file, int offset) => BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan(offset));
}

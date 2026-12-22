using Snip.Csvkit.Sqlite.Reading;
using static Snip.Csvkit.Sqlite.UnitTests.Reading.DatabaseFiles;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>Table b-trees, their cells and overflow chains (fileformat2.html 1.6 and 1.7), well-formed and corrupt.</summary>
[TestClass]
public sealed class SqliteTableTreeTests
{
    private const string Malformed = "database disk image is malformed";
    private const int PageSize = 512;

    [TestMethod]
    public void Read_InteriorPages_ReadsEveryLeafInRowIdOrder()
    {
        SqliteFileBuilder builder = new(PageSize);
        int first = builder.AddLeaf((-5, builder.Record("a")), (1, builder.Record("b")));
        int third = builder.AddLeaf((300, builder.Record("d")));
        int second = builder.AddLeaf((200, builder.Record("c")));
        int fourth = builder.AddLeaf((long.MaxValue, builder.Record("e")));
        int left = builder.AddInterior(second, (first, 1));
        int right = builder.AddInterior(fourth, (third, 300));
        int root = builder.AddInterior(right, (left, 200));

        SqliteDatabase database = Read(WithRoot(builder, root));

        CollectionAssert.AreEqual(new[] { "text:a", "text:b", "text:c", "text:d", "text:e" }, Query(database, "SELECT a FROM t"));
        CollectionAssert.AreEqual(new[] { "integer:-5", "integer:1", "integer:200", "integer:300", $"integer:{long.MaxValue}" }, RowIds(database, "t", "a"));
    }

    // The schema table too may have interior pages: its root stays page 1, whose header follows the database header.
    [TestMethod]
    public void Read_SchemaOverSeveralPages_ReadsEveryTable()
    {
        SqliteFileBuilder builder = new(PageSize);
        int firstTable = builder.AddLeaf((1, builder.Record(1L)));
        int secondTable = builder.AddLeaf((1, builder.Record(2L)));
        int firstLeaf = builder.AddLeaf((1, builder.Record("table", "t", "t", (long)firstTable, "CREATE TABLE t(a)")));
        int secondLeaf = builder.AddLeaf((2, builder.Record("table", "u", "u", (long)secondTable, "CREATE TABLE u(a)")));
        int interior = builder.AddInterior(secondLeaf, (firstLeaf, 1));
        byte[] file = builder.Build();
        int content = (interior - 1) * PageSize;
        byte[] cell = file[(content + PageSize - 5)..(content + PageSize)];
        file = Patch(file, PageSize - 5, cell);
        file = Patch(file, 100, [0x05, 0, 0, 0, 1, 0x01, 0xFB, 0, 0, 0, 0, (byte)secondLeaf, 0x01, 0xFB]);

        SqliteDatabase database = Read(file);

        CollectionAssert.AreEqual(new[] { "integer:1|integer:2" }, Query(database, "SELECT t.a, u.a FROM t, u"));
    }

    // 1.6's formulas around X = U-35 = 477 for a 512-byte page, and over many overflow pages.
    [TestMethod]
    [DataRow(470)]
    [DataRow(474)]
    [DataRow(475)]
    [DataRow(476)]
    [DataRow(900)]
    [DataRow(985)]
    [DataRow(986)]
    [DataRow(100_000)]
    public void Read_PayloadsAroundTheOverflowLimits_ReadsWholeValues(int length)
    {
        byte[] blob = new byte[length];
        new Random(length).NextBytes(blob);
        byte[] file = new SqliteFileBuilder(PageSize).Table("t", "CREATE TABLE t(a)", [blob]).Build();

        CollectionAssert.AreEqual(new[] { "blob:" + Convert.ToHexString(blob) }, Query(Read(file), "SELECT a FROM t"));
    }

    [TestMethod]
    [DataRow(477, 477, DisplayName = "P = X stays whole")]
    [DataRow(478, 39, DisplayName = "K past X keeps M")]
    [DataRow(547, 39, DisplayName = "K = M")]
    [DataRow(600, 92, DisplayName = "K fills the last overflow page")]
    public void LocalLength_OfA512BytePage_FollowsTheFormulas(int length, int expected)
    {
        Assert.AreEqual(expected, SqlitePayload.LocalLength(length, PageSize, SqlitePayload.LargestLocalInTableLeaf(PageSize)));
    }

    [TestMethod]
    public void Read_InteriorPageThatIsItsOwnChild_IsMalformed()
    {
        SqliteFileBuilder builder = new(PageSize);
        int leaf = builder.AddLeaf((1, builder.Record("a")));
        int root = builder.AddInterior(leaf + 1, (leaf, 1));

        Assert.AreEqual(Malformed, ErrorOf(WithRoot(builder, root)));
    }

    [TestMethod]
    public void Read_LeafSharedByTwoTables_IsMalformed()
    {
        SqliteFileBuilder builder = new(PageSize);
        int leaf = builder.AddLeaf((1, builder.Record("a")));
        builder.Schema("table", "t", "t", (long)leaf, "CREATE TABLE t(a)").Schema("table", "u", "u", (long)leaf, "CREATE TABLE u(a)");

        Assert.AreEqual(Malformed, ErrorOf(builder.Build()));
    }

    // One interior page per level, 3,000 levels deep: the walk must not recurse.
    [TestMethod]
    public void Read_VeryDeepTree_ReadsItsLeaf()
    {
        SqliteFileBuilder builder = new(PageSize);
        int page = builder.AddLeaf((1, builder.Record("a")));
        for (int level = 0; level < 3000; level++)
        {
            page = builder.AddInterior(page);
        }

        Assert.HasCount(1, Query(Read(WithRoot(builder, page)), "SELECT a FROM t"));
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    [DataRow(3L)]
    [DataRow(4294967296L)]
    [DataRow(long.MaxValue)]
    public void Read_RootPageOutsideTheFile_IsMalformed(long rootPage)
    {
        SqliteFileBuilder builder = new(PageSize);
        builder.AddLeaf();
        builder.Schema("table", "t", "t", rootPage, "CREATE TABLE t(a)");

        Assert.AreEqual(Malformed, ErrorOf(builder.Build()));
    }

    // Offsets are within a leaf holding one row: 0 page type, 3 cell count, 8 cell pointer; the cell is at 493.
    [TestMethod]
    [DataRow(0, new byte[] { 0x00 }, DisplayName = "Page type 0")]
    [DataRow(0, new byte[] { 0x0A }, DisplayName = "An index leaf")]
    [DataRow(3, new byte[] { 0xFF, 0xFF }, DisplayName = "More cells than fit")]
    [DataRow(3, new byte[] { 0x00, 0x02 }, DisplayName = "A pointer of 0")]
    [DataRow(8, new byte[] { 0x00, 0x09 }, DisplayName = "A cell inside the pointer array")]
    [DataRow(8, new byte[] { 0x02, 0x00 }, DisplayName = "A cell past the page")]
    [DataRow(8, new byte[] { 0x01, 0xFF }, DisplayName = "A cell running past the page")]
    [DataRow(3, new byte[] { 0x00, 0x02, 0, 0, 0, 0x01, 0xED, 0x01, 0xED }, DisplayName = "One rowid twice")]
    [DataRow(493, new byte[] { 0x12 }, DisplayName = "A payload past the page")]
    [DataRow(493, new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF }, DisplayName = "A negative payload length")]
    [DataRow(493, new byte[] { 0xBF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF }, DisplayName = "A payload length of 2^63-1")]
    [DataRow(493, new byte[] { 0x8F, 0xFF, 0xFF, 0xFF, 0x7F }, DisplayName = "A payload longer than the file")]
    public void Read_CorruptLeaf_IsMalformed(int offset, byte[] bytes)
    {
        SqliteFileBuilder builder = new(PageSize);
        int leaf = builder.AddLeaf((1, builder.Record("abcdefghijklmno")));
        byte[] file = WithRoot(builder, leaf);
        Assert.AreEqual(17, file[PageSize + 493]);

        Assert.AreEqual(Malformed, ErrorOf(Patch(file, PageSize + offset, bytes)));
    }

    // Pointers sharing one cell would make far more bytes of rows than the page holds.
    [TestMethod]
    public void Read_ManyPointersToOneCell_IsMalformed()
    {
        SqliteFileBuilder builder = new(PageSize);
        int leaf = builder.AddLeaf((1, builder.Record(new string('x', 300))));
        byte[] file = WithRoot(builder, leaf);
        byte[] pointer = file[(PageSize + 8)..(PageSize + 10)];
        file = Patch(file, PageSize + 3, 0, 2);
        file = Patch(file, PageSize + 10, pointer);
        using MemoryStream stream = new(file);
        SqlitePages pages = new(stream, SqliteDatabaseHeader.Read(stream));
        List<SqliteTreeRow> rows = [];
        SqliteTreePage page = new(pages.Take(2), 0);

        Assert.ThrowsExactly<Sql.SqlException>(() => rows.AddRange(page.ReadRows(pages)));

        Assert.HasCount(1, rows);
    }

    [TestMethod]
    [DataRow(0, 0, DisplayName = "A child numbered 0")]
    [DataRow(3, 0xFF, DisplayName = "A child past the file")]
    [DataRow(4, 0xFF, DisplayName = "A key running past the page")]
    public void Read_CorruptInteriorCell_IsMalformed(int offset, int value)
    {
        SqliteFileBuilder builder = new(PageSize);
        int leaf = builder.AddLeaf((1, builder.Record("a")));
        int root = builder.AddInterior(builder.AddLeaf((2, builder.Record("b"))), (leaf, 1));
        byte[] file = WithRoot(builder, root);
        int cell = (root * PageSize) - 5;
        Assert.AreEqual(leaf, file[cell + 3]);

        Assert.AreEqual(Malformed, ErrorOf(offset == 0 ? Patch(file, cell, 0, 0, 0, 0) : Patch(file, cell + offset, (byte)value)));
    }

    // A cell too near the page's end for its page number.
    [TestMethod]
    public void Read_InteriorCellCutOffByThePage_IsMalformed()
    {
        SqliteFileBuilder builder = new(PageSize);
        int leaf = builder.AddLeaf((1, builder.Record("a")));
        int root = builder.AddInterior(leaf, (leaf, 1));
        byte[] file = WithRoot(builder, root);

        Assert.AreEqual(Malformed, ErrorOf(Patch(file, ((root - 1) * PageSize) + 12, 0x01, 0xFE)));
    }

    // Page 2 is the leaf's first overflow page: its first four bytes name the next, 0 on the last (1.7).
    [TestMethod]
    [DataRow((byte)2, DisplayName = "A chain that is a cycle")]
    [DataRow((byte)4, DisplayName = "A chain into the table's own leaf")]
    [DataRow((byte)0, DisplayName = "A chain that ends early")]
    [DataRow((byte)200, DisplayName = "A chain out of the file")]
    public void Read_CorruptOverflowChain_IsMalformed(byte next)
    {
        byte[] file = new SqliteFileBuilder(PageSize).Table("t", "CREATE TABLE t(a)", [new byte[1000]]).Build();
        Assert.AreEqual(3, file[PageSize + 3]);

        Assert.AreEqual(Malformed, ErrorOf(Patch(file, PageSize + 3, next)));
    }

    [TestMethod]
    [DataRow(1L, 1L)]
    [DataRow(2L, 1L)]
    public void Read_RowIdsNotIncreasingAcrossLeaves_IsMalformed(long first, long second)
    {
        SqliteFileBuilder builder = new(PageSize);
        int left = builder.AddLeaf((first, builder.Record("a")));
        int right = builder.AddLeaf((second, builder.Record("b")));

        Assert.AreEqual(Malformed, ErrorOf(WithRoot(builder, builder.AddInterior(right, (left, first)))));
    }

    [TestMethod]
    public void Read_FileThatShrinksWhileRead_IsMalformed()
    {
        byte[] file = new SqliteFileBuilder(PageSize).Table("t", "CREATE TABLE t(a)", ["x"]).Build();
        using ShrunkFile shrunk = new(file[..700], file.Length);

        Sql.SqlException error = Assert.ThrowsExactly<Sql.SqlException>(() => SqliteDatabaseReader.Read(shrunk, TimeProvider.System));

        Assert.AreEqual(Malformed, error.Message);
    }

    private static byte[] WithRoot(SqliteFileBuilder builder, int root) =>
        builder.Schema("table", "t", "t", (long)root, "CREATE TABLE t(a)").Build();

    /// <summary>A file that holds fewer bytes than its length said.</summary>
    private sealed class ShrunkFile(byte[] bytes, long length) : MemoryStream(bytes)
    {
        public override long Length => length;
    }
}

namespace Snip.Gdu.Storage.Sqlite;

[TestClass]
public sealed class SqlitePageWriterTests
{
    [TestMethod]
    public void Append_LockBytePageIsNext_SkipsIt()
    {
        using MemoryStream stream = new();
        SqlitePageWriter pages = new(stream, lockBytePage: 3);

        uint[] numbers = [pages.Append(new byte[SqlitePageWriter.PageSize]), pages.Append(new byte[SqlitePageWriter.PageSize])];

        CollectionAssert.AreEqual(new uint[] { 2, 4 }, numbers);
        Assert.AreEqual(4L * SqlitePageWriter.PageSize, stream.Length);
    }

    [TestMethod]
    public void AppendOverflow_LockBytePageInTheChain_LinksPastIt()
    {
        using MemoryStream stream = new();
        SqlitePageWriter pages = new(stream, lockBytePage: 3);

        uint first = pages.AppendOverflow(new byte[SqlitePageWriter.PageSize]);

        byte[] written = stream.ToArray();
        Assert.AreEqual(2u, first);
        Assert.AreEqual(4u, pages.LastPage);
        Assert.AreEqual(4, written[SqlitePageWriter.PageSize + 3]);
        Assert.AreEqual(0, written[(3 * SqlitePageWriter.PageSize) + 3]);
    }
}

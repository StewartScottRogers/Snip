namespace Snip.Gdu.Storage.Sqlite;

[TestClass]
public sealed class SqliteFormatTests
{
    // fileformat2.html 1.6 for pages of 4096 bytes: X is 4061 in a table leaf, M is 489.
    [TestMethod]
    [DataRow(4061L, 4061, DisplayName = "the longest payload held whole")]
    [DataRow(4062L, 489, DisplayName = "one byte more, whose rest would not fit the cell")]
    [DataRow(4582L, 490, DisplayName = "a rest that fills its last overflow page")]
    public void LocalLength_TableLeaf_FollowsTheFormat(long length, int expected) =>
        Assert.AreEqual(expected, SqliteFormat.LocalLength(length, 4096, SqliteFormat.LargestLocalInTableLeaf(4096)));

    [TestMethod]
    public void LargestLocalInIndex_PageOf4096_Is1002() =>
        Assert.AreEqual(1002, SqliteFormat.LargestLocalInIndex(4096));
}

namespace Snip.UnixPaths;

[TestClass]
public sealed class UnixEntryNameTests
{
    [TestMethod]
    [DataRow(4, true, false)]
    [DataRow(10, false, true)]
    [DataRow(8, false, false)]
    [DataRow(0, false, false)]
    public void Type_AsTheDirectoryRecordsIt_TellsDirectoriesAndLinks(int type, bool isDirectory, bool isLink)
    {
        UnixEntryName entry = new("name", type);

        Assert.AreEqual(("name", isDirectory, isLink), (entry.Name, entry.IsDirectory, entry.IsLink));
    }
}
